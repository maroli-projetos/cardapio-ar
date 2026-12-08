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
  const double PI=Math.PI;
  static double[] A(params double[] a){ return a; }
  static double Cl(double x){ return Math.Max(0,Math.Min(1,x)); }
  static double Fr(double x){ return x-Math.Floor(x); }
  static double[] C4(double[] c,double h){ return new[]{c[0],c[1],c[2],h}; }
  static List<double[]> Path(params double[] a){ var l=new List<double[]>(); for(int i=0;i<a.Length;i+=3) l.Add(new[]{a[i],a[i+1],a[i+2]}); return l; }
  static List<double[]> Line(double[] a,double[] b,int n){ var l=new List<double[]>(); for(int i=0;i<n;i++){ double t=(double)i/(n-1); l.Add(new[]{a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t}); } return l; }
  static Func<double,double,double> Wob(Scene s,double amt){ double p1=s.Rnd(0,6),p2=s.Rnd(0,6),p3=s.Rnd(0,6); return (th,r)=>1+amt*(Math.Sin(3*th+p1)*0.5+Math.Sin(5*th+p2)*0.3+Math.Sin(11*th+p3)*0.2); }
  static double[] Hemi(int k,double R,bool lower){ var a=new double[k+1]; return a; }

  // ---------- texturas compartilhadas ----------
  static int[] WoodTex(Scene s,double tone){ return s.Tex(512,(u,v)=>{
    double g=v*20+Nz.Fbm(u,v,3,4,1)*5; double ring=Math.Pow(0.5+0.5*Math.Sin(g*2*PI),3);
    double grain=Nz.V(u*4,v*160,4,160,5); double fine=Nz.Fbm(u,v,32,3,3);
    double t=Cl(0.45*ring+0.4*grain+0.15*fine);
    var c=Nz.Mix(Nz.C(0.78*tone,0.57*tone,0.37*tone),Nz.C(0.47*tone,0.29*tone,0.16*tone),t);
    return C4(c,0.5*ring+0.5*grain); },2.5); }
  static int[] LeafTex(Scene s){ return s.Tex(256,(u,v)=>{
    double x=(u-0.5)*2, y=(v-0.5)*4, ay=Math.Abs(y);
    double g=0.8+0.12*Nz.Fbm(u,v,8,3,201)-0.15*Cl(ay-0.55); double h=0.2;
    if(ay<0.035){ g=1.0; h=0.9; } else { double sv=Fr(x*3.5+ay*2.2); if(sv<0.06 && ay<0.92){ g=Math.Min(1,g+0.1); h=0.6; } }
    return new[]{g,g,g,h}; },3); }
  static int[] TomatoTex(Scene s){ return s.Tex(512,(u,v)=>{
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.92; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,8,3,301);
    double[] c; double h=0.5;
    if(d>0.97){ c=Nz.C(0.62,0.06,0.04); h=0.6; }
    else if(d>0.8){ c=Nz.Mix(Nz.C(0.92,0.22,0.12),Nz.C(0.8,0.13,0.07),n); h=0.55; }
    else if(d<0.2){ c=Nz.Mix(Nz.C(0.95,0.48,0.34),Nz.C(0.88,0.3,0.2),n); h=0.5; }
    else { double sp=Math.Abs(Fr(ang*4/(2*PI)+0.125)-0.5)*2;
      if(sp>0.82){ c=Nz.C(0.9,0.2,0.11); h=0.55; }
      else { c=Nz.Mix(Nz.C(0.98,0.55,0.25),Nz.C(0.93,0.36,0.16),n); h=0.4; if(Nz.Cell(u,v,36,302)<0.2 && d>0.33 && d<0.72){ c=Nz.C(0.97,0.88,0.56); h=0.6; } } }
    return C4(c,h); },2); }
  static int[] LimeTex(Scene s){ return s.Tex(512,(u,v)=>{
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.96; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,30,2,71);
    double[] c; double h=0.4;
    if(d>0.95){ c=Nz.C(0.2,0.45,0.1); h=0.6; }
    else if(d>0.87){ c=Nz.C(0.93,0.96,0.8); h=0.55; }
    else { double sp=Math.Abs(Fr(ang*10/(2*PI))-0.5)*2;
      if(sp>0.9 || d<0.1){ c=Nz.C(0.94,0.96,0.82); h=0.6; }
      else { c=Nz.Mix(Nz.C(0.7,0.84,0.33),Nz.C(0.83,0.92,0.52),n*0.7+0.3*(0.5+0.5*Math.Sin(d*90))); h=0.3+n*0.2; } }
    return C4(c,h); },2); }
  static int[] RindTex(Scene s){ return s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,6,3,72); double cell=Nz.Cell(u,v,40,73); var c=Nz.Mix(Nz.C(0.32,0.58,0.13),Nz.C(0.2,0.42,0.08),n); if(cell<0.13) c=Nz.Mix(c,Nz.C(0.42,0.66,0.2),0.6); return C4(c,cell); },2); }
  static int[] SpeckleTex(Scene s){ return s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,4,4,121); double g=0.75+0.12*n; double h=n*0.3; if(Nz.Cell(u,v,48,122)<0.08){ g=1.0; h=0.5; } else if(Nz.Cell(u,v,40,123)<0.06){ g=0.36; h=0.2; } return new[]{g,g,g,h}; },1.2); }

  public static void Ramekin(Scene s,Mat m,double x,double y,double z,double r,double h){
    s.Lathe(m,A(0,r*0.85,r*0.9,r,r*1.04,r*1.04,r*0.97,r*0.92,0),A(0,0,0.001,h*0.15,h*0.95,h,h,h*0.2,h*0.2),72,new Xf().T(x,y,z),0,1,0.05);
  }

  // ================= HAMBÚRGUER =================
  public static string Burger(string dir){
    var s=new Scene(7);
    var tWood=WoodTex(s,1.0);
    var tBun=s.Tex(512,(u,v)=>{ double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2; double n=Nz.Fbm(u,v,6,4,11); double f2=Nz.Fbm(u,v,64,2,12);
      double toast=1-Nz.Ss(0.15,0.95,d); var c=Nz.Mix(Nz.C(0.94,0.68,0.34),Nz.C(0.55,0.26,0.08),toast*0.9+(n-0.5)*0.6); double k=0.92+0.08*f2; return new[]{c[0]*k,c[1]*k,c[2]*k,n*0.4+f2*0.6}; },2.5);
    var tMeat=s.Tex(512,(u,v)=>{ double n1=Nz.Fbm(u,v,8,5,21), n2=Nz.Fbm(u,v,40,3,22); var c=Nz.Mix(Nz.C(0.46,0.25,0.13),Nz.C(0.2,0.09,0.05),n1); c=Nz.Mix(c,Nz.C(0.07,0.045,0.035),Nz.Ss(0.56,0.7,n2)); return C4(c,n2*0.7+n1*0.3); },8);
    var tTom=TomatoTex(s);
    var tLet=s.Tex(512,(u,v)=>{ double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.95; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,10,4,311);
      double vein=Math.Pow(Math.Abs(Math.Cos(ang*6+n*3)),60); var c=Nz.Mix(Nz.C(0.86,0.93,0.56),Nz.C(0.3,0.62,0.15),Nz.Ss(0.05,0.95,d)+(n-0.5)*0.3); c=Nz.Mix(c,Nz.C(0.93,0.97,0.76),vein*0.55); return C4(c,vein*0.6+n*0.4); },3);
    var tFry=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,8,3,321), sp=Nz.Fbm(u,v,32,2,322); var c=Nz.Mix(Nz.C(0.99,0.82,0.44),Nz.C(0.86,0.58,0.24),n); c=Nz.Mix(c,Nz.C(0.62,0.38,0.16),Nz.Ss(0.62,0.74,sp)*0.7); return C4(c,n); },1.5);
    var tMayo=s.Tex(256,(u,v)=>{ double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,6,3,331); var c=Nz.Mix(Nz.C(0.92,0.93,0.74),Nz.C(0.8,0.86,0.6),n); if(Nz.Cell(u,v,40,332)<0.09) c=Nz.C(0.22,0.42,0.14); double sw=0.5+0.5*Math.Sin(d*35+ang*2+n*4); return C4(c,sw); },2);
    var madeira=s.M("tabua",1,1,1,0.72,0,tWood,1);
    var pao=s.M("pao-brioche",1,1,1,0.42,0,tBun,0.8);
    var carne=s.M("blend",1,1,1,0.72,0,tMeat,1.2);
    var queijo=s.M("cheddar",0.99,0.64,0.1,0.25,0);
    var tomate=s.M("tomate",1,1,1,0.22,0,tTom,0.5);
    var alface=s.M("alface",1,1,1,0.45,0,tLet,1);
    var gergelim=s.M("gergelim",0.97,0.92,0.78,0.5,0);
    var fritas=s.M("fritas",1,1,1,0.5,0,tFry,0.6);
    var louca=s.M("ramequim",0.96,0.96,0.94,0.12,0);
    var maionese=s.M("maionese",1,1,1,0.28,0,tMayo,0.6);
    var palito=s.M("palito",0.86,0.72,0.5,0.7,0);
    var bandeira=s.M("bandeira",0.93,0.87,0.74,0.85,0);
    s.Box(madeira,0.30,0.02,0.20,new Xf().T(0,0.01,0),0.3);
    double cx=-0.05, b=0.02; var X=new Xf().T(cx,0,0);
    s.Lathe(pao,A(0,0.05,0.055,0.057,0.055,0),A(b,b,b+0.003,b+0.009,b+0.015,b+0.016),72,X,1,0.13,0,Wob(s,0.02));
    b+=0.015;
    s.Lathe(carne,A(0,0.055,0.058,0.059,0.057,0),A(b,b,b+0.004,b+0.011,b+0.017,b+0.018),96,X,1,0.12,0,Wob(s,0.035),(r,th,y)=>r>0.01?0.0012*Math.Sin(17*th)*(r/0.058):0);
    b+=0.018;
    Func<double,double,double> sq=(th,r)=>Math.Pow(Math.Pow(Math.Abs(Math.Cos(th)),6)+Math.Pow(Math.Abs(Math.Sin(th)),6),-1.0/6);
    double cb=b;
    s.Lathe(queijo,A(0,0.02,0.035,0.045,0.052,0.058,0.058,0.052,0.045,0.035,0.02,0),A(cb,cb,cb,cb,cb,cb,cb+0.003,cb+0.003,cb+0.003,cb+0.003,cb+0.003,cb+0.003),128,X,1,0.15,0,sq,
      (r,th,y)=>{ double eff=r*sq(th,r); double t=Math.Max(0,(eff-0.05)/0.023); return -0.02*Math.Pow(t,1.6)*(0.65+0.35*Math.Sin(5*th+0.7)); });
    b+=0.003;
    double tb=b;
    s.Lathe(tomate,A(0,0.046,0.048,0.046,0),A(tb,tb,tb+0.003,tb+0.006,tb+0.006),64,new Xf().T(cx+0.014,0,0.006),1,0.1,0);
    s.Lathe(tomate,A(0,0.046,0.048,0.046,0),A(tb,tb,tb+0.003,tb+0.006,tb+0.006),64,new Xf().R(0,1.1,0).T(cx-0.016,0.001,-0.008),1,0.1,0);
    double lb=b+0.0075;
    s.Lathe(alface,A(0,0.03,0.05,0.064,0.069,0.064,0.05,0.03,0),A(lb,lb,lb,lb,lb+0.002,lb+0.004,lb+0.004,lb+0.004,lb+0.004),144,X,1,0.15,0,
      (th,r)=>1+0.07*Math.Sin(7*th+1)+0.04*Math.Sin(13*th),(r,th,y)=>{ double t=r/0.069; return t*t*(0.008*Math.Sin(15*th)-0.005); });
    b=lb+0.004;
    double[] tr=A(0,0.054,0.057,0.056,0.05,0.04,0.025,0); double[] ty=A(b,b,b+0.004,b+0.012,b+0.024,b+0.033,b+0.039,b+0.041);
    s.Lathe(pao,tr,ty,128,X,1,0.13,0,Wob(s,0.015));
    for(int k=0;k<55;k++){
      double ang=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*0.046; double h=b+0.041;
      for(int i=tr.Length-1;i>0;i--) if(rr<=tr[i-1] && rr>=tr[i]){ double t=(rr-tr[i])/(tr[i-1]-tr[i]); h=ty[i]+t*(ty[i-1]-ty[i]); }
      s.Ellipsoid(gergelim,cx+rr*Math.Cos(ang),h+0.0002,rr*Math.Sin(ang),0.0022,0.0009,0.0012,0,s.Rnd(0,3.14),0,8,1,0.01);
    }
    s.Tube(palito,Path(cx+0.006,0.06,0.004, cx+0.003,0.145,0.0),t=>0.0016,8,1,0.05,true);
    s.Box(bandeira,0.03,0.018,0.0008,new Xf().T(cx+0.0035+0.0155,0.13,0.0),0);
    double fx=0.085, fz=0.03;
    for(int k=0;k<12;k++){
      double ang=s.Rnd(-0.6,0.6)+(k%3==0?0.9:0); double Lh=s.Rnd(0.065,0.09)/2; int layer=k<5?0:(k<9?1:2);
      double y=0.02+0.0045+layer*0.0085; double ox=fx+s.Rnd(-0.012,0.012), oz=fz+s.Rnd(-0.022,0.022); double dx=Math.Cos(ang)*Lh, dz=Math.Sin(ang)*Lh; double tilt=s.Rnd(-0.004,0.004);
      s.Tube(fritas,Line(new[]{ox-dx,y-tilt,oz-dz},new[]{ox+dx,y+tilt,oz+dz},4),t=>0.0058,4,1,0.03,true);
    }
    Ramekin(s,louca,0.085,0.02,-0.06,0.024,0.026);
    s.Lathe(maionese,A(0.0228,0.014,0),A(0.0205,0.024,0.026),48,new Xf().T(0.085,0.02,-0.06),1,0.05,0);
    return s.Write(Path.Combine(dir,"hamburguer.glb"),"Hamburguer Brasa");
  }

  // ================= PICANHA =================
  public static string Picanha(string dir){
    var s=new Scene(13);
    var tWood=WoodTex(s,0.82);
    var tCorte=s.Tex(512,(u,v)=>{ double e=Math.Min(Math.Min(u,1-u),Math.Min(v,1-v))*2; double n=Nz.Fbm(u,v,6,4,41); double e2=e+(Nz.Fbm(u,v,10,3,43)-0.5)*0.08;
      var pink=Nz.Mix(Nz.C(0.84,0.38,0.37),Nz.C(0.66,0.2,0.22),n); double[] c;
      if(e2<0.05) c=Nz.Mix(Nz.C(0.2,0.1,0.05),Nz.C(0.34,0.17,0.08),n);
      else c=Nz.Mix(Nz.Mix(Nz.C(0.5,0.33,0.24),Nz.C(0.62,0.42,0.34),n),pink,Nz.Ss(0.07,0.2,e2));
      double m=Math.Abs(Math.Sin((u*3+Nz.Fbm(u,v,4,4,42)*4)*6)); if(m<0.05 && e2>0.18) c=Nz.Mix(c,Nz.C(0.95,0.84,0.78),0.45);
      double juice=Nz.Fbm(u,v,24,2,44); c=Nz.Mix(c,Nz.C(0.55,0.1,0.12),Nz.Ss(0.6,0.75,juice)*0.35*Nz.Ss(0.15,0.3,e2));
      return C4(c,0.15*Math.Sin(v*160+n*20)+0.5*n+(e2<0.05?0.25:0)); },3);
    var tCrosta=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,8,4,45), f=Nz.Fbm(u,v,48,2,46); var c=Nz.Mix(Nz.C(0.46,0.25,0.12),Nz.C(0.24,0.12,0.06),n*0.7+f*0.3);
      double gm=Fr(u*3+v*3+n*0.15); if(gm<0.12) c=Nz.Mix(c,Nz.C(0.09,0.05,0.035),0.85); return C4(c,f*0.6+n*0.4-(gm<0.12?0.3:0)); },6);
    var tFat=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,5,4,51); var c=Nz.Mix(Nz.C(0.98,0.92,0.76),Nz.C(0.94,0.82,0.58),n); c=Nz.Mix(c,Nz.C(0.78,0.5,0.22),Nz.Ss(0.45,0.7,Nz.Fbm(u,v,10,3,52))*0.85); return C4(c,n); },2);
    var tFar=s.Tex(512,(u,v)=>{ double g=Nz.Fbm(u,v,64,2,61), n=Nz.Fbm(u,v,8,3,62); var c=Nz.Mix(Nz.C(0.93,0.78,0.48),Nz.C(0.7,0.5,0.25),g*0.7+n*0.3);
      if(Nz.Cell(u,v,18,63)<0.07) c=Nz.C(0.5,0.18,0.12); else if(Nz.Cell(u,v,22,64)<0.05) c=Nz.C(0.22,0.47,0.15); return C4(c,g); },6);
    var tLime=LimeTex(s); var tRind=RindTex(s);
    var madeira=s.M("tabua",1,1,1,0.7,0,tWood,1);
    var carne=s.M("picanha-corte",1,1,1,0.42,0,tCorte,0.9);
    var crosta=s.M("picanha-crosta",1,1,1,0.6,0,tCrosta,1.4);
    var gordura=s.M("capa-gordura",1,1,1,0.3,0,tFat,0.8);
    var louca=s.M("ramequim",0.2,0.19,0.18,0.35,0);
    var farofa=s.M("farofa",1,1,1,0.9,0,tFar,1.5);
    var molho=s.M("vinagrete-caldo",0.82,0.55,0.28,0.08,0);
    var tomate=s.M("tomate",0.9,0.15,0.1,0.25,0);
    var cebola=s.M("cebola",0.96,0.94,0.88,0.3,0);
    var pimentao=s.M("pimentao",0.3,0.62,0.18,0.25,0);
    var sal=s.M("sal-grosso",0.99,0.99,0.98,0.2,0);
    var casca=s.M("limao-casca",1,1,1,0.4,0,tRind,1);
    var limao=s.M("limao",1,1,1,0.25,0,tLime,0.5);
    var alecrim=s.M("alecrim",0.2,0.34,0.19,0.5,0);
    var talo=s.M("alecrim-talo",0.42,0.33,0.2,0.7,0);
    s.Box(madeira,0.36,0.022,0.22,new Xf().T(0,0.011,0),0.36);
    double top=0.022, w=0.014, h=0.036, d=0.11, a=-0.85;
    for(int i=0;i<6;i++){
      double x=-0.15+i*0.024, yc=top+(h*Math.Cos(Math.Abs(a))+w*Math.Sin(Math.Abs(a)))/2; double ry=s.Rnd(-0.06,0.06), zo=s.Rnd(-0.004,0.004);
      s.Box(crosta,w,h,d,new Xf().R(0,ry,a).T(x,yc,zo),0,carne);
      double o=h/2+0.0045-0.001; double ox=-o*Math.Sin(a), oy=o*Math.Cos(a);
      s.Box(gordura,w*1.02,0.009,d,new Xf().R(0,ry,a).T(x+ox,yc+oy,zo),0);
      for(int k=0;k<5;k++){ double s1=s.Rnd(-0.012,0.012), s2=s.Rnd(-0.045,0.045); double nxu=-Math.Cos(a), nyu=-Math.Sin(a); double lx=-Math.Sin(a), ly=Math.Cos(a);
        s.Box(sal,0.0026,0.0022,0.0024,new Xf().R(s.Rnd(0,3),s.Rnd(0,3),s.Rnd(0,3)).T(x+nxu*(w/2+0.0008)+lx*s1,yc+nyu*(w/2+0.0008)+ly*s1,zo+s2),0); }
    }
    Ramekin(s,louca,0.115,0.022,-0.05,0.034,0.03);
    s.Lathe(farofa,A(0.0325,0.025,0.012,0),A(0.022+0.024,0.022+0.031,0.022+0.035,0.022+0.036),64,new Xf().T(0.115,0,-0.05),1,0.07,0,Wob(s,0.03),(r,th,y)=>0.0015*Math.Sin(9*th)*(r/0.03));
    Ramekin(s,louca,0.115,0.022,0.055,0.03,0.028);
    s.Lathe(molho,A(0.0285,0),A(0.022+0.021,0.022+0.021),48,new Xf().T(0.115,0,0.055),1,0.06,0);
    for(int k=0;k<34;k++){ double ang=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*0.024; var mm=k%3==0?cebola:(k%3==1?tomate:pimentao); double sz=s.Rnd(0.004,0.006);
      s.Box(mm,sz,sz*0.8,sz,new Xf().R(s.Rnd(-0.4,0.4),s.Rnd(0,3),s.Rnd(-0.4,0.4)).T(0.115+rr*Math.Cos(ang),0.022+0.0215+s.Rnd(0,0.003),0.055+rr*Math.Sin(ang)),0); }
    // meio limão
    double R=0.022; int hk=10; var hp=new double[hk+1]; var hy=new double[hk+1];
    for(int k=0;k<=hk;k++){ double ph=-PI/2+(PI/2)*k/hk; hp[k]=R*Math.Cos(ph); hy[k]=R*Math.Sin(ph)+R; } hp[0]=0;
    var limX=new Xf().R(0.35,0.4,0).T(0.035,0.0245,-0.075);
    s.Lathe(casca,hp,hy,48,limX,0,3,0.02);
    s.Lathe(limao,A(R,0),A(R,R),48,limX,1,2*R/0.96,0);
    // alecrim
    var stem=new List<double[]>(); for(int k=0;k<8;k++){ double t=k/7.0; stem.Add(new[]{-0.13+0.1*t,0.0235+0.0004*Math.Sin(t*3),0.088-0.01*t*t}); }
    s.Tube(talo,stem,t=>0.0011,6,1,0.02,true);
    for(int k=0;k<40;k++){ double t=0.05+0.9*k/39.0; int si=(int)(t*7); double ft=t*7-si; if(si>=7){si=6;ft=1;} var p0=stem[si]; var p1=stem[si+1];
      double px=p0[0]+(p1[0]-p0[0])*ft, py=p0[1]+(p1[1]-p0[1])*ft, pz=p0[2]+(p1[2]-p0[2])*ft; double side=(k%2==0)?0.75:-0.75; double ang=Math.Atan2(-(p1[2]-p0[2]),p1[0]-p0[0])+side;
      s.Ellipsoid(alecrim,px+Math.Cos(ang)*0.0055,py+0.0008,pz-Math.Sin(ang)*0.0055,0.0068,0.0008,0.0013,0,ang,0,8,1,0.02); }
    return s.Write(Path.Combine(dir,"picanha.glb"),"Picanha na Brasa");
  }

  // ================= PIZZA =================
  public static string Pizza(string dir){
    var s=new Scene(11);
    var tWood=WoodTex(s,1.05);
    var tCrust=s.Tex(1024,(u,v)=>{ double n=Nz.Fbm(u,v,6,4,81); var c=Nz.Mix(Nz.C(0.96,0.82,0.56),Nz.C(0.82,0.55,0.28),n); double lp=Nz.Fbm(u,v,28,3,82);
      c=Nz.Mix(c,Nz.C(0.55,0.3,0.14),Nz.Ss(0.58,0.64,lp)*0.6); c=Nz.Mix(c,Nz.C(0.13,0.08,0.05),Nz.Ss(0.64,0.69,lp)*0.95);
      double fl=Nz.Fbm(u,v,40,2,83); c=Nz.Mix(c,Nz.C(0.97,0.95,0.9),Nz.Ss(0.66,0.76,fl)*0.5); return C4(c,lp*0.7+n*0.3); },4);
    var tSauce=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,10,4,91); var c=Nz.Mix(Nz.C(0.8,0.17,0.07),Nz.C(0.55,0.07,0.03),n); if(Nz.Cell(u,v,50,92)<0.06) c=Nz.C(0.3,0.35,0.12); return C4(c,n); },2);
    var tMozz=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,5,4,101), bl=Nz.Fbm(u,v,14,3,102); var c=Nz.Mix(Nz.C(0.99,0.97,0.9),Nz.C(0.95,0.9,0.78),n); c=Nz.Mix(c,Nz.C(0.86,0.6,0.28),Nz.Ss(0.58,0.68,bl)*0.85); return C4(c,bl); },3);
    var tTom=TomatoTex(s); var tLeaf=LeafTex(s);
    var madeira=s.M("pa-de-madeira",1,1,1,0.7,0,tWood,1);
    var massa=s.M("massa",1,1,1,0.75,0,tCrust,1.2);
    var molho=s.M("molho",1,1,1,0.3,0,tSauce,0.6);
    var muss=s.M("mussarela",1,1,1,0.35,0,tMozz,1);
    var pele=s.M("tomate-pele",0.86,0.12,0.06,0.18,0);
    var tomate=s.M("tomate-corte",1,1,1,0.25,0,tTom,0.5);
    var manj=s.M("manjericao",0.32,0.66,0.22,0.35,0,tLeaf,0.8);
    var parm=s.M("parmesao",0.98,0.93,0.74,0.55,0);
    s.Lathe(madeira,A(0,0.198,0.2,0.2,0.198,0),A(0,0,0.002,0.01,0.012,0.012),128,new Xf(),1,0.42,0);
    s.Box(madeira,0.13,0.012,0.045,new Xf().T(0.2+0.065-0.008,0.006,0),0.42);
    double t=0.012;
    s.Lathe(massa,A(0,0.168,0.174,0.177,0.175,0.168,0.158,0.150,0),A(t,t,t+0.004,t+0.011,t+0.018,t+0.023,t+0.021,t+0.012,t+0.009),160,new Xf(),1,0.37,0,Wob(s,0.012),(r,th,y)=>r>0.15?0.002*Math.Sin(9*th+r*80):0);
    s.Lathe(molho,A(0.152,0.12,0.06,0),A(t+0.0105,t+0.011,t+0.0112,t+0.0112),128,new Xf(),1,0.37,0,Wob(s,0.02));
    double[,] mz={{0.05,0.06,0.03},{-0.07,0.07,0.028},{-0.1,-0.03,0.03},{0.09,-0.05,0.027},{-0.02,-0.1,0.03},{0,0,0.032},{0.11,0.03,0.024},{-0.04,0.11,0.024},{0.04,-0.12,0.022},{-0.12,0.05,0.022},{0.06,0.12,0.02}};
    for(int k=0;k<mz.GetLength(0);k++) s.Ellipsoid(muss,mz[k,0],t+0.0115,mz[k,1],mz[k,2],0.0045,mz[k,2]*0.9,0,s.Rnd(0,3),0,32,1,0.07,Wob(s,0.1));
    double[,] tm={{0.02,-0.06},{-0.05,0.03},{0.1,0.08},{-0.09,-0.08},{0.1,-0.09},{-0.1,0.09},{0.03,0.1}};
    double Rt=0.011; int hk=8; var hp=new double[hk+1]; var hy=new double[hk+1]; for(int k=0;k<=hk;k++){ double ph=-PI/2+(PI/2)*k/hk; hp[k]=Rt*Math.Cos(ph); hy[k]=Rt*Math.Sin(ph); } hp[0]=0;
    for(int k=0;k<tm.GetLength(0);k++){ var X=new Xf().R(s.Rnd(-0.15,0.15),s.Rnd(0,6),0).T(tm[k,0],t+0.0185,tm[k,1]); s.Lathe(pele,hp,hy,32,X,0,2,0.02); s.Lathe(tomate,A(Rt,0),A(0,0),32,X,1,2*Rt/0.92,0); }
    double[,] bs={{-0.03,0.06,0.5},{0.07,-0.01,2.0},{-0.06,-0.06,1.2},{0.03,-0.11,2.8},{0.12,0.05,0.2},{-0.12,0.0,1.6},{0.0,0.025,3.6}};
    for(int k=0;k<bs.GetLength(0);k++) s.Ellipsoid(manj,bs[k,0],t+0.0175,bs[k,1],0.021,0.0016,0.011,s.Rnd(-0.12,0.12),bs[k,2],0,24,1,0.042);
    for(int k=0;k<10;k++){ double ang=s.Rnd(0,2*PI), rr=s.Rnd(0.02,0.13); s.Box(parm,s.Rnd(0.009,0.014),0.0008,s.Rnd(0.005,0.008),new Xf().R(s.Rnd(-0.2,0.2),s.Rnd(0,3),s.Rnd(-0.2,0.2)).T(rr*Math.Cos(ang),t+0.0185,rr*Math.Sin(ang)),0); }
    return s.Write(Path.Combine(dir,"pizza.glb"),"Pizza Margherita");
  }

  // ================= AÇAÍ =================
  public static string Acai(string dir){
    var s=new Scene(23);
    var tSpk=SpeckleTex(s);
    var tAcai=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,4,5,111); double sw=0.5+0.5*Math.Sin((u+n*0.8)*30); var c=Nz.Mix(Nz.C(0.34,0.08,0.25),Nz.C(0.2,0.04,0.14),n); c=Nz.Mix(c,Nz.C(0.48,0.16,0.36),sw*0.18); return C4(c,sw*0.6+n*0.4); },3);
    var tBan=s.Tex(256,(u,v)=>{ double px=(u-0.5)*2/0.9, pz=(v-0.5)*2/0.9; double d=Math.Sqrt(px*px+pz*pz); var c=Nz.Mix(Nz.C(0.99,0.96,0.82),Nz.C(0.96,0.88,0.62),d); double h=0.3;
      for(int k=0;k<3;k++){ double a=PI/2+k*2*PI/3; double dx=px-0.13*Math.Cos(a), dz=pz-0.13*Math.Sin(a); if(dx*dx+dz*dz<0.0018){ c=Nz.C(0.36,0.25,0.15); h=0.1; } }
      if(d<0.3) c=Nz.Mix(c,Nz.C(0.93,0.84,0.6),0.4*(1-d/0.3)); return C4(c,h+0.1*Nz.Fbm(u,v,8,2,113)); },1.5);
    var tStr=s.Tex(256,(u,v)=>{ double row=Math.Floor(v*8); double cx=Fr(u*8+(row%2)*0.5), cy=Fr(v*8); double dd=Math.Sqrt((cx-0.5)*(cx-0.5)+(cy-0.5)*(cy-0.5)); var c=Nz.Mix(Nz.C(0.88,0.09,0.12),Nz.C(0.7,0.04,0.08),Nz.Fbm(u,v,4,3,141)); double h=0.6;
      if(dd<0.11){ c=Nz.C(0.95,0.84,0.4); h=0.55; } else if(dd<0.2){ c=Nz.Mix(c,Nz.C(0.5,0.02,0.05),0.5); h=0.2; } return C4(c,h); },3);
    var tStrCut=s.Tex(256,(u,v)=>{ double rr=Cl(u/0.38), yy=Cl(v/0.93); var pale=Nz.C(0.99,0.86,0.86); var red=Nz.C(0.88,0.1,0.15); var c=Nz.Mix(pale,red,Nz.Ss(0.3,0.85,rr+(Nz.Fbm(u,v,6,3,142)-0.5)*0.25)); if(Fr(yy*10+rr*2)<0.05 && rr<0.7) c=Nz.Mix(c,Nz.C(1,0.95,0.95),0.5); return C4(c,0.3); },1);
    var tLeaf=LeafTex(s); var tWood=WoodTex(s,1.0);
    var tigela=s.M("tigela-ceramica",0.36,0.6,0.66,0.32,0,tSpk,0.6);
    var acai=s.M("acai",1,1,1,0.32,0,tAcai,1);
    var banana=s.M("banana",1,1,1,0.5,0,tBan,0.6);
    var morango=s.M("morango",1,1,1,0.28,0,tStr,1);
    var morCorte=s.M("morango-corte",1,1,1,0.3,0,tStrCut,0.4);
    var gra1=s.M("granola-clara",0.78,0.56,0.28,0.85,0); var gra2=s.M("granola-escura",0.56,0.35,0.15,0.85,0); var aveia=s.M("aveia",0.92,0.82,0.62,0.8,0);
    var coco=s.M("coco",0.99,0.98,0.95,0.7,0);
    var leite=s.M("leite-condensado",0.99,0.95,0.84,0.12,0);
    var hortela=s.M("hortela",0.45,0.82,0.38,0.4,0,tLeaf,0.8);
    var colher=s.M("colher-madeira",1,1,1,0.6,0,tWood,0.6);
    s.Lathe(tigela,A(0,0.034,0.036,0.036,0.058,0.073,0.075,0.074,0.071,0.069,0.055,0.032,0),A(0,0,0.002,0.006,0.028,0.062,0.07,0.072,0.07,0.063,0.031,0.012,0.012),128,new Xf(),0,6,0.05);
    s.Lathe(acai,A(0.0705,0.065,0.05,0.03,0),A(0.063,0.067,0.07,0.072,0.073),96,new Xf(),1,0.15,0,Wob(s,0.01),(r,th,y)=>0.0015*Math.Sin(5*th)*Math.Sin(r*90));
    Func<double,double> H=(r)=>0.073-0.0105*Math.Pow(r/0.07,1.6);
    for(int k=0;k<6;k++){ double ang=-0.75+k*0.28, r=0.047; s.Lathe(banana,A(0,0.0135,0.0145,0.0135,0),A(0,0,0.0025,0.005,0.005),32,new Xf().R(0.3,PI/2-ang,0).T(r*Math.Cos(ang),H(r)+0.0008,r*Math.Sin(ang)),1,0.03,0); }
    var spr=A(0,0.006,0.0105,0.0115,0.01,0.0065,0.0025,0); var spy=A(0,0.0005,0.004,0.01,0.017,0.023,0.027,0.028);
    for(int k=0;k<4;k++){ double ang=1.0+k*0.38, r=0.03; s.Lathe(morango,spr,spy,24,new Xf().R(PI/2,PI/2-ang,0).T(r*Math.Cos(ang),H(0.045)+0.003,r*Math.Sin(ang)),0,6,0.01,null,null,0,PI,morCorte,0.03); }
    for(int k=0;k<90;k++){ double ang=s.Rnd(3.55,5.25), r=s.Rnd(0.018,0.066); s.Ellipsoid(k%2==0?gra1:gra2,r*Math.Cos(ang),H(r)+0.002,r*Math.Sin(ang),s.Rnd(0.0025,0.005),s.Rnd(0.0018,0.003),s.Rnd(0.0025,0.0045),s.Rnd(0,1),s.Rnd(0,6),0,8,1,0.01); }
    for(int k=0;k<14;k++){ double ang=s.Rnd(3.55,5.25), r=s.Rnd(0.02,0.064); s.Ellipsoid(aveia,r*Math.Cos(ang),H(r)+0.004,r*Math.Sin(ang),0.0042,0.0006,0.003,s.Rnd(-0.4,0.4),s.Rnd(0,6),0,10,1,0.01); }
    for(int k=0;k<50;k++){ double ang=s.Rnd(2.55,3.35), r=s.Rnd(0.02,0.066); s.Ellipsoid(coco,r*Math.Cos(ang),H(r)+0.0012,r*Math.Sin(ang),0.0035,0.0006,0.001,0,s.Rnd(0,6),0,6,1,0.01); }
    var dr=new List<double[]>(); for(int k=0;k<60;k++){ double t=k/59.0; double x=-0.04+0.075*t, z=-0.004+0.017*Math.Sin(t*PI*6); dr.Add(new[]{x,H(Math.Sqrt(x*x+z*z))+0.0045,z}); }
    s.Tube(leite,dr,t=>0.0017,8,1,0.02,true);
    for(int k=0;k<3;k++){ double ang=k*2.1+0.3; s.Ellipsoid(hortela,0.008*Math.Cos(ang),H(0)+0.007,-0.008*Math.Sin(ang),0.013,0.0012,0.007,0.0,ang,0.35,20,1,0.026); }
    s.Ellipsoid(colher,-0.005,0.0046,0.106,0.019,0.0045,0.013,0,0,0,24,1,0.2);
    s.Tube(colher,Line(new[]{0.012,0.005,0.106},new[]{0.13,0.008,0.098},6),t=>0.0034-0.001*t,10,1,0.2,true);
    return s.Write(Path.Combine(dir,"acai.glb"),"Bowl de Acai");
  }

  // ================= CHEESECAKE =================
  static void Berry(Scene s,Mat rasp,Mat blue,Mat crown,double x,double y,double z,bool isRasp){
    if(isRasp) s.Lathe(rasp,A(0,0.0055,0.008,0.0085,0.0072,0.0045,0),A(0,0.0004,0.004,0.009,0.0135,0.0165,0.017),24,new Xf().R(s.Rnd(-0.3,0.3),s.Rnd(0,6),s.Rnd(-0.3,0.3)).T(x,y-0.001,z),0,9,0.0045);
    else { s.Ellipsoid(blue,x,y+0.0045,z,0.0058,0.005,0.0058,0,0,0,16,0,2,null,0.02); s.Torus(crown,0.0016,0.0006,new Xf().T(x,y+0.0095,z)); }
  }
  public static string Cheesecake(string dir){
    var s=new Scene(31);
    var tSpk=SpeckleTex(s);
    var tCreme=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,6,3,131); var c=Nz.Mix(Nz.C(1.0,0.96,0.86),Nz.C(0.96,0.9,0.76),n); double h=0.5; if(Nz.Cell(u,v,60,132)<0.06){ c=Nz.Mix(c,Nz.C(0.86,0.8,0.66),0.6); h=0.2; } return C4(c,h+n*0.2); },1.5);
    var tCrumb=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,40,3,141), m=Nz.Fbm(u,v,6,3,142); var c=Nz.Mix(Nz.C(0.8,0.58,0.33),Nz.C(0.52,0.33,0.16),n*0.7+m*0.3); return C4(c,n); },6);
    var tRasp=s.Tex(128,(u,v)=>{ double dd=Math.Sqrt((u-0.5)*(u-0.5)+(v-0.5)*(v-0.5)); var c=Nz.Mix(Nz.C(0.95,0.28,0.42),Nz.C(0.6,0.03,0.15),Nz.Ss(0.15,0.5,dd)); return C4(c,Math.Sqrt(Math.Max(0,0.25-dd*dd))*2); },6);
    var tLeaf=LeafTex(s);
    var prato=s.M("prato-ceramica",0.34,0.32,0.31,0.4,0,tSpk,0.5);
    var base=s.M("base-biscoito",1,1,1,0.9,0,tCrumb,1.5);
    var creme=s.M("creme",1,1,1,0.55,0,tCreme,0.5);
    var calda=s.M("calda",0.52,0.03,0.11,0.08,0);
    var rasp=s.M("framboesa",1,1,1,0.4,0,tRasp,1);
    var blue=s.M("mirtilo",0.24,0.26,0.44,0.55,0);
    var crown=s.M("mirtilo-coroa",0.13,0.1,0.15,0.6,0);
    var hortela=s.M("hortela",0.45,0.82,0.38,0.4,0,tLeaf,0.8);
    s.Lathe(prato,A(0,0.08,0.082,0.085,0.132,0.14,0.139,0.13,0.086,0),A(0,0,0.002,0.006,0.014,0.02,0.022,0.018,0.011,0.011),128,new Xf(),1,0.12,0);
    double cxk=-0.03, y0=0.011, hw=0.39;
    Func<double,double,double,double> drip=(r,th,yy)=>{ if(r<0.0916) return 0; double dd=Math.Max(0,Math.Sin(7*th)+Math.Sin(3*th+1)*0.6); return -0.013*dd*dd; };
    for(int part=0;part<2;part++){
      double th0=part==0?hw:-hw, len=part==0?2*PI-2*hw:2*hw; double ox=part==0?cxk:cxk+0.045;
      var X=new Xf().T(ox,y0,0);
      s.Lathe(base,A(0,0.089,0.091,0.091,0),A(0,0,0.002,0.012,0.012),part==0?120:24,X,0,8,0.03,null,null,th0,len,base,0.03);
      s.Lathe(creme,A(0,0.0905,0.0905,0.0895,0),A(0.012,0.012,0.054,0.057,0.057),part==0?120:24,X,0,10,0.05,null,null,th0,len,creme,0.1);
      s.Lathe(calda,A(0,0.0895,0.0918,0.0905,0.08,0),A(0.0565,0.0565,0.056,0.0605,0.061,0.061),part==0?180:36,X,1,0.2,0,null,drip,th0,len,calda,0.1);
    }
    double topY=y0+0.061;
    for(int k=0;k<26;k++){ double th=s.Rnd(0.65,2*PI-0.65), r=0.012+Math.Sqrt(s.Rnd(0,1))*0.064; Berry(s,rasp,blue,crown,cxk+r*Math.Cos(th),topY,r*Math.Sin(th),k%5<3); }
    for(int k=0;k<4;k++){ double th=s.Rnd(-0.2,0.2), r=s.Rnd(0.04,0.075); Berry(s,rasp,blue,crown,cxk+0.045+r*Math.Cos(th),topY,r*Math.Sin(th),k%2==0); }
    s.Ellipsoid(hortela,cxk-0.006,topY+0.02,0.004,0.016,0.0015,0.008,0.3,0.8,0,20,1,0.032);
    s.Ellipsoid(hortela,cxk-0.016,topY+0.021,-0.006,0.014,0.0015,0.007,-0.3,2.3,0,20,1,0.028);
    s.Ellipsoid(calda,0.04,0.0113,0.06,0.022,0.0012,0.014,0,0.5,0,32,1,0.05);
    Berry(s,rasp,blue,crown,0.06,0.011,-0.055,true); Berry(s,rasp,blue,crown,0.045,0.011,-0.068,false); Berry(s,rasp,blue,crown,0.032,0.0125,0.068,false);
    return s.Write(Path.Combine(dir,"cheesecake.glb"),"Cheesecake Frutas Vermelhas");
  }

  // ================= CAIPIRINHA =================
  public static string Caipirinha(string dir){
    var s=new Scene(47);
    var tCork=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,32,3,151); double c0=Nz.Cell(u,v,40,152); var c=Nz.Mix(Nz.C(0.84,0.66,0.44),Nz.C(0.6,0.42,0.25),n); if(c0<0.09) c=Nz.C(0.42,0.27,0.15); return C4(c,n+(c0<0.09?-0.3:0)); },4);
    var tIce=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,6,4,161); double cr=Math.Abs(Math.Sin((u+n)*14)); return new[]{1.0,1.0,1.0,n+(cr<0.05?0.4:0)}; },3);
    var tStraw=s.Tex(256,(u,v)=>{ bool g=Fr(2*u+v)<0.5; var c=g?Nz.C(0.2,0.55,0.32):Nz.C(0.97,0.97,0.93); return C4(c,0.2*Nz.Fbm(u,v,16,2,171)); },1);
    var tLime=LimeTex(s); var tRind=RindTex(s);
    var tPulp=s.Tex(256,(u,v)=>{ double c0=Nz.Cell(u,v,14,173); var c=Nz.Mix(Nz.C(0.72,0.85,0.35),Nz.C(0.86,0.93,0.55),c0); return C4(c,c0); },2);
    var cortica=s.M("porta-copos",1,1,1,0.9,0,tCork,1.2);
    var vidro=s.M("vidro",0.94,0.98,0.97,0.03,0); vidro.A=0.16; vidro.Blend=true;
    var liquido=s.M("caipirinha",0.86,0.92,0.6,0.06,0); liquido.A=0.5; liquido.Blend=true;
    var gelo=s.M("gelo",0.93,0.97,1.0,0.1,0,tIce,0.8); gelo.A=0.42; gelo.Blend=true;
    var casca=s.M("limao-casca",1,1,1,0.4,0,tRind,1);
    var polpa=s.M("limao-polpa",1,1,1,0.25,0,tPulp,0.6);
    var rodela=s.M("rodela-limao",1,1,1,0.25,0,tLime,0.5);
    var canudo=s.M("canudo-papel",1,1,1,0.6,0,tStraw,0.3); canudo.Double=true;
    double y0=0.005;
    s.Lathe(cortica,A(0,0.049,0.05,0.05,0.049,0),A(0,0,0.001,0.004,0.005,0.005),96,new Xf(),1,0.1,0);
    s.Lathe(vidro,A(0,0.039,0.0415,0.0425,0.0435,0.0428,0.0418,0.0408,0.038,0),A(y0,y0,y0+0.002,y0+0.006,y0+0.09,y0+0.0915,y0+0.09,y0+0.014,y0+0.0115,y0+0.0112),96,new Xf(),0,4,0.05);
    s.Lathe(liquido,A(0,0.0403,0.0411,0),A(y0+0.0114,y0+0.0114,y0+0.065,y0+0.065),96,new Xf(),0,4,0.05);
    int hk=8; var lp=new double[hk+1]; var ly=new double[hk+1]; for(int k=0;k<=hk;k++){ double ph=-PI/2+PI*k/hk; lp[k]=0.021*Math.Cos(ph); ly[k]=0.023*Math.Sin(ph); } lp[0]=0; lp[hk]=0;
    for(int k=0;k<4;k++){ double ang=k*1.6+0.4, rr=0.01; s.Lathe(casca,lp,ly,16,new Xf().R(s.Rnd(-1,1),s.Rnd(0,6),s.Rnd(-1,1)).T(rr*Math.Cos(ang),y0+0.024+k*0.009,rr*Math.Sin(ang)),0,2,0.02,null,null,0,PI/2,polpa,0.03); }
    for(int k=0;k<44;k++){ double sz=s.Rnd(0.01,0.016); double ang=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*(0.03-sz*0.35); double y=y0+0.028+(k/44.0)*0.064+s.Rnd(-0.004,0.004); if(y>y0+0.088) rr*=0.6;
      s.Box(gelo,sz,sz*s.Rnd(0.75,1),sz*s.Rnd(0.8,1.1),new Xf().R(s.Rnd(0,3),s.Rnd(0,3),s.Rnd(0,3)).T(rr*Math.Cos(ang),y,rr*Math.Sin(ang)),0.02); }
    s.Lathe(rodela,A(0,0.027,0.028,0.027,0),A(-0.003,-0.003,0,0.003,0.003),64,new Xf().R(PI/2,0,0).T(0.043,y0+0.1,0),1,0.058,0);
    s.Tube(canudo,Line(new[]{-0.012,y0+0.015,0.006},new[]{-0.032,y0+0.155,0.02},8),t=>0.0033,20,1,0.02,false);
    return s.Write(Path.Combine(dir,"caipirinha.glb"),"Caipirinha de Limao");
  }

  // ================= CAPPUCCINO =================
  public static string Cappuccino(string dir){
    var s=new Scene(41);
    var tSpk=SpeckleTex(s);
    var tLatte=s.Tex(1024,(u,v)=>{ double x=(u-0.5)*2, y=(v-0.5)*2; double d=Math.Sqrt(x*x+y*y)/0.995; double n=Nz.Fbm(u,v,8,4,401);
      var crema=Nz.Mix(Nz.C(0.62,0.38,0.18),Nz.C(0.5,0.29,0.13),n); var foam=Nz.Mix(Nz.C(0.99,0.95,0.87),Nz.C(0.94,0.86,0.73),n); var mid=Nz.Mix(Nz.C(0.8,0.6,0.38),Nz.C(0.72,0.5,0.3),n);
      double[] c=crema; double h=0.3; double[] sc={0.78,0.6,0.45,0.31,0.18};
      for(int k=0;k<5;k++){ double s0=sc[k]; double hx=x/s0, hy=(y-(0.08-k*0.07))/s0; double q=hx*hx+hy*hy-1; double f=q*q*q-hx*hx*hy*hy*hy; if(f<0){ c=(k%2==0)?foam:mid; h=(k%2==0)?0.6:0.45; } }
      if(Math.Abs(x)<0.012 && y>-0.85 && y<0.7){ c=mid; h=0.45; }
      c=Nz.Mix(c,Nz.C(0.42,0.24,0.1),Nz.Ss(0.82,1.0,d)*0.8);
      if(Nz.Cell(u,v,90,402)<0.08 && Nz.Fbm(u,v,4,2,403)>0.52) c=Nz.Mix(c,Nz.C(0.45,0.25,0.12),0.6);
      return C4(c,h+n*0.2); },1.5);
    var tCookie=s.Tex(256,(u,v)=>{ double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.95; double n=Nz.Fbm(u,v,8,4,411); var c=Nz.Mix(Nz.C(0.93,0.75,0.46),Nz.C(0.78,0.55,0.28),n); c=Nz.Mix(c,Nz.C(0.62,0.38,0.18),Nz.Ss(0.75,1.0,d)); double h=n*0.5; if(Nz.Cell(u,v,7,412)<0.16 && d<0.92){ c=Nz.C(0.24,0.13,0.07); h=0.9; } return C4(c,h); },3);
    var pires=s.M("pires-porcelana",0.97,0.96,0.94,0.15,0);
    var esmalte=s.M("xicara-esmalte",0.2,0.42,0.33,0.22,0,tSpk,0.4);
    var interno=s.M("xicara-interno",0.97,0.96,0.94,0.12,0);
    var latte=s.M("latte-art",1,1,1,0.45,0,tLatte,0.5);
    var inox=s.M("colher-inox",0.86,0.86,0.88,0.22,1);
    var biscoito=s.M("biscoito",1,1,1,0.7,0,tCookie,1.2);
    s.Lathe(pires,A(0,0.034,0.036,0.037,0.075,0.08,0.079,0.073,0.038,0),A(0,0,0.002,0.004,0.012,0.016,0.018,0.015,0.008,0.008),128,new Xf(),0,4,0.05);
    s.Lathe(esmalte,A(0,0.025,0.027,0.0275,0.04,0.0455,0.0462,0.0455,0.0425),A(0.008,0.008,0.01,0.013,0.03,0.058,0.068,0.0705,0.0705),128,new Xf(),0,6,0.05);
    s.Lathe(interno,A(0.0425,0.0415,0.036,0.022,0),A(0.0705,0.06,0.03,0.018,0.017),128,new Xf(),0,4,0.05);
    s.Lathe(latte,A(0.0414,0.03,0.015,0),A(0.0635,0.0648,0.0652,0.0653),96,new Xf(),1,0.0828,0);
    s.Torus(esmalte,0.016,0.0048,new Xf().R(PI/2,0,0).T(0.052,0.042,0));
    s.Ellipsoid(inox,-0.02,0.0172,0.062,0.016,0.0035,0.0105,0,0,0,24,1,0.04);
    s.Tube(inox,Line(new[]{-0.005,0.0175,0.062},new[]{0.05,0.0195,0.058},6),t=>0.0017+0.001*t,10,1,0.05,true);
    s.Lathe(biscoito,A(0,0.017,0.018,0.0175,0),A(0,0,0.003,0.006,0.0065),48,new Xf().R(-0.12,0,0).T(0.042,0.0135,-0.046),1,0.038,0);
    return s.Write(Path.Combine(dir,"cappuccino.glb"),"Cappuccino");
  }
}
}
