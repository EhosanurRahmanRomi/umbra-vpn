#if CHECKS
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Collections.Generic;
namespace Umbra {
internal partial class Desktop {
    static Task<Provider.Catalogue> FixtureCatalogue(){
        var sample=new Provider.Catalogue{
            App=new Provider.Config{maintenance_mode=false,gate=new Provider.Rule{enabled=true,type="youtube_visit_duration",duration_seconds=10}},
            Servers=new List<Provider.Server>()
        };
        foreach(var line in Assets.Rows("locations.txt")){
            var parts=line[1].Split(new[]{" · "},StringSplitOptions.None);
            sample.Servers.Add(new Provider.Server{id=int.Parse(line[0]),country=new Provider.Country{name=parts[0],code=""},
                name=parts[1],protocol="udp",status="available",connection_available=true,gate=new Provider.Rule()});
        }
        return Task.FromResult(sample);
    }
    public int passed;
    void Ok(bool v,string label){if(!v)throw new Exception("Failed "+label);Console.WriteLine("PASS "+label);passed++;}
    static IEnumerable<T> Children<T>(DependencyObject n) where T:class{
        if(n is T)yield return n as T;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(n);i++)foreach(var v in Children<T>(VisualTreeHelper.GetChild(n,i)))yield return v;
    }
    void Layout(){Surface.Measure(new Size(1120,746));Surface.Arrange(new Rect(0,0,1120,746));Surface.UpdateLayout();}
    void Press(string action){
        Layout();
        var b=Children<Button>(Surface).FirstOrDefault(q=>System.Windows.Automation.AutomationProperties.GetName(q)==action);
        if(b==null)throw new Exception("Missing "+action+" in "+page);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Layout();
    }
    void Input(string value){Layout();Children<TextBox>(Surface).First().Text=value;Layout();}
    byte[] Shot(string name,double time=0){
        sky.Time=time;sky.InvalidateVisual();Layout();
        var b=new RenderTargetBitmap(1120,746,96,96,PixelFormats.Pbgra32);b.Render(Surface);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));
        using(var s=new MemoryStream()){png.Save(s);var data=s.ToArray();File.WriteAllBytes(Path.Combine(Preferences.Root,name+".png"),data);return data;}
    }
    public async Task Verify(){
        ((Viewbox)Content).Child=null;Content=null;Surface=new Canvas{Width=1120,Height=746,Background=B("#06070D"),ClipToBounds=true};sky=new Orbit();Paint();
        Ask=q=>false;
        Directory.CreateDirectory(Preferences.Root);
        Ok(!Online && !Busy && p.Current==null,"Empty start");Shot("empty");
        Ok(ServiceSession.RunHelper(new[]{"--service-session"})==2 &&
           ServiceSession.RunHelper(new[]{"--service-session","0","1",Guid.Empty.ToString("N")})==2,
           "Service helper rejects invalid session requests before opening the SCM");
        bool canceled=false;
        try { using(ServiceSession.Acquire(new CancellationToken(true))){} }
        catch(OperationCanceledException){canceled=true;}
        Ok(canceled,"Canceled connection never requests a service or elevation");
        Ok(Preferences.Load().Profiles.Count==0,"New accounts start with an empty profile library");
        Ok(brand.IsFrozen,"Window uses an immutable cached logo");
        var selected=new Profile{Id="server-12",ServerId=12,Name="Indonesia · ID-Jakarta"};
        p.Add(selected);p.Dns="adguard";p.Save();Paint();
        Ok(Preferences.Load().Current.Name==selected.Name,"Save and restore selection");
        var first=Shot("home",0);Ok(!first.SequenceEqual(Shot("moving",2.75)),"Different animation frames");
        localUp=true;phase="Connected";rx=42730569;tx=3307412;rateRx=1854720;rateTx=123123;
        Paint();Shot("connected",4);
        Ok(downloaded.Text.Contains("/s") && total.Text.Contains("MB"),"Render traffic");
        localUp=false;phase="Offline";Reset();Paint();
        session=new CancellationTokenSource();activeDnsKey=DnsKey;pendingDns=p.DnsName;localUp=true;phase="Connected";
        ChooseDns("manual","1.1.1.1");Ok(DnsPending && ActiveDns.Contains("AdGuard"),"Show actual DNS until reconnect");
        Press("Reconnect");Ok(Online && !session.IsCancellationRequested,"Cancel reconnect");
        Ask=q=>true;Press("Reconnect");Ok(session.IsCancellationRequested && switchId==p.Selected,"Reconnect schedules current profile after shutdown");
        switchId=null;session.Dispose();session=null;phase="Offline";Ask=q=>false;ChooseDns("adguard");
        Press("Settings");Shot("settings");
        Ok(!p.AutoConnect && !p.Retry,"Automatic actions start off");
        Press("Connect on launch");Ok(Preferences.Load().AutoConnect,"Save connect on launch");Press("Connect on launch");
        Press("Retry once");Ok(Preferences.Load().Retry,"Save retry once");Press("Retry once");
        Ok(Transient(new Notice("The server did not connect in time.")) && !Transient(new Notice("The VPN server certificate could not be verified.")) && !Transient(new Notice("The provider requires a new visit.")),"Retry classification excludes authorization and certificate failures");
        ChooseDns("manual","1.1.1.1");Press("Ad blocking");Ok(p.Dns=="adguard" && Preferences.Load().PreviousDns=="manual","Ad blocking selects AdGuard");
        Press("Ad blocking");Ok(p.Dns=="manual" && p.Resolvers()[0]=="1.1.1.1","Ad blocking restores custom DNS");
        ChooseDns("adguard");
        Press("Activity");Ok(page=="Activity" && routeLabel.Text.Contains("No active"),"Activity offline state");
        Press("Overview");Press("Show activity");Ok(page=="Activity","Dashboard link to activity");
        localUp=true;phase="Connected";desired=p.Resolvers();
        for(int sample=0;sample<120;sample++){rateRx=610000+449000*Math.Sin(.28*sample)+138000*Math.Cos(sample*1.93);rateTx=340000+241000*Math.Sin(sample*.41);Record();}
        result="192.0.2.28    ·    271 ms HTTPS";Paint();Shot("activity");
        Ok(incoming.Count==60 && outgoing.Count==60 && graph.Children.OfType<System.Windows.Shapes.Polyline>().Count()==2,"Keep 60 live samples and draw two traces");
        var summary=Summary();Ok(!summary.Contains("192.0.2.28") && !summary.Contains("94.140") && !summary.Contains(selected.Name),"Copied summary omits addresses and names");
        Press("Settings");Ok(result==null,"Hide public address on leaving Activity");localUp=false;phase="Offline";Reset();Paint();
        Press("Live background");Ok(!p.Motion && !Preferences.Load().Motion,"Disable animation");Press("Live background");Ok(p.Motion,"Enable animation");
        Press("Minimize to tray");Ok(Preferences.Load().Minimize,"Minimize preference");Press("Minimize to tray");
        Press("Traffic statistics");Ok(!Preferences.Load().ShowRates,"Toggle statistics");Press("Traffic statistics");
        Press("DNS resolver");Shot("dns");Press("Back");Ok(page=="Settings","Back to settings");
        foreach(var dns in Assets.Providers){
            Press("DNS resolver");Press(dns[0]);Ok(page=="Settings" && Preferences.Load().Dns==dns[0] && p.Resolvers().Length==2,dns[0]);
        }
        Press("DNS resolver");Press("Automatic");Ok(p.Resolvers().Length==0,"Automatic DNS");
        Press("Overview");Press("DNS settings");Input("1.1.1.1, 1.0.0.1");Press("Use custom DNS");
        Ok(p.Resolvers().Length==2 && p.Dns=="manual","Manual DNS");
        foreach(string bad in new[]{"127.0.0.1","0.0.0.0","127.1","::1","localhost","8.8.8.8, bad","fe80::1","","0","224.0.0.1","1.1.1.1:53","1.1.1.1,1.0.0.1,8.8.8.8,9.9.9.9,8.8.4.4"}){
            bool failed=false;try{ChooseDns("manual",bad);}catch(Notice){failed=true;}if(!failed)throw new Exception("unsafe DNS");
        }
        Ok(Preferences.Load().Custom=="1.1.1.1, 1.0.0.1","Reject twelve invalid entries without overwriting DNS");
        Press("Profiles");Shot("profiles");
        Press("Favorite "+selected.Name);Ok(Preferences.Load().Current.Favorite,"Save favorites");
        Press("Favorites");Ok(entries.Children.Count==1,"Favorites filter");
        Press("Favorite "+selected.Name);Ok(entries.Children[0] is TextBlock && !p.Current.Favorite,"Unpin with filter active");
        Press("All");Input("missing");Ok(entries.Children.Count==1&&entries.Children[0] is TextBlock,"No matching profiles");Input("jakarta");
        Press("Select "+selected.Name);Ok(page=="Overview","Profile selection");Press("Manage profiles");
        var fixture=Path.Combine(Preferences.Root,"Example.ovpn");
        string data="client\nremote 127.0.0.1 1194 udp\nproto udp\nncp-ciphers AES-256-GCM:AES-128-GCM\n<ca>\nfixture\n</ca>\n<cert>\nfixture\n</cert>\n<key>\nPRIVATE_TEST_MARKER\n</key>\n";
        File.WriteAllText(fixture,data);Pick=()=>fixture;
        Press("+   Import profile");Ok(p.Current.Name=="Example" && p.Profiles.Count==2,"Import private profile");
        Press("Imported");Ok(entries.Children.Count==1 && !p.Current.Linked,"Imported filter");
        Press("All");Ok(entries.Children.Count==2,"All profiles view");
        Ok(!Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(Preferences.Root,"profiles.bin"))).Contains("PRIVATE_TEST_MARKER")&&Preferences.Load().Current.Config==data,"Protected data round-trip");
        Ok(p.Current.Build(p).Contains("data-ciphers AES-256-GCM:AES-128-GCM") && p.Current.Build(p).Contains("dhcp-option DNS 1.1.1.1"),"Legacy cipher and DNS application");
        Press("+   Import profile");Ok(error!=null && p.Profiles.Count==2,"Duplicate rejected");Press("Dismiss");
        var profile=p.Current;Rename(profile,"Travel");Ok(Preferences.Load().Current.Name=="Travel","Rename persisted");
        Press("Remove");Ok(p.Profiles.Count==2,"Removal cancellation");Ask=q=>true;Press("Remove");
        Ok(p.Profiles.Count==1 && File.Exists(fixture),"Delete encrypted copy only");
        foreach(var bad in new[]{"up script","script-security 2","plugin test","config path","management 127.0.0.1 1000","<key>\nextra\n</key>","remote test 90000"}){
            bool rejected=false;try{Policy.Build(data+bad,new string[0]);}catch(Notice){rejected=true;}
            if(!rejected)throw new Exception("unsafe option");
        }
        Ok(true,"Reject seven unsafe or malformed profile cases");
        Press("Browse servers");
        for(int i=0;i<700&&loading;i++)await Task.Delay(80);
        Ok(catalogue!=null,"Offline catalogue fixture");Shot("servers");
        foreach(var s in catalogue.Servers){
            Input(s.name.ToUpperInvariant());
            if(!Children<Button>(network).Any(x=>System.Windows.Automation.AutomationProperties.GetName(x)==s.Title))throw new Exception("Server search");
        }
        Ok(true,"Search "+catalogue.Servers.Count+" servers");
        var srv=catalogue.Servers.First(s=>s.Available && s.id!=12);
        var empty=new Provider.Access{Visits=new List<string>()};
        Ok(srv.Pending(catalogue.App,empty).Key!=null,"Access still required for a new user");
        bool denied=false;
        try{await Provider.Api.Prepare(srv,catalogue.App,empty,new string[0],new CancellationToken(true));}catch(Notice){denied=true;}
        Ok(denied,"Unapproved visit stops before profile retrieval");
        Input(srv.name);Press(srv.Title);Ok(page=="Profiles" && p.Current.ServerId==srv.id,"Add server");
        Press("Select "+selected.Name);Ok(p.Current.ServerId==12,"Switch selection back");
        p.AddLocations();p=Preferences.Load();
        Ok(catalogue.Servers.All(s=>p.Profiles.Count(x=>x.ServerId==s.id)==1),"All fixture server IDs preserved once in profile library");
        Ok(p.Current.ServerId==12 && p.Profiles.Count(x=>x.Linked)==catalogue.Servers.Count,"Migration preserves Jakarta selection");
        foreach(var s in catalogue.Servers){
            Navigate("Profiles");Input(s.name);Press("Select "+s.Title);
            if(p.Current.ServerId!=s.id || Preferences.Load().Current.ServerId!=s.id)throw new Exception("Location selection mismatch");
        }
        Ok(true,"Select and persist all "+catalogue.Servers.Count+" server links through WPF");
        p.Add(Profile.Import(fixture));p.Save();
        Ok(Preferences.Load().Profiles.Count==catalogue.Servers.Count+1,"Imported profile coexists with all linked servers");
        p.Selected="server-12";p.Save();Navigate("Profiles");Press("Favorite "+selected.Name);Shot("all-servers");
        var removed=p.Profiles.First(x=>x.Linked && x.ServerId!=12);
        Remove(removed);p=Preferences.Load();p.AddLocations();
        Ok(!p.Profiles.Any(x=>x.Id==removed.Id),"Unlinked entries stay removed on restart");
        Ok(!Directory.GetFiles(Preferences.Root,"session-*.ovpn").Any(),"No temporary profile remains");
        File.Delete(fixture);
    }
}
internal class Checks {
    [STAThread]static int Main(){
        var app=new Application();int rc=1;SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        Preferences.Root=Path.Combine(Preferences.Root,Guid.NewGuid().ToString("N"));
        var w=new Desktop(new Preferences(),true);
        app.Dispatcher.BeginInvoke(new Action(async ()=>{
            try{await w.Verify();Console.WriteLine("Passed "+w.passed);rc=0;}
            catch(Exception e){Console.WriteLine(e.ToString());}finally{app.Shutdown();}
        }));app.Run();return rc;
    }
}
}
#endif
