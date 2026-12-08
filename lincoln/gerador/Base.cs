using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Cardapio2 {

public class Mat { public string Name; public double R=1,G=1,B=1,A=1,Rough=0.5,Metal=0; public int CT=-1, NT=-1; public double NS=1; public bool Blend, Double; }
public class Part { public List<float> P=new List<float>(), N=new List<float>(), T=new List<float>(); public List<int> I=new List<int>(); }

public class Xf {
  public double sx=1,sy=1,sz=1,rx,ry,rz,tx,ty,tz;
  public Xf S(double a,double b,double c){ sx=a;sy=b;sz=c; return this; }
  public Xf R(double a,double b,double c){ rx=a;ry=b;rz=c; return this; }
  public Xf T(double a,double b,double c){ tx=a;ty=b;tz=c; return this; }
  public double[] Ap(double x,double y,double z){
    x*=sx; y*=sy; z*=sz;
    double c=Math.Cos(rz), s=Math.Sin(rz); double x1=x*c-y*s, y1=x*s+y*c; x=x1; y=y1;
    c=Math.Cos(rx); s=Math.Sin(rx); double y2=y*c-z*s, z2=y*s+z*c; y=y2; z=z2;
    c=Math.Cos(ry); s=Math.Sin(ry); double x3=x*c+z*s, z3=-x*s+z*c; x=x3; z=z3;
    return new[]{x+tx,y+ty,z+tz};
  }
}

public static class Nz {
  static double Hash(int x,int y,int s){ unchecked { uint h=(uint)(x*73856093) ^ (uint)(y*19349663) ^ (uint)(s*83492791); h^=h>>13; h*=0x5bd1e995; h^=h>>15; h*=0x27d4eb2d; h^=h>>16; return (h&0xFFFFFF)/16777216.0; } }
  static double Sm(double t){ return t*t*(3-2*t); }
  public static double V(double x,double y,int px,int py,int s){
    int x0=(int)Math.Floor(x), y0=(int)Math.Floor(y); double fx=x-x0, fy=y-y0; int x1=x0+1, y1=y0+1;
    x0=((x0%px)+px)%px; x1=((x1%px)+px)%px; y0=((y0%py)+py)%py; y1=((y1%py)+py)%py;
    double a=Hash(x0,y0,s), b=Hash(x1,y0,s), c=Hash(x0,y1,s), d=Hash(x1,y1,s); double u=Sm(fx), v=Sm(fy);
    return a+(b-a)*u+(c-a)*v+(a-b-c+d)*u*v;
  }
  public static double Fbm(double u,double v,int f,int oct,int s){ double sum=0,amp=0.5,tot=0; for(int i=0;i<oct;i++){ sum+=amp*V(u*f,v*f,f,f,s+i*17); tot+=amp; amp*=0.5; f*=2; } return sum/tot; }
  public static double Ss(double a,double b,double x){ double t=Math.Max(0,Math.Min(1,(x-a)/(b-a))); return t*t*(3-2*t); }
  public static double[] Mix(double[] a,double[] b,double t){ t=Math.Max(0,Math.Min(1,t)); return new[]{a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t}; }
  public static double[] C(double r,double g,double b){ return new[]{r,g,b}; }
  public static double Cell(double u,double v,int f,int s){ double x=u*f,y=v*f; int xi=(int)Math.Floor(x), yi=(int)Math.Floor(y); double best=9;
    for(int dy=-1;dy<=1;dy++) for(int dx=-1;dx<=1;dx++){ int cx=xi+dx, cy=yi+dy; int wx=((cx%f)+f)%f, wy=((cy%f)+f)%f; double px=cx+Hash(wx,wy,s), py=cy+Hash(wx,wy,s+1); double d=(px-x)*(px-x)+(py-y)*(py-y); if(d<best)best=d; }
    return Math.Sqrt(best); }
}

public class Scene {
  public List<byte[]> Imgs=new List<byte[]>();
  public List<Mat> Mats=new List<Mat>();
  public Dictionary<Mat,Part> Parts=new Dictionary<Mat,Part>();
  public Random Rng;
  public Scene(int seed){ Rng=new Random(seed); }
  public double Rnd(double a,double b){ return a+Rng.NextDouble()*(b-a); }

  public Mat M(string name,double r,double g,double b,double rough,double metal){ var m=new Mat{Name=name,R=r,G=g,B=b,Rough=rough,Metal=metal}; Mats.Add(m); Parts[m]=new Part(); return m; }
  public Mat M(string name,double r,double g,double b,double rough,double metal,int[] tex,double ns){ var m=M(name,r,g,b,rough,metal); if(tex!=null){ m.CT=tex[0]; m.NT=tex[1]; } m.NS=ns; return m; }

  static byte B(double v){ return (byte)Math.Max(0,Math.Min(255,Math.Round(v*255))); }
  static byte[] Enc(int size,byte[] bgr,long q){
    using(var bmp=new Bitmap(size,size,PixelFormat.Format24bppRgb)){
      var bd=bmp.LockBits(new Rectangle(0,0,size,size),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);
      for(int y=0;y<size;y++) Marshal.Copy(bgr,y*size*3,bd.Scan0+y*bd.Stride,size*3);
      bmp.UnlockBits(bd);
      var enc=ImageCodecInfo.GetImageEncoders().First(e=>e.MimeType=="image/jpeg");
      var ps=new EncoderParameters(1); ps.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,q);
      using(var ms=new MemoryStream()){ bmp.Save(ms,enc,ps); return ms.ToArray(); }
    }
  }
  public int[] Tex(int size,Func<double,double,double[]> f,double k){
    var bgr=new byte[size*size*3]; var hh=new double[size*size];
    for(int y=0;y<size;y++) for(int x=0;x<size;x++){
      double u=(x+0.5)/size, v=(y+0.5)/size; var c=f(u,v); int o=(y*size+x)*3;
      bgr[o]=B(c[2]); bgr[o+1]=B(c[1]); bgr[o+2]=B(c[0]); hh[y*size+x]=c.Length>3?c[3]:0;
    }
    int ci=Imgs.Count; Imgs.Add(Enc(size,bgr,86)); int ni=-1;
    if(k>0){
      var nb=new byte[size*size*3];
      for(int y=0;y<size;y++) for(int x=0;x<size;x++){
        double dx=hh[y*size+(x+1)%size]-hh[y*size+(x-1+size)%size];
        double dy=hh[((y+1)%size)*size+x]-hh[((y-1+size)%size)*size+x];
        double nx=-dx*k, ny=dy*k; double l=Math.Sqrt(nx*nx+ny*ny+1); int o=(y*size+x)*3;
        nb[o]=B((1/l)*0.5+0.5); nb[o+1]=B((ny/l)*0.5+0.5); nb[o+2]=B((nx/l)*0.5+0.5);
      }
      ni=Imgs.Count; Imgs.Add(Enc(size,nb,90));
    }
    return new[]{ci,ni};
  }

  public void AddShape(Mat m,List<double[]> P,List<double[]> UV,List<int> I,bool weld){
    int n=P.Count; var nr=new double[n*3];
    for(int t=0;t<I.Count;t+=3){
      var a=P[I[t]]; var b=P[I[t+1]]; var c=P[I[t+2]];
      double ux=b[0]-a[0],uy=b[1]-a[1],uz=b[2]-a[2],vx=c[0]-a[0],vy=c[1]-a[1],vz=c[2]-a[2];
      double nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
      foreach(int q in new[]{I[t],I[t+1],I[t+2]}){ nr[q*3]+=nx; nr[q*3+1]+=ny; nr[q*3+2]+=nz; }
    }
    if(weld){
      var groups=new Dictionary<Tuple<long,long,long>,List<int>>();
      for(int i=0;i<n;i++){ var key=Tuple.Create((long)Math.Round(P[i][0]*2e5),(long)Math.Round(P[i][1]*2e5),(long)Math.Round(P[i][2]*2e5)); List<int> g; if(!groups.TryGetValue(key,out g)){ g=new List<int>(); groups[key]=g; } g.Add(i); }
      foreach(var g in groups.Values){ if(g.Count<2) continue; double sx=0,sy=0,sz=0; foreach(int i in g){ sx+=nr[i*3]; sy+=nr[i*3+1]; sz+=nr[i*3+2]; } foreach(int i in g){ nr[i*3]=sx; nr[i*3+1]=sy; nr[i*3+2]=sz; } }
    }
    var part=Parts[m]; int baseIdx=part.P.Count/3;
    for(int i=0;i<n;i++){
      double l=Math.Sqrt(nr[i*3]*nr[i*3]+nr[i*3+1]*nr[i*3+1]+nr[i*3+2]*nr[i*3+2]);
      double nx=0,ny=1,nz=0; if(l>1e-15){ nx=nr[i*3]/l; ny=nr[i*3+1]/l; nz=nr[i*3+2]/l; }
      part.P.Add((float)P[i][0]); part.P.Add((float)P[i][1]); part.P.Add((float)P[i][2]);
      part.N.Add((float)nx); part.N.Add((float)ny); part.N.Add((float)nz);
      part.T.Add((float)UV[i][0]); part.T.Add((float)UV[i][1]);
    }
    foreach(int ix in I) part.I.Add(baseIdx+ix);
  }

  // Torno: perfil (r,y) do centro inferior para fora, subindo, até o centro superior.
  // uvMode 0 = cilíndrico (uvA = repetições em volta, uvB = metros por repetição vertical); 1 = planar local (uvA = tamanho em metros).
  public void Lathe(Mat m,double[] pr,double[] py,int segs,Xf xf,int uvMode,double uvA,double uvB,
      Func<double,double,double> rMul=null,Func<double,double,double,double> yOff=null,
      double th0=0,double thLen=2*Math.PI,Mat cap=null,double capUv=0.1,bool loop=false){
    if(xf==null) xf=new Xf();
    int n=pr.Length, cols=segs+1;
    var P=new List<double[]>(); var UV=new List<double[]>(); var I=new List<int>();
    var L=new double[n,cols,3];
    var arc=new double[n]; for(int i=1;i<n;i++){ arc[i]=arc[i-1]+Math.Sqrt((pr[i]-pr[i-1])*(pr[i]-pr[i-1])+(py[i]-py[i-1])*(py[i]-py[i-1])); }
    for(int i=0;i<n;i++) for(int j=0;j<cols;j++){
      double th=th0+thLen*j/segs;
      double r=pr[i]*(rMul==null?1:rMul(th,pr[i]));
      double y=py[i]+(yOff==null?0:yOff(pr[i],th,py[i]));
      double x=r*Math.Cos(th), z=r*Math.Sin(th);
      L[i,j,0]=x; L[i,j,1]=y; L[i,j,2]=z;
      P.Add(xf.Ap(x,y,z));
      if(uvMode==0) UV.Add(new[]{(th-th0)/(2*Math.PI)*uvA, arc[i]/uvB});
      else UV.Add(new[]{x*xf.sx/uvA+0.5, z*xf.sz/uvA+0.5});
    }
    int rows=loop?n:n-1;
    for(int i=0;i<rows;i++) for(int j=0;j<segs;j++){
      int i1=(i+1)%n; int a=i*cols+j, b=i1*cols+j, c=i*cols+j+1, d=i1*cols+j+1;
      I.Add(a); I.Add(b); I.Add(c); I.Add(c); I.Add(b); I.Add(d);
    }
    AddShape(m,P,UV,I,true);
    if(cap!=null && thLen<2*Math.PI-1e-6){
      for(int e=0;e<2;e++){
        int j=e==0?0:segs; double th=th0+thLen*j/segs;
        double ex=e==0?Math.Sin(th):-Math.Sin(th), ez=e==0?-Math.Cos(th):Math.Cos(th);
        var poly=new List<double[]>(); double cxs=0,cys=0,czs=0;
        for(int i=0;i<n;i++){ poly.Add(new[]{L[i,j,0],L[i,j,1],L[i,j,2]}); cxs+=L[i,j,0]; cys+=L[i,j,1]; czs+=L[i,j,2]; }
        var cen=new[]{cxs/n,cys/n,czs/n};
        double nx=0,ny=0,nz=0; for(int i=0;i<n;i++){ var p=poly[i]; var q=poly[(i+1)%n]; nx+=(p[1]-q[1])*(p[2]+q[2]); ny+=(p[2]-q[2])*(p[0]+q[0]); nz+=(p[0]-q[0])*(p[1]+q[1]); }
        bool flip=(nx*ex+nz*ez)<0;
        var CP=new List<double[]>(); var CU=new List<double[]>(); var CI=new List<int>();
        Func<double[],double[]> cuv=(p)=>new[]{Math.Sqrt(p[0]*p[0]+p[2]*p[2])/capUv, p[1]/capUv};
        CP.Add(xf.Ap(cen[0],cen[1],cen[2])); CU.Add(cuv(cen));
        foreach(var p in poly){ CP.Add(xf.Ap(p[0],p[1],p[2])); CU.Add(cuv(p)); }
        for(int i=0;i<n;i++){ int a=1+i, b=1+(i+1)%n; if(flip){ CI.Add(0); CI.Add(b); CI.Add(a); } else { CI.Add(0); CI.Add(a); CI.Add(b); } }
        AddShape(cap,CP,CU,CI,false);
      }
    }
  }

  public void Ellipsoid(Mat m,double cx,double cy,double cz,double rx,double ry,double rz,double ax,double ay,double az,int segs,int uvMode,double uvA,Func<double,double,double> rMul=null,double uvB=0.02){
    int rings=Math.Max(6,segs/2); var pr=new double[rings+1]; var py=new double[rings+1];
    for(int k=0;k<=rings;k++){ double ph=-Math.PI/2+Math.PI*k/rings; pr[k]=Math.Cos(ph); py[k]=Math.Sin(ph); }
    pr[0]=0; pr[rings]=0;
    Lathe(m,pr,py,segs,new Xf().S(rx,ry,rz).R(ax,ay,az).T(cx,cy,cz),uvMode,uvA,uvB,rMul);
  }

  public void Torus(Mat m,double R,double a,Xf xf){
    int k=18; var pr=new double[k]; var py=new double[k];
    for(int i=0;i<k;i++){ double ph=-Math.PI/2+2*Math.PI*i/k; pr[i]=R+a*Math.Cos(ph); py[i]=a*Math.Sin(ph); }
    Lathe(m,pr,py,48,xf,0,4,0.02,null,null,0,2*Math.PI,null,0.1,true);
  }

  public void Box(Mat m,double w,double h,double d,Xf xf,double uvSize,Mat xm=null){
    double[] hs={w/2,h/2,d/2};
    int[][] faces={ new[]{0,1,2,1}, new[]{0,2,1,-1}, new[]{1,2,0,1}, new[]{1,0,2,-1}, new[]{2,0,1,1}, new[]{2,1,0,-1} };
    foreach(var f in faces){
      var P=new List<double[]>(); var UV=new List<double[]>(); var I=new List<int>();
      int na=f[0], ua=f[1], va=f[2]; int sgn=f[3];
      double[][] cs={ new double[]{-1,-1}, new double[]{1,-1}, new double[]{1,1}, new double[]{-1,1} };
      int b0=0;
      foreach(var c in cs){
        var p=new double[3]; p[na]=sgn*hs[na]; p[ua]=c[0]*hs[ua]; p[va]=c[1]*hs[va];
        P.Add(xf.Ap(p[0],p[1],p[2]));
        if(uvSize>0) UV.Add(new[]{c[0]*hs[ua]/uvSize+0.5, c[1]*hs[va]/uvSize+0.5}); else UV.Add(new[]{(c[0]+1)/2,(c[1]+1)/2});
      }
      I.Add(b0); I.Add(b0+1); I.Add(b0+2); I.Add(b0); I.Add(b0+2); I.Add(b0+3);
      AddShape((xm!=null && na==0)?xm:m,P,UV,I,false);
    }
  }

  public void Tube(Mat m,List<double[]> path,Func<double,double> rad,int sides,double uRep,double vSize,bool caps){
    int n=path.Count; var T=new double[n][]; var N=new double[n][];
    for(int i=0;i<n;i++){ var a=path[Math.Max(0,i-1)]; var b=path[Math.Min(n-1,i+1)]; T[i]=Norm(new[]{b[0]-a[0],b[1]-a[1],b[2]-a[2]}); }
    var up=Math.Abs(T[0][1])<0.9?new double[]{0,1,0}:new double[]{1,0,0};
    N[0]=Norm(Cross(Cross(T[0],up),T[0]));
    for(int i=1;i<n;i++){ var p=N[i-1]; double dd=p[0]*T[i][0]+p[1]*T[i][1]+p[2]*T[i][2]; N[i]=Norm(new[]{p[0]-dd*T[i][0],p[1]-dd*T[i][1],p[2]-dd*T[i][2]}); }
    var P=new List<double[]>(); var UV=new List<double[]>(); var I=new List<int>();
    double len=0; int cols=sides+1;
    for(int i=0;i<n;i++){
      if(i>0){ var a=path[i-1]; var b=path[i]; len+=Math.Sqrt((b[0]-a[0])*(b[0]-a[0])+(b[1]-a[1])*(b[1]-a[1])+(b[2]-a[2])*(b[2]-a[2])); }
      var Bv=Cross(N[i],T[i]); double r=rad((double)i/(n-1));
      for(int j=0;j<cols;j++){ double ph=2*Math.PI*j/sides+Math.PI/4; double c=Math.Cos(ph), s=Math.Sin(ph);
        P.Add(new[]{path[i][0]+r*(N[i][0]*c+Bv[0]*s), path[i][1]+r*(N[i][1]*c+Bv[1]*s), path[i][2]+r*(N[i][2]*c+Bv[2]*s)});
        UV.Add(new[]{(double)j/sides*uRep, len/vSize}); }
    }
    for(int i=0;i<n-1;i++) for(int j=0;j<sides;j++){ int a=i*cols+j,b=(i+1)*cols+j,c=i*cols+j+1,d=(i+1)*cols+j+1; I.Add(a);I.Add(b);I.Add(c);I.Add(c);I.Add(b);I.Add(d); }
    AddShape(m,P,UV,I,true);
    if(caps){
      for(int e=0;e<2;e++){
        int i=e==0?0:n-1; var CP=new List<double[]>(); var CU=new List<double[]>(); var CI=new List<int>();
        CP.Add(path[i]); CU.Add(new[]{0.5,0.5});
        for(int j=0;j<sides;j++){ CP.Add(P[i*cols+j]); CU.Add(new[]{0.5+0.5*Math.Cos(2*Math.PI*j/sides),0.5+0.5*Math.Sin(2*Math.PI*j/sides)}); }
        for(int j=0;j<sides;j++){ int a=1+j,b=1+(j+1)%sides; if(e==1){ CI.Add(0);CI.Add(a);CI.Add(b);} else { CI.Add(0);CI.Add(b);CI.Add(a);} }
        // checar orientação
        var p0=CP[0]; var p1=CP[CI[1]]; var p2=CP[CI[2]];
        var nn=Cross(new[]{p1[0]-p0[0],p1[1]-p0[1],p1[2]-p0[2]},new[]{p2[0]-p0[0],p2[1]-p0[1],p2[2]-p0[2]});
        double sg=e==0?-1:1; if((nn[0]*T[i][0]+nn[1]*T[i][1]+nn[2]*T[i][2])*sg<0){ for(int t=0;t<CI.Count;t+=3){ int tmp=CI[t+1]; CI[t+1]=CI[t+2]; CI[t+2]=tmp; } }
        AddShape(m,CP,CU,CI,false);
      }
    }
  }
  // Pincelada: meia-elipse arrastada sobre um caminho horizontal (purês, cremes, molhos)
  public void Smear(Mat m,List<double[]> path,Func<double,double> wid,Func<double,double> hei,int sides,double uvSize){
    int n=path.Count, cols=sides+1; var P=new List<double[]>(); var UV=new List<double[]>(); var I=new List<int>();
    for(int i=0;i<n;i++){
      var a=path[Math.Max(0,i-1)]; var b=path[Math.Min(n-1,i+1)]; double tx=b[0]-a[0], tz=b[2]-a[2]; double l=Math.Sqrt(tx*tx+tz*tz); tx/=l; tz/=l;
      double bx=-tz, bz=tx; double t=(double)i/(n-1); double w=wid(t), h=hei(t);
      for(int j=0;j<cols;j++){ double ph=Math.PI*j/sides; double cc=Math.Cos(ph), ss=Math.Sin(ph); var p=new[]{path[i][0]+bx*w*cc,path[i][1]+h*ss,path[i][2]+bz*w*cc}; P.Add(p); UV.Add(new[]{p[0]/uvSize+0.5,p[2]/uvSize+0.5}); }
    }
    for(int i=0;i<n-1;i++) for(int j=0;j<sides;j++){ int a=i*cols+j,b=(i+1)*cols+j,c=i*cols+j+1,d=(i+1)*cols+j+1; I.Add(a);I.Add(b);I.Add(c);I.Add(c);I.Add(b);I.Add(d); }
    int mi=(n/2)*cols+sides/2; var A0=P[mi]; var B0=P[mi+cols]; var C0=P[mi+1];
    double ny=(B0[2]-A0[2])*(C0[0]-A0[0])-(B0[0]-A0[0])*(C0[2]-A0[2]);
    if(ny<0) for(int t=0;t<I.Count;t+=3){ int tmp=I[t+1]; I[t+1]=I[t+2]; I[t+2]=tmp; }
    AddShape(m,P,UV,I,true);
  }
  static double[] Cross(double[] a,double[] b){ return new[]{a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]}; }
  static double[] Norm(double[] a){ double l=Math.Sqrt(a[0]*a[0]+a[1]*a[1]+a[2]*a[2]); if(l<1e-15) return new double[]{0,1,0}; return new[]{a[0]/l,a[1]/l,a[2]/l}; }

  static string F(double v){ return v.ToString("0.######",CultureInfo.InvariantCulture); }
  static double Lin(double c){ return Math.Pow(c,2.2); }

  public string Write(string path,string name){
    var bin=new MemoryStream(); var bw=new BinaryWriter(bin);
    var views=new List<string>(); var accs=new List<string>(); var prims=new List<string>(); var mats=new List<string>(); var imgs=new List<string>(); var texs=new List<string>();
    double[] gmin={1e9,1e9,1e9}, gmax={-1e9,-1e9,-1e9};
    Action pad=()=>{ while(bin.Position%4!=0) bw.Write((byte)0); };
    for(int i=0;i<Imgs.Count;i++){ pad(); long off=bin.Position; bw.Write(Imgs[i]); views.Add("{\"buffer\":0,\"byteOffset\":"+off+",\"byteLength\":"+Imgs[i].Length+"}"); imgs.Add("{\"bufferView\":"+(views.Count-1)+",\"mimeType\":\"image/jpeg\"}"); texs.Add("{\"sampler\":0,\"source\":"+i+"}"); }
    int mi=0; int tris=0;
    foreach(var m in Mats){
      var p=Parts[m];
      var sb=new StringBuilder();
      sb.Append("{\"name\":\""+m.Name+"\",\"pbrMetallicRoughness\":{\"baseColorFactor\":["+F(Lin(m.R))+","+F(Lin(m.G))+","+F(Lin(m.B))+","+F(m.A)+"],\"metallicFactor\":"+F(m.Metal)+",\"roughnessFactor\":"+F(m.Rough));
      if(m.CT>=0) sb.Append(",\"baseColorTexture\":{\"index\":"+m.CT+"}");
      sb.Append("}");
      if(m.NT>=0) sb.Append(",\"normalTexture\":{\"index\":"+m.NT+",\"scale\":"+F(m.NS)+"}");
      if(m.Blend) sb.Append(",\"alphaMode\":\"BLEND\"");
      if(m.Double) sb.Append(",\"doubleSided\":true");
      sb.Append("}"); mats.Add(sb.ToString());
      if(p.I.Count==0){ mi++; continue; }
      tris+=p.I.Count/3;
      double[] mn={1e9,1e9,1e9}, mx={-1e9,-1e9,-1e9};
      for(int i=0;i<p.P.Count;i++){ int k=i%3; mn[k]=Math.Min(mn[k],p.P[i]); mx[k]=Math.Max(mx[k],p.P[i]); }
      for(int k=0;k<3;k++){ gmin[k]=Math.Min(gmin[k],mn[k]); gmax[k]=Math.Max(gmax[k],mx[k]); }
      int vc=p.P.Count/3;
      pad(); long o1=bin.Position; foreach(var f in p.P) bw.Write(f);
      views.Add("{\"buffer\":0,\"byteOffset\":"+o1+",\"byteLength\":"+(p.P.Count*4)+",\"target\":34962}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5126,\"count\":"+vc+",\"type\":\"VEC3\",\"min\":["+F(mn[0])+","+F(mn[1])+","+F(mn[2])+"],\"max\":["+F(mx[0])+","+F(mx[1])+","+F(mx[2])+"]}");
      int pa=accs.Count-1;
      long o2=bin.Position; foreach(var f in p.N) bw.Write(f);
      views.Add("{\"buffer\":0,\"byteOffset\":"+o2+",\"byteLength\":"+(p.N.Count*4)+",\"target\":34962}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5126,\"count\":"+vc+",\"type\":\"VEC3\"}");
      int na=accs.Count-1;
      long o3=bin.Position; foreach(var f in p.T) bw.Write(f);
      views.Add("{\"buffer\":0,\"byteOffset\":"+o3+",\"byteLength\":"+(p.T.Count*4)+",\"target\":34962}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5126,\"count\":"+vc+",\"type\":\"VEC2\"}");
      int ta=accs.Count-1;
      long o4=bin.Position; foreach(var ix in p.I) bw.Write((uint)ix);
      views.Add("{\"buffer\":0,\"byteOffset\":"+o4+",\"byteLength\":"+(p.I.Count*4)+",\"target\":34963}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5125,\"count\":"+p.I.Count+",\"type\":\"SCALAR\"}");
      int ia=accs.Count-1;
      prims.Add("{\"attributes\":{\"POSITION\":"+pa+",\"NORMAL\":"+na+",\"TEXCOORD_0\":"+ta+"},\"indices\":"+ia+",\"material\":"+mi+"}");
      mi++;
    }
    pad(); bw.Flush(); byte[] binBytes=bin.ToArray();
    string json="{\"asset\":{\"version\":\"2.0\",\"generator\":\"cardapio-ar-v2\"},\"scene\":0,\"scenes\":[{\"nodes\":[0]}],\"nodes\":[{\"name\":\""+name+"\",\"mesh\":0}],\"meshes\":[{\"name\":\""+name+"\",\"primitives\":["+string.Join(",",prims)+"]}],\"materials\":["+string.Join(",",mats)+"],"
      +(imgs.Count>0?"\"images\":["+string.Join(",",imgs)+"],\"textures\":["+string.Join(",",texs)+"],\"samplers\":[{\"magFilter\":9729,\"minFilter\":9987,\"wrapS\":10497,\"wrapT\":10497}],":"")
      +"\"accessors\":["+string.Join(",",accs)+"],\"bufferViews\":["+string.Join(",",views)+"],\"buffers\":[{\"byteLength\":"+binBytes.Length+"}]}";
    byte[] jb=Encoding.UTF8.GetBytes(json); int jpad=(4-jb.Length%4)%4;
    using(var fs=new FileStream(path,FileMode.Create)) using(var w=new BinaryWriter(fs)){
      int total=12+8+jb.Length+jpad+8+binBytes.Length;
      w.Write(0x46546C67); w.Write(2); w.Write(total);
      w.Write(jb.Length+jpad); w.Write(0x4E4F534A); w.Write(jb); for(int i=0;i<jpad;i++) w.Write((byte)0x20);
      w.Write(binBytes.Length); w.Write(0x004E4942); w.Write(binBytes);
    }
    return name+": "+F((gmax[0]-gmin[0])*100)+" x "+F((gmax[2]-gmin[2])*100)+" cm, altura "+F((gmax[1]-gmin[1])*100)+" cm, "+tris+" triangulos, "+Imgs.Count+" texturas, min "+F(gmin[0])+","+F(gmin[1])+","+F(gmin[2])+" max "+F(gmax[0])+","+F(gmax[1])+","+F(gmax[2]);
  }
}

public static class Pratos {
  static double[] A(params double[] a){ return a; }
  public static void Ramekin(Scene s,Mat m,double x,double y,double z,double r,double h){
    s.Lathe(m,A(0,r*0.85,r*0.9,r,r*1.04,r*1.04,r*0.97,r*0.92,0),A(0,0,0.001,h*0.15,h*0.95,h,h,h*0.2,h*0.2),72,new Xf().T(x,y,z),0,1,0.05);
  }
}
}
