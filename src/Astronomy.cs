// Build-time artwork, derived from an inclined disk with multiple lensed images.
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.IO;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
class Astronomy {
    static double sq(double x){return x*x;}
    static double sat(double x){return x<0?0:x>1?1:x;}
    static double fall(double x){return Math.Exp(-Math.Abs(x));}
    static double gauss(double x){return Math.Exp(-x*x);}
    static double smooth(double x){x=sat(x);return x*x*(3-2*x);}
    static double mix(double a,double b,double t){return a+(b-a)*t;}
    static readonly double[] noise=new double[1024*1024];
    static double N(double u,double v){
        u+=8192;v+=8192;
        int i=(int)u,j=(int)v; double x=smooth(u-i),y=smooth(v-j);
        int a=(i&1023),b=((i+1)&1023),c=(j&1023)*1024,d=((j+1)&1023)*1024;
        return mix(mix(noise[c+a],noise[c+b],x),mix(noise[d+a],noise[d+b],x),y);
    }
    static double gas(double u,double v){
        return N(u,v)*.45+N(u*2.03,v*2.03)*.27+N(u*4.13,v*4.13)*.16+N(u*8.3,v*8.3)*.08+N(u*16.4,v*16.4)*.04;
    }
    static int C(double x){return (int)(255*sat(x)+.49);}
    static int dot(double r,double g,double b){return (C(r)<<16)|(C(g)<<8)|C(b)|unchecked((int)0xff000000);}
    static int pixel(double h,double k){
        double x=(h-.123*k)/1.00754,y=(k+.123*h)/1.00754;
        double r=Math.Sqrt(x*x+y*y), a=Math.Atan2(y,x);
        double R=.021,G=.025,B=.047;
        double dust=gas(x*.79,y*2.9+1.37*gas(x*.82,y*1.53));
        double knots=gas(.56*x+.88*dust,2.28*y+1.71*dust);
        double fog=(.35+1.9*knots*knots)*(.47+gas(x*2,dust*2+y*4))*gauss((y+.24-.38*dust)*.86);
        double cosmic=gauss((x-2.0)*.34)*gauss((y+.84)*1.25)*(.27+.85*dust)+gauss((x+2.92)*.55)*gauss((y-.54)*1.25);
        R+=.035*fog+.033*cosmic;G+=.022*fog+.03*cosmic;B+=.042*fog+.094*cosmic;
        double d=r-1;
        double outer=smooth((d+.036)*42);
        double warp=.016*(gas(3*a+23,10*r)-.51);
        double halo=(.8+.29*x/Math.Max(1,r))*outer;
        double corona=halo*(.13*fall(d*2.6)+.33*fall(11*d)+.32*fall(40*d));
        double beams=gas(a*54+4*d,r*2);
        corona*=.7+.68*beams;
        double dr=d+warp+.045*gas(8*a,d*12)*smooth(d*7);
        double f=gas((dr)*35,2*a+3*d);
        double bands=.62+.44*Math.Cos(122*dr+6*f)+.35*Math.Cos(346*dr+3*gas(dr*70,5*a));
        double ring=3.7*gauss(d*151)+.48*gauss((d-.013)*100)+.6*gauss((d-.041)*130);
        double crown=outer*(.64*fall(6*(dr-.07))*(.16+2*f*f)*(.74+bands*.49)+.14*fall(3*(dr-.07)))*(.91+.28*x);
        // Brightest light comes from the approaching side of the disk.
        double offset=.717/Math.Sqrt(1+.95*x*x);
        double z=(y-offset)/(.128+.0038*sq(x));
        double rad=Math.Sqrt(x*x+z*z);
        double angle=Math.Atan2(z,x);
        double g1=gas(rad*4+16,angle*1.18+rad*.9);
        double u=rad+.24*(g1-.45)+.066*(gas(x*1.6,z*6)-.45);
        double sl=gas(u*24,angle*2.4+u*2.4);
        double w=.43+.75*gas(u*6,angle*1.8+u)+.27*Math.Sin(46*u+3*sl+angle*2)+.185*Math.Sin(98*u+6*sl);
        double near=smooth((z+.15)*4);
        double far=(1-near)*smooth((r-1)*12)*smooth((Math.Abs(x)-.86)*3);
        double front=(near+far*.83)*smooth((rad-.71)*1.35);
        double doppler=Math.Max(.25,1+.66*x/(.7+rad));
        double disc=front*doppler*fall((rad-1.33)*.68)*(w*w*(.26+sl*sl*2.5)+.16);
        disc*=1.06+1.3*gauss((rad-1.72)*3.2);
        disc+=front*.19*fall((rad-2.2)*.75);
        disc*=smooth((6.45-rad)*.47)*(.66+.58*gas(x*1.3,z*2.82));
        double mid=.12*gauss((y-offset)*3)*fall(x*.41)*smooth((r-.73)*3);
        double ribbon=(.36*gauss(y*31)+.14*gauss(y*9)+.18*gauss(y*4))*smooth((Math.Abs(x)-.9)*3)*fall((Math.Abs(x)-1.38)*.55);
        double inner=1-outer;
        R=mix(R,.018+.052*fall(d*10),inner);G=mix(G,.016+.024*fall(d*10),inner);B=mix(B,.031+.016*fall(d*10),inner);
        double strength=corona+crown+ring+disc+mid+ribbon;
        double t=strength;
        R+=1-Math.Exp(-t*1.48);G+=1-Math.Exp(-t*(.49+.27*sat(t*.46)));B+=1-Math.Exp(-t*(.159+.24*sat((t-.62)*.6)));
        double bloom=outer*(.15*gauss(d*1.46)+.052*gauss(y*2)*fall(x*.34));
        R+=bloom;G+=bloom*.36;B+=bloom*.094;
        double fade=smooth((k+2.07)*1.12)*smooth((2.31-k)*1.16);
        double grain=(N(h*259,k*259)-.5)*.016;
        return dot(mix(6/255.0,R+grain,fade),mix(7/255.0,G+grain,fade),mix(13/255.0,B+grain,fade));
    }
    static void Star(int[] buf,int w,int h,double x,double y,double rad,double tint){
        int n=(int)(rad*9.5+2);
        for(int j=Math.Max(0,(int)y-n);j<Math.Min(h,(int)y+n+1);j++)
        for(int i=Math.Max(0,(int)x-n);i<Math.Min(w,(int)x+n+1);i++){
            int at=j*w+i,c=buf[at];double u=(i-x)/rad,v=(j-y)/rad;
            double lum=gauss(Math.Sqrt(u*u+v*v))*1.18+fall(.53*Math.Sqrt(u*u+v*v))*.29;
            if(rad>1.7)lum+=.3*gauss(u*.24)*gauss(v*3)+.22*gauss(v*.26)*gauss(u*3);
            buf[at]=dot(((c>>16)&255)/255.0+lum*(1-.46*tint),((c>>8)&255)/255.0+lum*.86,(c&255)/255.0+lum*(.63+.55*tint));
        }
    }
    public static void Main(){
        var rng=new Random(885701);
        for(int i=0;i<noise.Length;i++)noise[i]=rng.NextDouble();
        int W=2240,H=952;
        var p=new int[W*H];
        Parallel.For(0,H,j=>{for(int i=0;i<W;i++)p[j*W+i]=pixel((i-1120)/218.0,(j-450)/218.0);});
        for(int z=0;z<3450;z++){
            double x=rng.NextDouble()*W,y=rng.NextDouble()*H;
            if(sq(x-1120)+sq(y-450)<sq(222)||y<49||y>H-64)continue;
            double power=Math.Pow(rng.NextDouble(),8);
            Star(p,W,H,x,y,(.23+.96*power+(z<39?1.6:0))*smooth((H-57-y)/100)*smooth((y-32)/83),rng.NextDouble());
        }
        using(var img=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
            var b=img.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(p,0,b.Scan0,p.Length);img.UnlockBits(b);img.Save("horizon.png");

        }
    }
}
