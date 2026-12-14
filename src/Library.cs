using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Umbra {
    internal class Notice : Exception { public Notice(string s) : base(s) {} }
    internal static class Assets {
        public static Stream Open(string name) {return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
        public static IEnumerable<string[]> Rows(string name) {
            using (StreamReader f=new StreamReader(Open(name))) {
                string s; while ((s=f.ReadLine())!=null) if (s.Length>0) yield return s.Split('|');
            }
        }
        public static readonly string[][] Providers=Rows("dns.txt").ToArray();
        public static string ValidateAddress(string value) {
            string s=value.Trim(); IPAddress address;
            if (!Regex.IsMatch(s,@"\A(?:[0-9]{1,3}(?:\.[0-9]{1,3}){3}|[a-fA-F0-9.]*:[a-fA-F0-9:.]+)\z") ||
                !IPAddress.TryParse(s,out address) || (!s.Contains(":") && address.ToString()!=s) ||
                IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) ||
                address.IsIPv6Multicast || address.IsIPv6LinkLocal || address.IsIPv4MappedToIPv6 ||
                (!s.Contains(":") && address.GetAddressBytes()[0]>=224))
                throw new Notice("Enter a valid IPv4 or IPv6 resolver address.");
            return address.ToString();
        }
    }

    internal sealed class Profile {
        public string Id {get;set;}
        public string Name {get;set;}
        public string Config {get;set;}
        public int ServerId {get;set;}
        public bool Favorite {get;set;}
        [ScriptIgnore]public bool Linked {get{return ServerId>0;}}
        public static Profile Import(string filename){
            var file=new FileInfo(filename);
            if(!file.Exists || file.Length>450000 || file.Extension.ToLowerInvariant()!=".ovpn")
                throw new Notice("Choose a self-contained .ovpn file up to 450 KB.");
            string text=File.ReadAllText(filename,new UTF8Encoding(false,true));
            Policy.Build(text,new string[0]);
            if(!text.Contains("<cert>") && !text.Contains("<auth-user-pass>"))
                throw new Notice("Use a standalone client profile with an inline certificate and key or inline login data.");
            if(text.Contains("<cert>") && (!text.Contains("<key>") || text.Contains("ENCRYPTED PRIVATE KEY") || text.Contains("Proc-Type: 4,ENCRYPTED")))
                throw new Notice("An inline key is required. Password prompts are unavailable in this version.");
            return new Profile{Id=Guid.NewGuid().ToString("N"),Name=CleanName(Path.GetFileNameWithoutExtension(filename)),Config=text};
        }
        public static string CleanName(string name){
            name=(name??"").Trim();
            if(name.Length<1 || name.Length>64 || name.Any(Char.IsControl))throw new Notice("Enter a name of 1 to 64 characters.");
            return name;
        }
        public string Build(Preferences p){
            if(Linked)throw new Notice("This location needs a fresh authorized server profile.");
            return Policy.Build(Config,p.Resolvers());
        }
    }
    internal sealed class Preferences {
#if CHECKS
        internal static string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture");
#else
        internal static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UmbraVPN");
#endif
        public List<Profile> Profiles {get;set;}
        public string Selected {get;set;}
        public bool Motion {get;set;}
        public string Dns {get;set;}
        public string Custom {get;set;}
        public bool Minimize {get;set;}
        public bool ShowRates {get;set;}
        public bool AutoConnect {get;set;}
        public bool Retry {get;set;}
        public string PreviousDns {get;set;}
        public bool LocationsAdded {get;set;}
        public void AddLocations(){
            if(LocationsAdded || Link==null)return;
            foreach(var entry in Assets.Rows("locations.txt")){
                var id=Int32.Parse(entry[0]);
                if(Profiles.Any(x=>x.ServerId==id))continue;
                var name=entry[1];if(Profiles.Any(x=>String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)))name+=" · "+id;
                Add(new Profile{Id="server-"+id,Name=Profile.CleanName(name),ServerId=id});
            }
            LocationsAdded=true;Save();
        }
        public Preferences(){Motion=true;Dns="auto";Custom="";Profiles=new List<Profile>();ShowRates=true;}
        [ScriptIgnore]public Profile Current {get{return Profiles.FirstOrDefault(x=>x.Id==Selected);}}
        [ScriptIgnore]public Profile Link {get{return Profiles.FirstOrDefault(x=>x.Linked);}}
        [ScriptIgnore]public string DnsName {get{
            if(Dns=="auto")return "Automatic";if(Dns=="manual")return "Custom DNS";
            var a=Assets.Providers.First(x=>x[0]==Dns);return a[1]+"  ·  "+a[2];
        }}
        public string[] Resolvers(){
            if(Dns=="auto")return new string[0];
            var source=Dns=="manual"?Custom:Assets.Providers.First(x=>x[0]==Dns)[3];
            var addresses=source.Split(new[]{',',' ','\r','\n','\t'},StringSplitOptions.RemoveEmptyEntries).Select(Assets.ValidateAddress).Distinct().ToArray();
            if(addresses.Length==0 || addresses.Length>4 || !addresses.Any(x=>x.Contains(".")))throw new Notice("Enter one to four addresses including at least one IPv4 resolver.");
            return addresses.Where(x=>x.Contains(".")).ToArray();
        }
        static string Vault {get{return Path.Combine(Root,"profiles.bin");}}
        static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=19000000,RecursionLimit=12};}
        public static Preferences Load(){
            if(!File.Exists(Vault))return new Preferences();
            try{
                var raw=System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(Vault),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
                try{var s=Json().Deserialize<Preferences>(Encoding.UTF8.GetString(raw));s.Resolvers();if(s.Profiles==null)throw new Exception();return s;}
                finally{Array.Clear(raw,0,raw.Length);}
            }catch{throw new Notice("Could not unlock the local profile store. Open Umbra under the same Windows account. The file has been preserved.");}
        }
        public void Save(){
            string tmp=Vault+"."+Guid.NewGuid().ToString("N")+".new";
            try{
                Directory.CreateDirectory(Root);
                byte[] raw=Encoding.UTF8.GetBytes(Json().Serialize(this));
                try{File.WriteAllBytes(tmp,System.Security.Cryptography.ProtectedData.Protect(raw,null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}
                finally{Array.Clear(raw,0,raw.Length);}
                if(File.Exists(Vault))File.Replace(tmp,Vault,null);else File.Move(tmp,Vault);
            }catch{throw new Notice("Could not write the encrypted profile store. Check disk space and permissions.");}
            finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}
        }
        public void Add(Profile item){
            if(!item.Linked && Profiles.Count(x=>!x.Linked)>=25)throw new Notice("This version supports up to 25 imported profiles in addition to server links.");
            if(Profiles.Any(x=>String.Equals(x.Name,item.Name,StringComparison.OrdinalIgnoreCase)))throw new Notice("That name is already in use. Rename the file before importing.");
            Profiles.Add(item);if(Current==null)Selected=item.Id;
        }
        public void Remove(Profile p){Profiles.Remove(p);if(Selected==p.Id)Selected=Profiles.Count>0?Profiles[0].Id:null;}
    }
}