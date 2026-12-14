using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Globalization;
namespace Umbra {
internal partial class Desktop {
    const string fg="#F4F3F7",soft="#A5A7BC",muted="#9295AB",gold="#FFB474",aqua="#75EACB",violet="#BCACFF",blue="#88C5FF",panel="#ED10111D",edge="#343340";
    internal Canvas Surface=new Canvas{Width=1120,Height=746,Background=B("#06070D"),ClipToBounds=true};
    Orbit sky=new Orbit();
    TextBlock downloaded,uploaded,clock,total;
    static Brush B(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
    static DropShadowEffect Glow(string c,double intensity=.55,double blur=17){return new DropShadowEffect{ShadowDepth=0,Color=(Color)ColorConverter.ConvertFromString(c),BlurRadius=blur,Opacity=intensity};}
    static T Add<T>(Panel root,T child,double x,double y,double w=Double.NaN,double h=Double.NaN) where T:FrameworkElement {
        Canvas.SetLeft(child,x);Canvas.SetTop(child,y);if(!Double.IsNaN(w))child.Width=w;if(!Double.IsNaN(h))child.Height=h;root.Children.Add(child);return child;
    }
    static TextBlock Txt(Panel root,string text,double x,double y,double size,string color=fg,bool bold=false,double width=Double.NaN,bool center=false){
        var t=new TextBlock{Text=text,Foreground=B(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,FontFamily=new FontFamily("Segoe UI"),TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=center?TextAlignment.Center:TextAlignment.Left};
        return Add(root,t,x,y,width);
    }
    static Border Box(Panel a,double x,double y,double w,double h,double radius,string color,string outline=null){
        var e=new Border{CornerRadius=new CornerRadius(radius),Background=B(color),BorderBrush=outline==null?null:B(outline),BorderThickness=new Thickness(outline==null?0:1)};
        return Add(a,e,x,y,w,h);
    }
    static Canvas Group(){return new Canvas{Background=Brushes.Transparent};}
    static void Line(Panel root,double x,double y,double w,double h){Box(root,x,y,w,h,0,"#302F40");}
    static void Glyph(Panel root,string name,double x,double y,double size,string color,bool shine=false){
        string path;
        switch(name){
            case "power":path="M12,2 L12,11 M5.7,5.6 A9,9 0 1 0 18.3,5.6";break;
            case "home":path="M3,10 L12,2 21,10 21,21 15,21 15,14 9,14 9,21 3,21 Z";break;
            case "profiles":path="M3,4 L21,4 21,10 3,10 Z M3,14 L21,14 21,20 3,20 Z M6,7 L7,7 M6,17 L7,17";break;
            case "settings":path="M3,6 H8 M13,6 H21 M3,12 H12 M17,12 H21 M3,18 H6 M11,18 H21 M8,6 A2.5,2.5 0 1 1 13,6 A2.5,2.5 0 1 1 8,6 M12,12 A2.5,2.5 0 1 1 17,12 A2.5,2.5 0 1 1 12,12 M6,18 A2.5,2.5 0 1 1 11,18 A2.5,2.5 0 1 1 6,18";break;
            case "globe":path="M2,12 A10,10 0 1 1 22,12 A10,10 0 1 1 2,12 M2,12 H22 M12,2 C5,7 5,17 12,22 C19,17 19,7 12,2 Z";break;
            case "dns":path="M12,2 L21,6 21,11 Q21,18 12,22 Q3,18 3,11 L3,6 Z M8,12 L11,15 16,9";break;
            case "down":path="M12,3 V17 M6,11 L12,17 18,11 M4,21 H20";break;
            case "up":path="M12,17 V3 M6,9 L12,3 18,9 M4,21 H20";break;
            case "time":path="M2,12 A10,10 0 1 1 22,12 A10,10 0 1 1 2,12 M12,6 V12 L16,15";break;
            case "chart":path="M3,13 H7 L10,4 14,20 17,11 H21";break;
            case "more":path="M9,5 L16,12 9,19";break;
            case "add":path="M12,4 V20 M4,12 H20";break;
            case "back":path="M20,12 H4 M11,5 L4,12 11,19";break;
            case "close":path="M5,5 L19,19 M19,5 L5,19";break;
            case "search":path="M3,10 A7,7 0 1 0 17,10 A7,7 0 1 0 3,10 M15,15 L21,21";break;
            case "favorite":path="M12,2 L15,8.5 22,9.5 17,14.5 18,21.7 12,18.25 6,21.7 7,14.5 2,9.5 9,8.5 Z";break;
            case "star":path="M12,2 Q13,10 22,12 Q13,13 12,22 Q11,13 2,12 Q11,10 12,2 Z";break;
            case "edit":path="M3,21 L4,16 17,3 21,7 8,20 Z M14,6 L18,10";break;
            case "lock":path="M5,10 H19 V21 H5 Z M8,10 V7 A4,4 0 0 1 16,7 V10 M12,14 V17";break;
            case "check":path="M4,12 L10,18 20,6";break;
            default:path="M4,7 H20 M9,7 V4 H15 V7 M6,7 L7,21 H17 L18,7 M10,11 V17 M14,11 V17";break;
        }
        var line=new Path{Data=Geometry.Parse(path),Stroke=B(color),StrokeThickness=name=="power"?1.6:1.72,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        if(name=="favorite" && shine)line.Fill=B(color);
        var pane=new Canvas{Width=24,Height=24};pane.Children.Add(line);
        var v=Add(root,new Viewbox{Child=pane},x,y,size,size);if(shine)v.Effect=Glow(color,.86,12);
    }
    static void Badge(Panel root,string name,double x,double y,string accent){
        Box(root,x,y,46,46,15,"#14"+accent.Substring(1),"#42"+accent.Substring(1));Glyph(root,name,x+11,y+11,24,accent,true);
    }
    internal Button Hit(Panel root,string title,Canvas content,double x,double y,double w,double h,Action action,string glow=gold,double radius=14){
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(ContentPresenter.ContentSourceProperty,"Content");
        content.Width=w;content.Height=h;
        var b=Add(root,new Button{Content=content,Template=new ControlTemplate(typeof(Button)){VisualTree=presenter},Cursor=Cursors.Hand,Focusable=true,Background=Brushes.Transparent},x,y,w,h);
        System.Windows.Automation.AutomationProperties.SetName(b,title);
        var hl=Box(content,0,0,w,h,radius,"#0A"+glow.Substring(1),"#76"+glow.Substring(1));hl.IsHitTestVisible=false;hl.Effect=Glow(glow,.9,23);hl.Opacity=0;
        b.MouseEnter+=(s,e)=>hl.Opacity=1;b.MouseLeave+=(s,e)=>hl.Opacity=b.IsKeyboardFocused?.85:0;
        b.GotKeyboardFocus+=(s,e)=>hl.Opacity=1;b.LostKeyboardFocus+=(s,e)=>hl.Opacity=0;
        b.Click+=(s,e)=>Guard(action);return b;
    }
    void Pill(Panel parent,string title,double x,double y,double w,Action act,bool solid=false,string accent=gold){
        var g=Group();
        var bx=Box(g,0,0,w,42,13,solid?accent:"#CC181824",solid?null:edge);
        if(solid)bx.Effect=Glow(accent,.31,23);
        Txt(g,title,0,10,15,solid?"#160F14":fg,true,w,true);Hit(parent,title,g,x,y,w,42,act,accent);
    }
    TextBox Field(Canvas a,string value,string hint,double x,double y,double width){
        Box(a,x,y,width,45,13,"#DD0A0B13",edge);
        var t=Add(a,new TextBox{Foreground=B(fg),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Text=value,FontSize=16,CaretBrush=B(gold),VerticalContentAlignment=VerticalAlignment.Center,MaxLength=220,ToolTip=hint},x+15,y,width-30,45);
        System.Windows.Automation.AutomationProperties.SetName(t,hint);
        var placeholder=Txt(a,hint,x+16,y+11,15,muted);placeholder.IsHitTestVisible=false;
        Action sync=()=>placeholder.Visibility=String.IsNullOrEmpty(t.Text)?Visibility.Visible:Visibility.Hidden;sync();t.TextChanged+=(s,e)=>sync();return t;
    }
    static readonly ImageSource brand=ReadMark();
    static ImageSource ReadMark(){
        using(var f=Assets.Open("mark.png")){
            var b=new System.Windows.Media.Imaging.BitmapImage();
            b.BeginInit();b.StreamSource=f;b.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            b.EndInit();b.Freeze();return b;
        }
    }
    internal void Paint(){
        var a=Surface;a.Children.Clear();downloaded=uploaded=clock=total=null;
        sky.Subdued=page!="Overview";Add(a,sky,0,75,1120,476);
        Add(a,new Image{Source=brand},35,13,54,54);
        Txt(a,"Umbra",97,17,28,fg,true);Txt(a,"VPN",193,28,15,gold,true);
        string[] nav={"Overview","Profiles","Activity","Settings"};string[] icons={"home","profiles","chart","settings"};
        for(int i=0;i<4;i++){
            string label=nav[i];bool active=page==label || (page=="DNS" && i==3) || (page=="Servers" && i==1);
            var g=Group();string c=active?gold:soft;
            Glyph(g,icons[i],13,12,19,c,active);Txt(g,label,42,9,16,c,true);
            if(active){Box(g,11,57,102,2,1,gold).Effect=Glow(gold,1,13);}
            Hit(a,label,g,290+i*137,18,128,43,()=>Navigate(label));
        }
        string tint=Online?aqua:Busy?gold:soft;
        Box(a,915,20,161,40,20,"#12"+tint.Substring(1),"#40"+tint.Substring(1));
        Box(a,935,36,8,8,4,tint).Effect=Glow(tint,1,11);
        Txt(a,Online?"Connected":Busy?(phase):"Disconnected",953,28,15,tint,true,120);
        Line(a,0,78,1120,1);
        if(page=="Overview")Overview();else if(page=="Activity")Activity();else if(page=="Profiles")Profiles();else if(page=="DNS")Resolvers();else if(page=="Servers")Servers();else Settings();
        if(!String.IsNullOrEmpty(error)){
            var n=Group();Box(n,0,0,836,64,16,"#FF311D26","#C77777");
            var t=Txt(n,error,20,10,15,"#FFE2E6",true,752);t.TextWrapping=TextWrapping.Wrap;t.Height=45;
            Glyph(n,"close",796,22,20,"#FFB1AB");Hit(a,"Dismiss",n,142,667,836,64,()=>{error=null;Paint();},"#FF9688");
        }
        Motion();
    }
    void Overview(){
        var a=Surface;
        var core=Group();string tint=Online?aqua:gold;
        Glyph(core,"power",58,36,62,tint,true);
        string power=Online?"Disconnect":Busy?"Cancel":p.Current==null?"Import profile":"Connect";
        Txt(core,power,0,103,18,fg,true,178,true);
        var v=Hit(a,power,core,471,211,178,178,Power,tint,89);
        v.ToolTip=power;
        string note=DnsPending?"DNS changes pending until reconnect":Online?"OpenVPN  ·  Tunnel active":Busy?phase:p.Current==null?"Import an .ovpn file to get started":"Ready to connect";
        Txt(a,note,140,464,15,soft,false,840,true);
        Box(a,46,517,1028,101,24,"#EE10111B",edge);
        var profile=Group();Badge(profile,IsLinked?"globe":"profiles",19,24,gold);
        Txt(profile,"VPN profile",84,18,14,soft,true);
        Txt(profile,p.Current==null?"Add a profile":p.Current.Name,84,40,20,fg,true,345);
        Glyph(profile,"more",439,35,20,soft);
        Hit(a,"Manage profiles",profile,53,521,480,93,()=>Navigate("Profiles"),gold,19);
        Line(a,541,539,1,57);
        var dns=Group();Badge(dns,"dns",24,24,violet);Txt(dns,"DNS resolver",87,18,14,soft,true);
        Txt(dns,ActiveDns,87,40,18,fg,true,347);Glyph(dns,"more",473,35,20,soft);
        Hit(a,"DNS settings",dns,551,521,514,93,()=>Navigate("DNS"),violet,19);
        string[] names={"Download","Upload","Total traffic","Session time"};
        string[] glyphs={"down","up","chart","time"};string[] colors={aqua,blue,violet,gold};
        var metrics=new TextBlock[4];
        for(int i=0;i<4;i++){
            double x=71+258*i;
            if(i!=0)Line(a,x-29,657,1,49);
            Glyph(a,glyphs[i],x,648,20,colors[i],true);Txt(a,names[i],x+29,648,14,soft,true);
            metrics[i]=Txt(a,"—",x,674,23,fg,true,218);
        }
        Hit(a,"Show activity",Group(),46,631,1028,94,()=>Navigate("Activity"),blue,18);
        downloaded=metrics[0];uploaded=metrics[1];total=metrics[2];clock=metrics[3];UpdateValues();
    }
    static string Format(double n){
        int u=0;string[] units={"B","KB","MB","GB","TB"};
        while(n>=1024 && u<units.Length-1){n/=1024;u++;}return n.ToString(n>=100||u==0?"0":"0.0",CultureInfo.InvariantCulture)+" "+units[u];
    }
    void UpdateValues(){
        if(downloaded==null)return;
        bool show=Online && p.ShowRates;
        downloaded.Text=show?Format(rateRx)+"/s":"—";uploaded.Text=show?Format(rateTx)+"/s":"—";
        total.Text=show?Format(rx+tx):"—";clock.Text=Online?elapsed.Elapsed.ToString(@"hh\:mm\:ss"):"—";
    }
}
}
