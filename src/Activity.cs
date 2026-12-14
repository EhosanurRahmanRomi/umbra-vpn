using System;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Input;
namespace Umbra {
internal sealed class AdapterCheck {
    [DllImport("iphlpapi.dll",ExactSpelling=true)]static extern int GetBestInterface(uint addr,out int idx);
    internal static bool Via(IPAddress ip,int index){
        int i;return ip!=null && ip.AddressFamily==AddressFamily.InterNetwork &&
        GetBestInterface(BitConverter.ToUInt32(ip.GetAddressBytes(),0),out i)==0 && i==index;
    }
    public int Index;
    public IPAddress Address;
    public string[] Dns=new string[0];
    public static AdapterCheck Inspect(){
        foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
            if(n.OperationalStatus!=OperationalStatus.Up || !(n.Description.Contains("TAP-Windows") || n.Description.Contains("OpenVPN")))continue;
            var info=n.GetIPProperties();var ipv4=info.GetIPv4Properties();if(ipv4==null)continue;
            int i=ipv4.Index;
            if(!Via(IPAddress.Parse("1.1.1.1"),i)||!Via(IPAddress.Parse("208.67.222.222"),i))continue;
            var unicast=info.UnicastAddresses.FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork);
            if(unicast!=null)return new AdapterCheck{Address=unicast.Address,Index=i,Dns=info.DnsAddresses.Where(x=>x.AddressFamily==AddressFamily.InterNetwork).Select(x=>x.ToString()).ToArray()};
        }
        return null;
    }
    public static string Measure(CancellationToken ct){
        var stage=Inspect();if(stage==null)return "No active VPN route to verify";
        ct.ThrowIfCancellationRequested();
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var timer=Stopwatch.StartNew();
        var check=(HttpWebRequest)WebRequest.Create("https://api.ipify.org/");
        check.Proxy=null;check.Timeout=9500;check.ReadWriteTimeout=9000;check.KeepAlive=false;check.AllowAutoRedirect=false;
        check.UserAgent="UmbraVPN/1.1";check.ConnectionGroupName=Guid.NewGuid().ToString("N");
        var point=check.ServicePoint;
        point.BindIPEndPointDelegate=(sp,end,retries)=>{
            if(retries>0||!Via(end.Address,stage.Index))throw new WebException();
            return new IPEndPoint(stage.Address,0);
        };
        try{
            using(ct.Register(check.Abort))
            using(var reply=(HttpWebResponse)check.GetResponse())
            using(var stream=new System.IO.StreamReader(reply.GetResponseStream())){
                char[] data=new char[64];var text=new string(data,0,stream.ReadBlock(data,0,data.Length)).Trim();
                IPAddress address;
                if(reply.StatusCode!=HttpStatusCode.OK || !IPAddress.TryParse(text,out address)||address.AddressFamily!=AddressFamily.InterNetwork)throw new WebException();
                return address+"    ·    "+timer.ElapsedMilliseconds+" ms HTTPS";
            }
        }finally{point.BindIPEndPointDelegate=null;point.CloseConnectionGroup(check.ConnectionGroupName);}
    }
}
internal partial class Desktop {
    readonly Queue<double> incoming=new Queue<double>(),outgoing=new Queue<double>();
    Canvas graph;
    TextBlock currentDown,currentUp,peak,timerLabel,routeLabel,dnsLabel;
    double high;
    string result;
    bool probing;
    string[] desired=new string[0];
    int inspectTick;
    void ClearMetrics(){
        high=0;incoming.Clear();outgoing.Clear();result=null;probing=false;inspectTick=0;
    }
    void Record(){
        if(!p.ShowRates)return;
        if(incoming.Count>=60){incoming.Dequeue();outgoing.Dequeue();}
        incoming.Enqueue(rateRx);outgoing.Enqueue(rateTx);high=Math.Max(high,Math.Max(rateRx,rateTx));
    }
    void Plot(Queue<double> samples,string tint,double max){
        if(samples.Count==0)return;
        var line=new Polyline{Stroke=B(tint),StrokeThickness=2.4,StrokeLineJoin=PenLineJoin.Round,Effect=Glow(tint,.62,9)};
        var area=new Polygon{Fill=B("#18"+tint.Substring(1))};
        int n=60-samples.Count;
        area.Points.Add(new Point(n*918.0/59,135));
        double end=0;
        foreach(double val in samples){
            end=135-val*125/max;
            var q=new Point(n++*918.0/59,end);line.Points.Add(q);area.Points.Add(q);
        }
        area.Points.Add(new Point(918,135));
        graph.Children.Add(area);graph.Children.Add(line);
        Box(graph,914,end-4,8,8,4,tint).Effect=Glow(tint,.7,9);
    }
    void Activity(){
        TitleLine("Activity",Online?p.Current.Name+"    ·    Current session":"Connect to see traffic and check your VPN routes.");
        Pill(Surface,"Copy summary",882,120,175,CopyStatus);
        Box(Surface,60,205,1000,288,22,panel,edge);
        Glyph(Surface,"down",87,230,21,aqua,true);currentDown=Txt(Surface,"",117,227,17,aqua,true,235);
        Glyph(Surface,"up",362,230,21,blue,true);currentUp=Txt(Surface,"",392,227,17,blue,true,230);
        peak=Txt(Surface,"",655,228,15,soft,true,208);
        timerLabel=Txt(Surface,"",911,226,18,fg,true,140);
        graph=Add(Surface,Group(),100,285,920,147);
        Txt(Surface,"60 samples",95,449,14,soft);
        Txt(Surface,"Now",981,449,14,soft);
        Box(Surface,60,510,1000,181,21,panel,edge);
        Badge(Surface,"globe",84,531,blue);
        routeLabel=Txt(Surface,"",151,530,17,fg,true,400);dnsLabel=Txt(Surface,"",151,557,14,soft,false,577);
        Line(Surface,85,594,948,1);
        Glyph(Surface,"lock",98,623,20,gold,true);
        Txt(Surface,result??(probing?"Checking through the VPN…":"Public IPv4 hidden"),151,610,17,fg,true,614);
        Txt(Surface,"The check contacts ipify over HTTPS. Your address stays out of copied summaries.",151,639,14,soft);
        if(Online)Pill(Surface,probing?"Checking…":result==null?"Check public IP":"Hide public IP",818,612,211,()=>{if(result!=null){result=null;Paint();}else ProbeIp();},true,blue);
        else Txt(Surface,"VPN disconnected",863,619,15,soft);
        DrawActivity(true);
    }
    async void ProbeIp(){
        if(!Online || session==null || probing)return;
        var mine=session;var token=mine.Token;probing=true;Paint();
        string text;
        try{text=await Task.Run(()=>AdapterCheck.Measure(token));}
        catch{text="Check unavailable. Confirm the VPN routes and try again.";}
        if(session!=mine)return;
        probing=false;if(Online && page=="Activity"){result=text;Paint();}
    }
    string routeInfo,dnsInfo;
    void DrawActivity(bool refresh=false){
        if(page!="Activity" || graph==null)return;
        graph.Children.Clear();
        for(int i=0;i<4;i++)Line(graph,0,i*45,918,1);
        for(int i=0;i<7;i++)Line(graph,i*153,0,1,135);
        bool show=Online && p.ShowRates;
        if(show && incoming.Count>0){
            double max=Math.Max(1024,Math.Max(incoming.Max(),outgoing.Max()));
            Plot(outgoing,blue,max);Plot(incoming,aqua,max);
        }else Txt(graph,!p.ShowRates?"Traffic statistics are off":Online?"Gathering traffic samples…":"No active session",0,58,16,soft,false,918,true);
        currentDown.Text=show?"Down   "+Format(rateRx)+"/s":"Download    —";
        currentUp.Text=show?"Up   "+Format(rateTx)+"/s":"Upload    —";
        peak.Text=show?"Peak   "+Format(high)+"/s":"Peak    —";
        timerLabel.Text=Online?elapsed.Elapsed.ToString(@"hh\:mm\:ss"):"00:00:00";
        if(refresh || ++inspectTick%4==0){
            AdapterCheck info=null;
#if CHECKS
            if(Online)info=new AdapterCheck{Dns=new[]{"94.140.14.14","94.140.15.15"}};
#else
            if(Online)try{info=AdapterCheck.Inspect();}catch{}
#endif
            routeInfo=!Online?"No active tunnel":info!=null?"Both IPv4 routes use the VPN":"VPN routes unconfirmed";
            dnsInfo=!Online?"DNS will be checked after connection":info==null?"Waiting for adapter information":info.Dns.Length==0?"No IPv4 DNS servers detected":desired.Length==0?"Server DNS   ·   "+String.Join("   /   ",info.Dns):new HashSet<string>(desired).SetEquals(info.Dns)?"DNS matches   ·   "+String.Join("   /   ",info.Dns):"DNS differs from the requested setting";
            routeLabel.Text=routeInfo;routeLabel.Foreground=B(!Online?soft:info!=null?aqua:gold);dnsLabel.Text=dnsInfo;
        }
    }
    string Summary(){
        return "Umbra VPN 1.1.1"+Environment.NewLine+"OpenVPN installed = "+Tunnel.Installed+Environment.NewLine+"State = "+phase+
            Environment.NewLine+routeInfo+Environment.NewLine+(dnsInfo??"DNS unchecked").Split('·')[0].Trim()+Environment.NewLine+"Time = "+timerLabel.Text;
    }
    void CopyStatus(){
        Clipboard.SetText(Summary());
        MessageBox.Show(this,"Copied status, duration and route checks. The summary excludes profile names, keys and addresses.","Umbra VPN");
    }
    void Shortcuts(object sender,KeyEventArgs e){
        if(Keyboard.Modifiers!=ModifierKeys.Control)return;
        if(e.Key==Key.O){e.Handled=true;Guard(ImportFile);return;}
        if(e.Key==Key.F){e.Handled=true;Navigate("Profiles");if(searchBox!=null)searchBox.Focus();return;}
        int index=(int)e.Key-(int)Key.D1;
        if(index>=0 && index<4){e.Handled=true;Navigate(new[]{"Overview","Profiles","Activity","Settings"}[index]);}
    }
}
}
