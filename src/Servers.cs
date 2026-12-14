using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
namespace Umbra {
internal partial class Desktop {
    Canvas network;
    async void OpenServers(){
        if(loading){Navigate("Servers");return;}
        loading=true;catalogue=null;Navigate("Servers");
        try{
#if CHECKS
            catalogue=await FixtureCatalogue();
#else
            catalogue=await Provider.Api.Load(CancellationToken.None);
#endif
        }
        catch{if(page=="Servers")error="The server catalogue is unavailable. Try again or import your own profile.";}
        finally{loading=false;if(page=="Servers")Paint();}
    }
    void Servers(){
        TitleLine("Servers",loading?"Checking available locations…":catalogue==null?"No catalogue available.":catalogue.Servers.Count+" locations   ·   Access is checked on each connection.");
        Pill(Surface,"Back",800,121,116,()=>Navigate("Profiles"));
        Pill(Surface,"Refresh",931,121,122,OpenServers);
        var field=Field(Surface,query,"Search by city, country or server",60,208,1000);
        field.TextChanged+=(s,e)=>{query=field.Text;FillServers();};
        network=Group();network.Width=972;
        Add(Surface,new ScrollViewer{Content=network,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},60,276,1000,406);
        FillServers();
    }
    void FillServers(){
        network.Children.Clear();int i=0;
        if(catalogue==null)return;
        foreach(var s in catalogue.Servers.Where(x=>(x.Title+" "+x.country.code).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0)){
            var row=Group();var existing=p.Profiles.FirstOrDefault(t=>t.ServerId==s.id);
            Box(row,0,0,476,70,16,panel,existing==null?edge:"#946444");
            Txt(row,s.country.name,17,9,17,fg,true,319);Txt(row,s.name+"   ·   "+(s.protocol??"").ToUpperInvariant(),17,36,14,soft,false,310);
            Txt(row,!s.Available?"Maintenance":existing==null?"+ Add":"Select",333,22,15,!s.Available?muted:gold,true,142,true);
            Hit(network,s.Title,row,(i%2)*488,(i/2)*81,476,70,()=>{
                if(!s.Available)throw new Notice("This server is under maintenance.");
                if(existing!=null){Select(existing);return;}
                var target=new Profile{Id="server-"+s.id,ServerId=s.id,Name=Profile.CleanName(s.Title)};
                p.Add(target);if(!Busy)p.Selected=target.Id;
                p.Save();Navigate("Profiles");
            });i++;
        }
        network.Height=Math.Max(100,(i+1)/2*81);
        if(i==0)Txt(network,"No matching servers",0,26,17,soft,false,972,true);
    }
}
}
