using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Umbra {
    internal sealed class Tunnel {
        public static string Engine {
            get { string file=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\OpenVPN","exe_path",null) as string;
                return !String.IsNullOrWhiteSpace(file) ? file : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"OpenVPN\bin\openvpn.exe"); }
        }
        public static bool Installed {get{return File.Exists(Engine);}}
        public Action<string> State = delegate{};
        public Action<long,long> Bytes = delegate{};
        public Action Ready = delegate{};
        public Func<string,string,string,int> StartEngine;
        public string Folder=Preferences.Root;
        public Tunnel() { StartEngine=StartService; }
        static int StartService(string dir,string options,string password) {
            // OpenVPN's Interactive Service is the sole component that handles
            // privileged routes, adapter operations and DNS on Windows.
            return ServiceRequest(@"openvpn\service",dir,options,password);
        }
        internal static int ServiceRequest(string pipeName,string dir,string options,string password) {
            using(var pipe=new NamedPipeClientStream(".",pipeName,PipeDirection.InOut,
                 PipeOptions.Asynchronous,TokenImpersonationLevel.Impersonation)) {
                try {pipe.Connect(3500);pipe.ReadMode=PipeTransmissionMode.Message;}
                catch(UnauthorizedAccessException){throw new Notice("Windows denied access to OpenVPN Interactive Service. Check your OpenVPN installation and permissions.");}
                catch {throw new Notice("OpenVPN Interactive Service is unavailable. Check the Windows installation and service.");}
                byte[] request=Encoding.Unicode.GetBytes(dir+"\0"+options+"\0"+password+"\n\0");
                try {pipe.Write(request,0,request.Length);}finally{Array.Clear(request,0,request.Length);}
                byte[] reply=new byte[8192];var t=pipe.ReadAsync(reply,0,reply.Length);
                if(!t.Wait(9000))throw new Notice("The OpenVPN service did not respond.");
                string[] rows=Encoding.Unicode.GetString(reply,0,t.Result).TrimEnd('\0').Split('\n');
                int pid;
                if(rows.Length<2 || rows[0].Trim()!="0x00000000" || !rows[1].StartsWith("0x") ||
                    !Int32.TryParse(rows[1].Substring(2).Trim(),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out pid) || pid<=0)
                    throw new Notice("OpenVPN declined the request. Check membership in OpenVPN Administrators and restart Windows after installation.");
                return pid;
            }
        }
        static void WritePrivate(string path,string content) {
            var security=new FileSecurity();security.SetAccessRuleProtection(true,false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User,FileSystemRights.FullControl,AccessControlType.Allow));
            using (var file=new FileStream(path,FileMode.CreateNew,FileSystemRights.Write,FileShare.None,4096,FileOptions.None,security))
            using(var writer=new StreamWriter(file,new UTF8Encoding(false)))writer.Write(content);
        }
        static void RemoveProfile(string path) {
            for (int i=0;i<5;i++) {
                try {File.Delete(path);return;}
                catch (IOException){Thread.Sleep(80);}
            }
            throw new Notice("Could not remove the temporary profile. Check the Umbra folder in Local AppData.");
        }
        public static void Clean() {
            if(!Directory.Exists(Preferences.Root))return;
            foreach(string path in Directory.GetFiles(Preferences.Root,"session-*.ovpn")) {
                Guid id;string name=Path.GetFileNameWithoutExtension(path);
                if(name.Length==40 && Guid.TryParseExact(name.Substring(8),"N",out id))RemoveProfile(path);
            }
        }
        public async Task Run(string config,CancellationToken cancel) {
            string file="session-"+Guid.NewGuid().ToString("N")+".ovpn";
            string path=Path.Combine(Folder,file);
            Directory.CreateDirectory(Folder);
            var listener=new TcpListener(IPAddress.Loopback,0);listener.ExclusiveAddressUse=true;
            listener.Start(1);
            Process engine=null; bool written=false;
            try {
                int port=((IPEndPoint)listener.LocalEndpoint).Port;
                byte[] random=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(random);
                string password=Convert.ToBase64String(random);
                // OpenVPN signals SIGTERM on loss of its management-client link,
                // including when the desktop client crashes.
                WritePrivate(path,config+"\nmanagement-client\n");written=true;
                string args="--config \""+file+"\" --management 127.0.0.1 "+port+" stdin --management-hold --management-query-passwords";
                cancel.ThrowIfCancellationRequested();
                int pid=await Task.Run(()=>StartEngine(Folder,args,password)).ConfigureAwait(false);
                try {engine=Process.GetProcessById(pid);}
                catch(ArgumentException) {throw new Notice("OpenVPN stopped during profile validation.");}
                var accept=listener.AcceptTcpClientAsync();
                var started=Stopwatch.StartNew();
                while(!accept.IsCompleted) {
                    if(engine.HasExited)throw new Notice("OpenVPN rejected this profile before it could connect.");
                    if(started.Elapsed.TotalSeconds>14)throw new Notice("The OpenVPN management link did not open.");
                    cancel.ThrowIfCancellationRequested();
                    await Task.Delay(80).ConfigureAwait(false);
                }
                using(var peer=await accept.ConfigureAwait(false))
                using(var stream=peer.GetStream())
                using(var reader=new StreamReader(stream,Encoding.UTF8,false,8192,true))
                using(var writer=new StreamWriter(stream,new UTF8Encoding(false),1024,true){NewLine="\n",AutoFlush=true}) {
                    listener.Stop();
                    peer.NoDelay=true;
                    peer.SendTimeout=2500;
                    writer.WriteLine(password);
                    bool ready=false;
                    string failure=null;
                    Task<string> read=null;
                    var deadline=Stopwatch.StartNew(); bool up=false;
                    while(!cancel.IsCancellationRequested) {
                        if(read==null)read=reader.ReadLineAsync();
                        if(!up && deadline.Elapsed.TotalSeconds>(ready?65:10))
                            throw new Notice(ready?"The server did not connect in time. Try a different location.":"The OpenVPN handshake timed out.");
                        if(!read.IsCompleted) {
                            await Task.WhenAny(read,Task.Delay(180)).ConfigureAwait(false);
                            continue;
                        }
                        string line=await read.ConfigureAwait(false);read=null;
                        if(line==null)break;
                        if(line.Length>16384)throw new Notice("Unexpected OpenVPN event.");
                        if(!ready && line.Contains(">INFO:OpenVPN Management Interface")) {
                            RemoveProfile(path);written=false;
                            ready=true;Ready();cancel.ThrowIfCancellationRequested();
                            writer.WriteLine("state on");writer.WriteLine("bytecount 1");writer.WriteLine("log on");
                            writer.WriteLine("hold off");writer.WriteLine("hold release");continue;
                        }
                        if(!ready)continue;
                        if(line.StartsWith(">BYTECOUNT:")) {
                            long down,upBytes;var values=line.Substring(11).Split(',');
                            if(values.Length==2 && Int64.TryParse(values[0],out down) && Int64.TryParse(values[1],out upBytes)) Bytes(down,upBytes);
                        } else if(line.StartsWith(">STATE:")) {
                            var fields=line.Substring(7).Split(',');
                            if(fields.Length<3)continue;
                            string phase=fields[1];
                            if(phase=="EXITING")break;
                            if(phase=="CONNECTED" && fields[2]=="SUCCESS") {up=true;State("Connected");}
                            else if(phase=="RECONNECTING") {if(up)deadline.Restart();up=false;State("Reconnecting");}
                            else if(!up && (phase=="AUTH"||phase=="ASSIGN_IP"||phase=="ADD_ROUTES"))State("Connecting");
                        } else if(line.StartsWith(">PASSWORD:") || line.Contains("AUTH_FAILED")) {
                            failure="The VPN server requested authentication or refused the profile.";break;
                        } else if(line.Contains("VERIFY ERROR") || line.Contains("certificate verify failed")) {
                            failure="The VPN server certificate could not be verified.";break;
                        } else if(line.Contains("no TAP-Windows") || line.Contains("no available adapter") || line.Contains("TAP-Windows adapters") || line.Contains("Cannot open TUN/TAP")) {
                            failure="The Windows VPN adapter is missing or busy. Check the OpenVPN driver installation.";break;
                        } else if(line.StartsWith(">FATAL:")) { failure="OpenVPN reported a tunnel error. Check the adapter or try another location.";break; }
                    }
                    try{writer.WriteLine("signal SIGTERM");}catch{}
                    if(!cancel.IsCancellationRequested)throw new Notice(failure??"The tunnel closed. Try another server.");
                }
            } catch (IOException) {if(!cancel.IsCancellationRequested) throw new Notice("The OpenVPN control connection closed unexpectedly.");}
            finally {
                listener.Stop();
                if(engine!=null) {
                    try {if(!engine.HasExited && !engine.WaitForExit(8500))throw new Notice("OpenVPN is still shutting down. Check its status before reconnecting.");}
                    finally {engine.Dispose(); if(written)RemoveProfile(path);}
                } else if(written)RemoveProfile(path);
            }
        }
    }
}
