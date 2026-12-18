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

namespace Umbra.Provider {
    using Umbra;
    internal class Access {
        public int Last {get;set;}
        public List<string> Visits {get;set;}
        public static Access Read() {
            try{
                var file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RewirePC","preferences.json");
                var a=new JavaScriptSerializer().Deserialize<Access>(File.ReadAllText(file));
                if(a!=null && a.Visits!=null)return a;
            }catch{}
            return new Access{Visits=new List<string>()};
        }
    }
    internal class Rule {
        public bool enabled {get;set;}
        public int duration_seconds {get;set;}
        public string type {get;set;}
        public int Seconds {get{return duration_seconds>0 && duration_seconds<=600?duration_seconds:10;}}
        public string Key(int id) {
            if(type!="facebook_visit_duration" && type!="youtube_visit_duration")throw new Notice("The provider has changed its visit requirements. Check the official app.");
            return "rewire_youtube_gate_v3|"+id+"|"+Api.Channel+"|"+Seconds;
        }
    }
    internal class Config {
        public bool? maintenance_mode {get;set;}
        public Rule gate {get;set;}
        public string announcement {get;set;}
    }
    internal class Country {public string name {get;set;} public string code {get;set;} public int id {get;set;}}
    internal class Server {
        public int id {get;set;}
        public Country country {get;set;}
        public string name {get;set;}
        public string protocol {get;set;}
        public string status {get;set;}
        public bool connection_available {get;set;}
        public Rule gate {get;set;}
        public bool Available {get{return status=="available" && connection_available;}}
        public string Title {get{return country.name+" · "+name;}}
        public KeyValuePair<string,int> Pending(Config app, Access prefs) {
            if(app==null || app.maintenance_mode!=false || app.gate==null || gate==null)
                throw new Notice("The provider is unavailable or the access policy could not be checked.");
            if(app.gate.enabled && !prefs.Visits.Contains(app.gate.Key(0))) return new KeyValuePair<string,int>(app.gate.Key(0),app.gate.Seconds);
            if(gate.enabled && (!app.gate.enabled || gate.Key(0)!=app.gate.Key(0)) && !prefs.Visits.Contains(gate.Key(id)))
                return new KeyValuePair<string,int>(gate.Key(id),gate.Seconds);
            return new KeyValuePair<string,int>();
        }
    }
    internal class Envelope<T> { public T data {get;set;} public Meta meta {get;set;} }
    internal class Meta {public int last_page {get;set;}}
    internal class Profile {public string profile {get;set;}}
    internal class Catalogue { public Config App; public List<Server> Servers; }

    internal static class Api {
        static Api(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;}
        public const string Channel="https://www.youtube.com/@tahmidxtech";
        const string Base="https://api.vpn.tahmidx.tech/api/v1/";
        static async Task<string> Read(string url,CancellationToken token) {
            using (var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false})) {
                client.Timeout=TimeSpan.FromSeconds(14); client.MaxResponseContentBufferSize=1048576;
                client.DefaultRequestHeaders.UserAgent.ParseAdd("UmbraVPN/1.1.2");
                client.DefaultRequestHeaders.ConnectionClose=true;
                client.DefaultRequestHeaders.Accept.ParseAdd(url.StartsWith(Base)?"application/json":"text/plain");
                client.DefaultRequestHeaders.CacheControl=new System.Net.Http.Headers.CacheControlHeaderValue{NoCache=true,NoStore=true};
                using(var res=await client.GetAsync(url,token).ConfigureAwait(false)) {
                    if(!res.IsSuccessStatusCode) throw new Notice("The service returned HTTP "+(int)res.StatusCode+". Try again later.");
                    return await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
        }
        static async Task<Envelope<T>> Get<T>(string route,CancellationToken ct) where T:class {
            string raw=await Read(Base+route,ct).ConfigureAwait(false);
            var e=new JavaScriptSerializer{MaxJsonLength=1048576,RecursionLimit=24}.Deserialize<Envelope<T>>(raw);
            if(e==null||e.data==null)throw new Notice("The provider sent an incomplete response.");
            return e;
        }
        public static async Task<Catalogue> Load(CancellationToken token) {
            var result=new Catalogue{Servers=new List<Server>()};
            result.App=(await Get<Config>("app-config",token).ConfigureAwait(false)).data;
            if(result.App.maintenance_mode==true)throw new Notice("The provider is undergoing maintenance.");
            for(int i=1;i<=50;i++) {
                var page=await Get<Server[]>("servers?page="+i+"&per_page=100",token).ConfigureAwait(false);
                result.Servers.AddRange(page.data.Where(s=>s!=null && s.id>0 && s.country!=null && !String.IsNullOrWhiteSpace(s.name) && !String.IsNullOrEmpty(s.country.name) && !String.IsNullOrEmpty(s.country.code)));
                if(page.meta==null || page.meta.last_page<=i)break;
            }
            if(result.Servers.Count==0)throw new Notice("No server locations are available.");
            return result;
        }
        public static async Task<string> Prepare(Server s,Config app,Access prefs,string[] resolvers,CancellationToken ct) {
            if(!s.Available || s.Pending(app,prefs).Key!=null) throw new Notice("The provider requires a new visit. Complete it in the original client or choose an imported profile.");

            string data=(await Get<Profile>("servers/"+s.id+"/profile",ct).ConfigureAwait(false)).data.profile;
            ct.ThrowIfCancellationRequested();
            return Policy.Build(data,resolvers);
        }
    }
    internal static class Connector {
        public static async Task<string> Open(int id,string[] resolvers,CancellationToken ct){
            var cat=await Api.Load(ct);
            var server=cat.Servers.FirstOrDefault(x=>x.id==id);
            if(server==null || !server.Available)throw new Notice("This location is unavailable. Choose another profile.");
            var access=Access.Read();
            return await Api.Prepare(server,cat.App,access,resolvers,ct);
        }
    }
}