using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
namespace Umbra {
internal partial class Desktop {
    Canvas entries;
    string filterMode="All";
    TextBox searchBox;
    ScrollViewer profilesScroll;
    void TitleLine(string title,string subtitle){
        Txt(Surface,title,60,111,33,fg,true);
        Txt(Surface,subtitle,61,164,16,soft,false,1006);
    }
    void Profiles(){
        TitleLine("Profiles",p.Link==null?"Choose a server or drop an .ovpn file into Umbra.":p.Profiles.Count(x=>x.Linked)+" saved servers    ·    "+p.Profiles.Count(x=>!x.Linked)+" imported profiles");
        Pill(Surface,"Browse servers",679,121,180,OpenServers);
        Pill(Surface,"+   Import profile",874,121,183,ImportFile,true);
        var field=Field(Surface,query,"Search profiles    ·    Ctrl + F",60,212,526);searchBox=field;field.TextChanged+=(s,e)=>{query=field.Text;Fill();profilesScroll.ScrollToTop();};
        int n=0;
        foreach(string mode in new[]{"All","Favorites","Imported"}){
            Pill(Surface,mode,602+155*n++,213,146,()=>{filterMode=mode;editing=null;Paint();},filterMode==mode);
        }
        entries=Group();entries.VerticalAlignment=VerticalAlignment.Top;
        profilesScroll=Add(Surface,new ScrollViewer{Content=entries,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},60,277,1001,366);
        Fill();Glyph(Surface,"lock",64,680,18,soft);
        Txt(Surface,"Imported profiles are encrypted for this Windows account. Provider links are checked at connection time.",94,677,15,soft);
    }
    void Fill(){
        entries.Children.Clear();int index=0;entries.Width=978;
        foreach(var item in p.Profiles.Where(x=>(filterMode=="All" || (filterMode=="Favorites"?x.Favorite:!x.Linked)) && x.Name.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0).OrderBy(x=>x==p.Current?0:x.Favorite?1:x.Linked?3:2)){
            bool selected=p.Current==item;
            var row=Add(entries,Group(),0,index++*91,978,81);
            Box(row,0,0,978,81,19,panel,selected?"#946444":edge);
            if(editing==item){
                var edit=Field(row,item.Name,"Profile name",17,18,644);edit.MaxLength=64;
                Action save=()=>Rename(item,edit.Text);
                edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Guard(save);};
                Pill(row,"Save",691,19,124,save,true);
                Pill(row,"Cancel",829,19,130,()=>{editing=null;Fill();});continue;
            }
            var main=Group();
            Badge(main,item.Linked?"globe":"profiles",16,17,item.Linked?gold:blue);
            Txt(main,item.Name,81,12,19,fg,true,428);
            Txt(main,item.Linked?"Linked server  ·  OpenVPN":"Local profile  ·  OpenVPN",81,43,14,soft);
            Txt(main,selected?(Online?"Connected":"Selected"):(Online?"Switch":"Select"),510,29,15,selected?aqua:soft,true,118,true);
            Hit(row,"Select "+item.Name,main,0,0,633,81,()=>Select(item),gold,19);
            var fav=Group();Glyph(fav,"favorite",11,11,22,item.Favorite?gold:soft,item.Favorite);
            Hit(row,"Favorite "+item.Name,fav,659,18,44,44,()=>{item.Favorite=!item.Favorite;p.Save();Fill();},gold,13).ToolTip=item.Favorite?"Remove from favorites":"Add to favorites";
            Pill(row,"Rename",729,19,108,()=>{editing=item;Fill();});
            Pill(row,item.Linked?"Unlink":"Remove",851,19,109,()=>Remove(item),false,"#FF9696");
        }
        if(index==0)Txt(entries,query.Length>0?"No matching profiles":filterMode=="Favorites"?"Star a profile to pin it here.":filterMode=="Imported"?"Import a standalone .ovpn file to see it here.":"No profiles yet. Import an .ovpn file to connect.",0,92,18,soft,false,978,true);
        entries.Height=Math.Max(200,index*91);
    }
    void ToggleRow(int index,string icon,string tint,string title,string detail,bool value,Action press){
        var g=Group();Box(g,0,0,490,85,18,panel,edge);Badge(g,icon,16,19,tint);
        Txt(g,title,79,14,17,fg,true,302);Txt(g,detail,79,43,13.5,soft,false,333);
        var sw=Box(g,416,28,53,29,15,value?tint:"#343645");if(value)sw.Effect=Glow(tint,.44,18);
        Box(g,value?443:420,32,21,21,11,value?"#10111A":soft);
        Hit(Surface,title,g,60+(index%2)*510,197+(index/2)*98,490,85,()=>{press();p.Save();Paint();},tint,18);
    }
    void ToggleAds(){
        if(p.Dns=="adguard" || p.Dns=="adguard-family"){
            p.Dns=String.IsNullOrEmpty(p.PreviousDns)?"auto":p.PreviousDns;p.PreviousDns=null;
        }else{p.PreviousDns=p.Dns;p.Dns="adguard";}
    }
    void Settings(){
        TitleLine("Settings","Saved on this PC. Closing Umbra disconnects the active session.");
        if(Online && DnsPending)Pill(Surface,"Reconnect",896,119,164,()=>Switch(p.Current),true,violet);
        ToggleRow(0,"power",aqua,"Connect on launch","Start with your selected profile.",p.AutoConnect,()=>p.AutoConnect=!p.AutoConnect);
        ToggleRow(1,"chart",blue,"Retry once","Retry a lost connection after 5 seconds.",p.Retry,()=>p.Retry=!p.Retry);
        ToggleRow(2,"star",gold,"Live background","Animate the disk, dust and stars.",p.Motion,()=>p.Motion=!p.Motion);
        ToggleRow(3,"home",violet,"Minimize to tray","Hide the window when minimized.",p.Minimize,()=>p.Minimize=!p.Minimize);
        ToggleRow(4,"chart",blue,"Traffic statistics","Show rates, totals and a live chart.",p.ShowRates,()=>{p.ShowRates=!p.ShowRates;ClearMetrics();});
        ToggleRow(5,"dns",aqua,"Ad blocking","Filter ad domains using AdGuard DNS.",p.Dns=="adguard"||p.Dns=="adguard-family",ToggleAds);
        var d=Group();Box(d,0,0,1000,78,19,panel,edge);Badge(d,"dns",16,16,violet);
        Txt(d,"DNS resolver",81,11,18,fg,true);
        Txt(d,DnsPending?"Pending. Reconnect to apply the new resolver.":"Applies the next time you connect.",81,40,14,soft);
        var dns=Txt(d,p.DnsName,532,25,15,violet,true,390);dns.TextAlignment=TextAlignment.Right;Glyph(d,"more",947,29,19,violet);
        Hit(Surface,"DNS resolver",d,60,491,1000,78,()=>Navigate("DNS"),violet,19);
        Box(Surface,60,586,1000,110,18,"#DB0F101B",edge);
        Txt(Surface,"Umbra VPN   /   1.1.1    ·    "+(Tunnel.Installed?"OpenVPN detected":"OpenVPN required")+"    ·    Manual updates",84,599,16,fg,true);
        Txt(Surface,"Ctrl + 1–4   Pages          Ctrl + F   Find profile          Ctrl + O   Import          Esc   Back",84,629,14,soft);
        Txt(Surface,"No kill switch or per-app exclusions. Traffic can return to the regular network during a reconnect.",84,655,14,soft);
    }

    void Resolvers(){
        TitleLine("DNS resolver","Applies on the next connection. AdGuard’s filtering options block many ad domains.");
        Pill(Surface,"Back",944,121,112,()=>Navigate("Settings"));
        var field=Field(Surface,p.Custom,"IPv4 addresses, separated by commas",60,208,563);
        Action save=()=>ChooseDns("manual",field.Text);
        field.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Guard(save);};
        Pill(Surface,"Use custom DNS",637,209,193,save,p.Dns=="manual",violet);
        Pill(Surface,"Automatic",846,209,212,()=>ChooseDns("auto"),p.Dns=="auto",violet);
        var host=Group();host.Width=972;host.Height=560;
        int i=0;
        foreach(var provider in Assets.Providers){
            string key=provider[0];bool on=key==p.Dns;
            var g=Group();
            Box(g,0,0,475,70,16,panel,on?violet:edge);
            Txt(g,provider[1],18,9,17,fg,true);Txt(g,provider[2]+"   ·   "+provider[3].Split(',')[0],18,37,14,soft);
            if(on)Glyph(g,"check",429,23,23,violet,true);
            Hit(host,key,g,(i%2)*487,(i/2)*80,475,70,()=>ChooseDns(key),violet,16);i++;
        }
        Add(Surface,new ScrollViewer{Content=host,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},60,277,1000,389);
        Txt(Surface,"Umbra uses conventional IPv4 DNS. Apps using their own encrypted DNS can ignore these settings.",62,690,14,soft);
    }
}
}
