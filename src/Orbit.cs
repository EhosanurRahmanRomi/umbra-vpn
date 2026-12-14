using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
namespace Umbra {
internal sealed class Orbit:FrameworkElement {
    static BitmapSource sky;
    static readonly double[] seed=new double[1800];
    static readonly Brush[] amber=new Brush[100],ice=new Brush[100];
    static readonly Pen[] hot=new Pen[100],trails=new Pen[100];
    static readonly SolidColorBrush shade=new SolidColorBrush(Color.FromArgb(167,6,7,13));
    static readonly double[] speeds=new double[159];
    static readonly Brush cloud=new RadialGradientBrush(Color.FromArgb(82,255,178,102),Color.FromArgb(0,234,99,54));
    static Orbit(){
        var rng=new Random(39291);for(int i=0;i<seed.Length;i++)seed[i]=rng.NextDouble();
        for(int i=0;i<speeds.Length;i++)speeds[i]=.63/Math.Pow(1.03+3.78*seed[i+215],1.5);
        shade.Freeze();
        using(var f=Assets.Open("horizon.png")){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=f;b.EndInit();b.Freeze();sky=b;}
        for(int i=0;i<100;i++){
            amber[i]=new SolidColorBrush(Color.FromArgb((byte)(i*2.52),255,216,154));amber[i].Freeze();
            ice[i]=new SolidColorBrush(Color.FromArgb((byte)(i*2.52),192,213,255));ice[i].Freeze();
            hot[i]=new Pen(amber[i],.92);hot[i].Freeze();
            trails[i]=new Pen(ice[i],.85);trails[i].Freeze();
        }cloud.Freeze();
    }
    public double Time;
    public bool Subdued;
    public Orbit(){ClipToBounds=true;IsHitTestVisible=false;}
    static Point P(double x,double y){return new Point(560+108.19*(x+.123*y),225+108.19*(y-.123*x));}
    protected override void OnRender(DrawingContext g){
        double t=Time;
        g.DrawImage(sky,new Rect(0,0,1120,476));
        for(int i=0;i<175;i++){
            double a=seed[i]*6.283+t*(seed[200+i]-.55)*.014;
            double r=119+seed[400+i]*475;
            var pt=new Point(560+Math.Cos(a)*r,225+Math.Sin(a)*r*.98);
            if(pt.Y<36 || pt.Y>423 || Math.Abs(pt.Y-225)<6)continue;
            double lum=.5+.5*Math.Sin(6.28*seed[610+i]+t*(.6+seed[i]*1.92));
            double radius=.28+.96*seed[815+i]*lum;
            g.DrawEllipse(ice[(int)(lum*91)],null,pt,radius,radius);
            if(lum>.7 && i%5==0)g.DrawEllipse(cloud,null,pt,4*radius,4*radius);
        }
        // Inclined circular orbits. Hide the far side behind the central shadow.
        for(int i=0;i<159;i++){
            double r=1.03+3.78*seed[i+215];
            double a=seed[i+680]*6.283+t*speeds[i];
            double light=(.53+.47*Math.Cos(2.5*a+i*1.57))*Math.Min(1,(5-r)*.58);
            Point prev=new Point();
            int last=0;
            for(int j=0;j<=7;j++){
                double phi=a-.014*j;
                double x=r*Math.Cos(phi),z=r*Math.Sin(phi);
                double y=.717/Math.Sqrt(1+.95*x*x)+(.128+.0038*x*x)*z;
                if((z<0 && Math.Abs(x)<1.04) || y*y+x*x<.737){last=0;continue;}
                var pt=P(x,y);
                if(j==0){g.DrawEllipse(cloud,null,pt,6+7*light,1+2*light);g.DrawEllipse(amber[(int)(73*light)],null,pt,1.1,.6);}
                if(last!=0)g.DrawLine(hot[(int)((8-j)*7*light)],prev,pt);
                prev=pt;last=1;
            }
        }
        for(int n=0;n<12;n++){
            double a=seed[1060+n]*6.28+t*(.22+.28*seed[1090+n]);
            double r=1.012+seed[1161+n]*.119;
            for(int j=1;j<22;j++){
                double h=a-j*.021;
                g.DrawLine(hot[44-j*2],P(Math.Cos(h)*r,Math.Sin(h)*r),P(Math.Cos(h+.021)*r,Math.Sin(h+.021)*r));
            }
        }
        double phase=(t+3.1)%13;
        if(phase<1.6){
            double x=1020-phase*250,y=56+phase*90;
            for(int i=0;i<30;i++)g.DrawLine(trails[(int)((89-3*i)*Math.Sin(phase*Math.PI/1.6))],new Point(x+3*i,y-i*1.08),new Point(x+3*(i+1),y-(i+1)*1.08));
        }
        if(Subdued)g.DrawRectangle(shade,null,new Rect(0,0,1120,476));
    }
}
}
