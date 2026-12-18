using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Reflection;
using Forms=System.Windows.Forms;
[assembly: AssemblyTitle("Umbra VPN")]
[assembly: AssemblyProduct("Umbra VPN")]
[assembly: AssemblyVersion("1.1.2.0")]
[assembly: AssemblyFileVersion("1.1.2.0")]
namespace Umbra {
internal partial class Desktop:Window {
    [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int a,ref int value,int size);
    internal Preferences p;
    internal Provider.Catalogue catalogue;
    internal string page="Overview";
    string error,phase="Offline",pendingDns;
    internal string query="";
    internal Profile editing;
    string switchId,activeDnsKey;
    bool DnsPending{get{return session!=null && activeDnsKey!=DnsKey;}}
    string DnsKey{get{return p.Dns+"|"+String.Join(",",p.Resolvers());}}
    void Switch(Profile target){
        if(!Online || target==null || session==null)throw new Notice("Wait for the current connection to finish.");
        if(!Ask("Disconnect and reconnect to "+target.Name+"? Traffic can use the normal network while switching."))return;
        switchId=target.Id;Stop();
    }
    internal bool localUp,quitting,loading;
    bool IsLinked{get{return p.Current!=null && p.Current.Linked;}}

    bool Online{get{return localUp;}}
    bool Busy{get{return session!=null;}}
    internal string ActiveDns{get{return session!=null?pendingDns:p.DnsName;}}

    readonly DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(960)};
    readonly DispatcherTimer frames=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(34)};
    readonly Stopwatch skyTime=Stopwatch.StartNew(),elapsed=new Stopwatch();
    long rx,tx,oldRx,oldTx;
    double rateRx,rateTx,lastTime;
    CancellationTokenSource session;
    Forms.NotifyIcon tray;
    internal Func<string,bool> Ask;
    internal Func<string> Pick;
    internal Desktop(Preferences prefs,bool test=false) {
        p=prefs;p.AddLocations();
        Ask=s=>MessageBox.Show(this,s,"Umbra VPN",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
        Pick=()=>{var dlg=new Microsoft.Win32.OpenFileDialog{Title="Import OpenVPN profile",Filter="OpenVPN client profile|*.ovpn",CheckFileExists=true};return dlg.ShowDialog(this)==true?dlg.FileName:null;};
        Title="Umbra VPN";Background=B("#06070D");FontFamily=new System.Windows.Media.FontFamily("Segoe UI");
        Width=Math.Min(1120,SystemParameters.WorkArea.Width-24);Height=Math.Min(784,SystemParameters.WorkArea.Height-24);
        MinWidth=Math.Min(Width,795);MinHeight=Math.Min(Height,562);WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Content=new Viewbox{Child=Surface,Stretch=System.Windows.Media.Stretch.Uniform};
        AllowDrop=true;
        Drop+=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null && files.Length==1)Guard(()=>Import(files[0]));};
        PreviewKeyDown+=Shortcuts;
        PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){if(error!=null){error=null;Paint();}else Navigate(page=="DNS"?"Settings":"Overview");}};
        SourceInitialized+=(s,e)=>{int val=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle,20,ref val,4);};
        if(!test){
            Loaded+=(s,e)=>{Tray();tick.Start();Paint();};
            Activated+=(s,e)=>Motion();
            Deactivated+=(s,e)=>Motion();
            Closing+=(s,e)=>{
                if(session!=null){e.Cancel=true;quitting=true;Stop();return;}
                tick.Stop();frames.Stop();
                if(tray!=null){tray.Visible=false;tray.Dispose();}
            };
            frames.Tick+=(s,e)=>{if(WindowState!=WindowState.Minimized && IsVisible){sky.Time=skyTime.Elapsed.TotalSeconds;sky.InvalidateVisual();}};
            tick.Tick+=(s,e)=>Poll();
            StateChanged+=(s,e)=>{if(WindowState==WindowState.Minimized && p.Minimize && tray!=null)Hide();Motion();};
        }
        Paint();
    }
    void Motion(){
        if(!p.Motion || !IsVisible || WindowState==WindowState.Minimized){frames.Stop();return;}
        frames.Interval=TimeSpan.FromMilliseconds(!IsActive?160:page=="Overview"?34:90);
        frames.Start();
    }
    void Tray(){
        try{
            tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),Text="Umbra VPN",Visible=true};
            var m=new Forms.ContextMenuStrip();
            Action open=()=>{Show();WindowState=WindowState.Normal;Activate();Motion();};
            tray.DoubleClick+=(s,e)=>open();
            m.Items.Add("Open Umbra",null,(s,e)=>open());
            m.Items.Add("Connect / disconnect",null,(s,e)=>{open();Guard(Power);});
            m.Opening+=(s,e)=>{
                while(m.Items.Count>3)m.Items.RemoveAt(2);
                int pos=2;
                foreach(var item in p.Profiles.Where(x=>x.Favorite).Take(8)){
                    var entry=new Forms.ToolStripMenuItem((item==p.Current?"• ":"")+item.Name.Replace("&","&&"));
                    entry.Click+=(sender,evt)=>{open();Guard(()=>{Select(item);if(!Busy)Power();});};
                    m.Items.Insert(pos++,entry);
                }
            };
            m.Items.Add("Exit Umbra",null,(s,e)=>Close());tray.ContextMenuStrip=m;
        }catch{tray=null;}
    }
    internal void Guard(Action act){
        try{error=null;act();}
        catch(Exception ex){error=Explain(ex);try{p=Preferences.Load();}catch{}Paint();}
    }
    static string Explain(Exception e){return e is Notice?e.Message:"Umbra could not complete the request. Check the profile, file permissions and OpenVPN installation.";}
    internal void Navigate(string target){page=target;query="";editing=null;error=null;result=null;filterMode="All";Paint();}
    internal void Import(string path){
        if(String.IsNullOrEmpty(path))return;
        var profile=Profile.Import(path);p.Add(profile);
        if(!Online && !Busy)p.Selected=profile.Id;
        p.Save();Navigate("Profiles");
    }
    void ImportFile(){Import(Pick());}
    internal void Select(Profile a){
        if(a.Id!=p.Selected && (Online || Busy)){Switch(a);return;}
        p.Selected=a.Id;p.Save();Navigate("Overview");
    }
    internal void Rename(Profile item,string value){
        string name=Profile.CleanName(value);
        if(p.Profiles.Any(x=>x!=item && String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)))throw new Notice("A profile already uses this name.");
        item.Name=name;p.Save();Navigate("Profiles");
    }
    internal void Remove(Profile item){
        if((p.Current==item || item.Id==switchId) && (Busy || localUp))throw new Notice("Disconnect before removing this profile.");
        if(!Ask(item.Linked?"Remove this link from Umbra? This only removes the entry from your profile list.":"Remove the encrypted copy from Umbra? Your original file stays on disk."))return;
        p.Remove(item);
        p.Save();Navigate("Profiles");
    }
    internal void ChooseDns(string key,string text=null){
        var temp=new Preferences{Dns=key,Custom=text??p.Custom};temp.Resolvers();
        p.PreviousDns=null;p.Dns=key;p.Custom=temp.Custom;p.Save();Navigate("Settings");
    }
    internal void Poll(){
        try{
            if(Online){
                double st=elapsed.Elapsed.TotalSeconds,dt=st-lastTime;
                if(dt>.3){rateRx=lastTime>0?Math.Max(0,(rx-oldRx)/dt):0;rateTx=lastTime>0?Math.Max(0,(tx-oldTx)/dt):0;oldRx=rx;oldTx=tx;lastTime=st;}
            }
            if(tray!=null)tray.Text="Umbra VPN · "+(Online?"Connected":Busy?"Connecting":"Disconnected");
            if(Online)Record();
            UpdateValues();DrawActivity();
        }catch{}
    }
    void Reset(){ClearMetrics();elapsed.Reset();rx=tx=oldRx=oldTx=0;rateRx=rateTx=lastTime=0;}
    internal void Power(){
        if(session!=null){switchId=null;Stop();return;}
        if(p.Current==null){ImportFile();return;}
        NoOtherTunnel();
        if(!Tunnel.Installed)throw new Notice("Install OpenVPN Community for Windows with its Interactive Service and TAP driver.");
        string data=p.Current.Linked?null:p.Current.Build(p);
        if(!p.Current.Linked && !Ask("Connect through "+p.Current.Name+"? The profile operator will carry this PC’s VPN traffic. Only use a profile you trust."))return;
        Run(data,false);
    }
    static void NoOtherTunnel(){
        var all=Process.GetProcessesByName("openvpn");
        try{if(all.Length!=0)throw new Notice("A separate OpenVPN session is running. Disconnect it before opening another tunnel.");}finally{foreach(var x in all)x.Dispose();}
    }
    void Finish(CancellationTokenSource token){
        localUp=false;session=null;token.Dispose();phase="Offline";Reset();
        var target=switchId;switchId=null;Paint();
        if(quitting)CloseWhenIdle();
        else if(target!=null && error==null)Guard(()=>{p.Selected=target;p.Save();Power();});
    }
    void CloseWhenIdle(){Dispatcher.BeginInvoke(new Action(Close));}
    void Stop(){if(session==null)return;phase="Stopping";localUp=false;session.Cancel();Paint();}
    static bool Transient(Exception e){
        return e is OperationCanceledException || e is System.Net.Http.HttpRequestException ||
            (e is Notice && (e.Message.Contains("connect in time") || e.Message.Contains("tunnel closed") || e.Message.Contains("control connection closed")));
    }
    async void Run(string config,bool retried){
        bool awaitRetry=false;
        ServiceSession service=null;
        var token=new CancellationTokenSource();session=token;desired=p.Resolvers();pendingDns=p.DnsName;activeDnsKey=DnsKey;phase="Connecting";Reset();Navigate("Overview");
        try{
            if(config==null)config=await Provider.Connector.Open(p.Current.ServerId,desired,token.Token);
            token.Token.ThrowIfCancellationRequested();
            NoOtherTunnel();
            service=await Task.Run(()=>ServiceSession.Acquire(token.Token));
            token.Token.ThrowIfCancellationRequested();
            NoOtherTunnel();
            var engine=new Tunnel();
            engine.State=s=>Dispatcher.BeginInvoke(new Action(()=>{
                if(session!=token || token.IsCancellationRequested)return;
                phase=s;localUp=s=="Connected";if(!localUp)result=null;if(localUp && !elapsed.IsRunning)elapsed.Start();Paint();
            }));
            engine.Bytes=(r,t)=>Dispatcher.BeginInvoke(new Action(()=>{if(session==token){rx=r;tx=t;}}));
            await engine.Run(config,token.Token);
        }catch(Exception e){
            if(!retried && p.Retry && !quitting && !token.IsCancellationRequested && Transient(e)){
                localUp=false;phase="Retrying";error=null;Paint();
                awaitRetry=true;
            }else if(!token.IsCancellationRequested || e is Notice)error=e is OperationCanceledException?"Provider timed out. Try again or select an imported profile.":Explain(e);
        }
        if(service!=null){
            try{await Task.Run(()=>service.Dispose());}
            catch(Exception ex){
                error=Explain(ex);awaitRetry=false;
                if(quitting)MessageBox.Show(this,error,"Umbra VPN",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }
        if(!awaitRetry)Finish(token);
        if(awaitRetry){
            try{await Task.Delay(5000,token.Token);}catch(OperationCanceledException){}
            bool retry=!token.IsCancellationRequested && p.Retry && !quitting;
            Finish(token);
            if(retry)Guard(()=>{NoOtherTunnel();Run(p.Current.Linked?null:p.Current.Build(p),true);});
        }
    }
}
class Entry {
    [STAThread]static int Main(string[] args){
        if(args.Length>0 && args[0]=="--service-session") return ServiceSession.RunHelper(args);
        bool own;
        using(var m=new Mutex(true,@"Local\UmbraVPN-1",out own)){
            if(!own){MessageBox.Show("Umbra is running. Open it from the notification area.","Umbra VPN");return 1;}
            try{Tunnel.Clean();var app=new Application();var w=new Desktop(Preferences.Load());if(((args.Length==1 && args[0]=="--connect-last") || (args.Length==0 && w.p.AutoConnect)) && w.p.Current!=null)w.Loaded+=(s,e)=>w.Dispatcher.BeginInvoke(new Action(()=>w.Guard(w.Power)));app.Run(w);}
            catch(Exception e){MessageBox.Show(e is Notice?e.Message:"Umbra could not start. Check your Windows account and local app folder.","Umbra VPN");}
            finally{m.ReleaseMutex();}
        }
        return 0;
    }
}
}
