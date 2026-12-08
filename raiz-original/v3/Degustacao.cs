namespace Cardapio2 {

public static class Degustacao {
  const double PI=Math.PI;
  static double[] A(params double[] a){ return a; }
  static double Cl(double x){ return Math.Max(0,Math.Min(1,x)); }
  static double Fr(double x){ return x-Math.Floor(x); }
  static double[] C4(double[] c,double h){ return new[]{c[0],c[1],c[2],h}; }
  static List<double[]> Line(double[] a,double[] b,int n){ var l=new List<double[]>(); for(int i=0;i<n;i++){ double t=(double)i/(n-1); l.Add(new[]{a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t}); } return l; }
  static Func<double,double,double> Wob(Scene s,double amt){ double p1=s.Rnd(0,6),p2=s.Rnd(0,6),p3=s.Rnd(0,6); return (th,r)=>1+amt*(Math.Sin(3*th+p1)*0.5+Math.Sin(5*th+p2)*0.3+Math.Sin(11*th+p3)*0.2); }
  static string Out(string dir,string f){ return System.IO.Path.Combine(dir,f); }

  // ---------- texturas ----------
  static int[] LeafTex(Scene s){ return s.Tex(256,(u,v)=>{ double x=(u-0.5)*2, y=(v-0.5)*4, ay=Math.Abs(y);
    double g=0.8+0.12*Nz.Fbm(u,v,8,3,201)-0.15*Cl(ay-0.55); double h=0.2;
    if(ay<0.035){ g=1.0; h=0.9; } else { double sv=Fr(x*3.5+ay*2.2); if(sv<0.06 && ay<0.92){ g=Math.Min(1,g+0.1); h=0.6; } }
    return new[]{g,g,g,h}; },3); }
  static int[] SpeckleTex(Scene s){ return s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,4,4,121); double g=0.75+0.12*n; double h=n*0.3; if(Nz.Cell(u,v,48,122)<0.08){ g=1.0; h=0.5; } else if(Nz.Cell(u,v,40,123)<0.06){ g=0.36; h=0.2; } return new[]{g,g,g,h}; },1.2); }
  static int[] CrumbTex(Scene s,double[] a,double[] b,int seed){ return s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,40,3,seed), m=Nz.Fbm(u,v,6,3,seed+1); return C4(Nz.Mix(a,b,n*0.7+m*0.3),n); },5); }

  // ---------- peças ----------
  static void PratoAba(Scene s,Mat m){ s.Lathe(m,A(0,0.09,0.093,0.1,0.15,0.152,0.15,0.1,0.095,0),A(0,0,0.003,0.008,0.02,0.023,0.026,0.016,0.0145,0.0145),160,new Xf(),0,4,0.05); }
  static void Coupe(Scene s,Mat m,double sc){ s.Lathe(m,A(0,0.08,0.083,0.12,0.138,0.14,0.137,0.12,0.08,0),A(0,0,0.003,0.01,0.02,0.024,0.025,0.019,0.012,0.012),160,new Xf().S(sc,1,sc),1,0.12,0); }
  static void Dot(Scene s,Mat m,double x,double y,double z,double r){ s.Ellipsoid(m,x,y+r*0.22,z,r,r*0.38,r,0,0,0,18,1,2*r); }
  static void Broto(Scene s,Mat folha,Mat talo,double x,double y,double z,double h,double ang){
    var p0=new[]{x,y,z}; var p1=new[]{x+Math.Cos(ang)*0.002,y+h*0.6,z-Math.Sin(ang)*0.002}; var p2=new[]{x+Math.Cos(ang)*0.004,y+h,z-Math.Sin(ang)*0.004};
    s.Tube(talo,new List<double[]>{p0,p1,p2},t=>0.0006,5,1,0.01,false);
    for(int k=0;k<2;k++){ double a=ang+(k==0?0.4:PI+0.4); s.Ellipsoid(folha,p2[0]+Math.Cos(a)*0.0035,p2[1]+0.0006,p2[2]-Math.Sin(a)*0.0035,0.0042,0.0006,0.0026,0,a,0.3,12,1,0.0084); }
  }
  static void Flor(Scene s,Mat petal,Mat centro,double x,double y,double z,double r,double rot){
    for(int k=0;k<5;k++){ double a=rot+k*2*PI/5; s.Ellipsoid(petal,x+Math.Cos(a)*r*0.55,y+r*0.05,z-Math.Sin(a)*r*0.55,r*0.6,r*0.07,r*0.4,0,a,0.22,14,1,r*1.2); }
    s.Ellipsoid(centro,x,y+r*0.12,z,r*0.22,r*0.16,r*0.22,0,0,0,10,1,0.01);
  }
  static List<double[]> Arco(double cx,double cz,double R,double a0,double a1,double y,int n){ var l=new List<double[]>(); for(int i=0;i<n;i++){ double a=a0+(a1-a0)*i/(n-1); l.Add(new[]{cx+R*Math.Cos(a),y,cz+R*Math.Sin(a)}); } return l; }

  // ================= I · OSTRA =================
  public static string Ostra(string dir){
    var s=new Scene(101);
    var tSpk=SpeckleTex(s);
    var tSalt=s.Tex(512,(u,v)=>{ double c=Nz.Cell(u,v,40,501), n=Nz.Fbm(u,v,16,3,502); double g=0.86+0.12*n-(c<0.1?0.1:0); return new[]{g,g,g*0.99,1-c}; },5);
    var tShell=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,6,4,503); double band=0.5+0.5*Math.Sin(v*2*PI*12+n*8); var c=Nz.Mix(Nz.C(0.6,0.57,0.52),Nz.C(0.34,0.3,0.32),band); c=Nz.Mix(c,Nz.C(0.52,0.4,0.48),Nz.Ss(0.55,0.75,Nz.Fbm(u,v,10,3,504))*0.6); return C4(c,band*0.7+n*0.3); },7);
    var tNacar=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,5,4,505), m=Nz.Fbm(u,v,9,3,506); var c=Nz.Mix(Nz.C(0.92,0.91,0.95),Nz.C(0.82,0.87,0.85),n); c=Nz.Mix(c,Nz.C(0.94,0.85,0.9),m*0.6); return C4(c,n*0.3); },1);
    var tMeat=s.Tex(256,(u,v)=>{ double px=(u-0.5)*2,pz=(v-0.5)*2; double d=Math.Sqrt(px*px+pz*pz); double n=Nz.Fbm(u,v,6,4,507); var c=Nz.Mix(Nz.C(0.88,0.84,0.74),Nz.C(0.74,0.7,0.6),n); c=Nz.Mix(c,Nz.C(0.38,0.36,0.36),Nz.Ss(0.6,0.85,d)*0.85); return C4(c,n+Nz.Ss(0.6,0.8,d)*0.3); },2);
    var tLeaf=LeafTex(s);
    var tigela=s.M("tigela-gres",0.17,0.16,0.16,0.62,0,tSpk,0.5);
    var sal=s.M("leito-de-sal",1,1,1,0.55,0,tSalt,1.4);
    var cristal=s.M("sal-cristal",0.99,0.99,0.99,0.2,0);
    var concha=s.M("concha",1,1,1,0.75,0,tShell,1.4);
    var nacar=s.M("nacar",1,1,1,0.12,0,tNacar,0.4);
    var ostra=s.M("ostra",1,1,1,0.22,0,tMeat,0.8);
    var tucupi=s.M("perola-tucupi-negro",0.3,0.13,0.03,0.04,0);
    var oleo=s.M("oleo-jambu",0.36,0.6,0.12,0.05,0);
    var folha=s.M("folha-jambu",0.35,0.62,0.25,0.45,0,tLeaf,0.8);
    var flor=s.M("flor-jambu",0.98,0.78,0.14,0.65,0);
    var floC=s.M("flor-jambu-centro",0.75,0.32,0.08,0.6,0);
    s.Lathe(tigela,A(0,0.05,0.053,0.085,0.1,0.102,0.098,0.08,0.05,0),A(0,0,0.003,0.02,0.045,0.05,0.05,0.03,0.015,0.015),128,new Xf(),0,6,0.05);
    s.Lathe(sal,A(0.0985,0.08,0.05,0.02,0),A(0.044,0.047,0.05,0.052,0.0525),96,new Xf(),1,0.1,0,Wob(s,0.01),(r,th,y)=>0.0018*Math.Sin(7*th+r*200)*(r/0.1));
    Func<double,double> H=r=>0.0525-0.0085*Math.Pow(r/0.0985,2);
    for(int k=0;k<70;k++){ double a=s.Rnd(0,2*PI), r=Math.Sqrt(s.Rnd(0.15,1))*0.092; double sz=s.Rnd(0.003,0.0055); s.Box(cristal,sz,sz*0.8,sz,new Xf().R(s.Rnd(0,3),s.Rnd(0,3),s.Rnd(0,3)).T(r*Math.Cos(a),H(r)+sz*0.25,r*Math.Sin(a)),0); }
    double sy=0.046; var sx=new Xf().S(0.95,0.8,0.62).R(0,0.35,0).T(0,sy,0);
    Func<double,double,double> rm=(th,r)=>1+0.07*Math.Sin(3*th+0.5)+0.05*Math.Sin(7*th+1.3)+0.025*Math.Sin(17*th);
    Func<double,double,double,double> yo=(r,th,y)=>r>0.04?0.005*Math.Sin(9*th)*((r-0.04)/0.012):0;
    s.Lathe(concha,A(0,0.02,0.035,0.045,0.05,0.052),A(0,0.002,0.008,0.016,0.024,0.03),128,sx,0,3,0.02,rm,yo);
    s.Lathe(nacar,A(0.052,0.0505,0.045,0.035,0.02,0),A(0.03,0.029,0.024,0.016,0.011,0.009),128,sx,1,0.11,0,rm,yo);
    var mx=new Xf().S(0.95,0.8,0.62).R(0,0.35,0).T(0,sy+0.0085,0);
    s.Lathe(ostra,A(0,0.026,0.031,0.032,0.029,0.017,0),A(0,0,0.002,0.005,0.008,0.01,0.011),96,mx,1,0.07,0,(th,r)=>1+0.04*Math.Sin(22*th)+0.05*Math.Sin(3*th+1));
    double top=sy+0.0085+0.011*0.8;
    double[,] pr={{-0.006,0.004},{-0.009,-0.001},{-0.003,0.0005},{-0.012,0.005},{-0.004,-0.004},{-0.008,0.008},{0.0,0.004},{-0.013,0.0},{-0.002,0.008}};
    for(int k=0;k<pr.GetLength(0);k++) s.Ellipsoid(tucupi,pr[k,0],top+0.0022,pr[k,1],0.0026,0.0024,0.0026,0,0,0,16,1,0.01);
    for(int k=0;k<7;k++) Dot(s,oleo,s.Rnd(-0.016,0.016),top-0.0005,s.Rnd(-0.008,0.008),s.Rnd(0.0012,0.0022));
    s.Ellipsoid(folha,0.017,top+0.001,-0.001,0.009,0.0009,0.006,0.2,0.6,0.15,16,1,0.018);
    s.Ellipsoid(folha,0.009,top+0.0015,-0.009,0.008,0.0009,0.005,-0.2,2.0,0.15,16,1,0.016);
    s.Ellipsoid(flor,0.012,top+0.0055,-0.004,0.0045,0.005,0.0045,0,0,0,14,1,0.01,(th,r)=>1+0.08*Math.Sin(12*th));
    s.Ellipsoid(floC,0.012,top+0.01,-0.004,0.0016,0.0012,0.0016,0,0,0,8,1,0.01);
    return s.Write(Out(dir,"i-ostra.glb"),"I Ostra Tucupi Jambu");
  }

  // ================= II · PIRARUCU =================
  public static string Pirarucu(string dir){
    var s=new Scene(102);
    var tSlate=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,4,5,511); double layer=Nz.V(u*3,v*60,3,60,512); double g=0.19+0.06*n+0.05*layer; return new[]{g,g*1.03,g*1.08,layer*0.6+n*0.4}; },4);
    var tPir=s.Tex(512,(u,v)=>{ double e=Math.Min(Math.Min(u,1-u),Math.Min(v,1-v))*2; double n=Nz.Fbm(u,v,6,3,520); double ch=Fr(u*5+Math.Abs(v-0.5)*1.6+n*0.2);
      var c=Nz.Mix(Nz.C(0.98,0.84,0.76),Nz.C(0.94,0.72,0.64),n); if(ch<0.1) c=Nz.Mix(c,Nz.C(1,0.95,0.92),0.7); c=Nz.Mix(c,Nz.C(0.82,0.5,0.4),Nz.Ss(0.12,0.0,e)*0.6); return C4(c,ch<0.1?0.6:0.3); },1.5);
    var tLeaf=LeafTex(s);
    var ardosia=s.M("ardosia",1,1,1,0.72,0,tSlate,1.2);
    var coco=s.M("leite-de-coco",0.97,0.96,0.92,0.18,0);
    var peixe=s.M("pirarucu-curado",1,1,1,0.3,0,tPir,0.5);
    var caju1=s.M("caju-amarelo",0.98,0.74,0.2,0.3,0);
    var caju2=s.M("caju-vermelho",0.86,0.26,0.12,0.3,0);
    var baru1=s.M("baru",0.6,0.42,0.24,0.8,0); var baru2=s.M("baru-tostado",0.42,0.27,0.14,0.8,0);
    var oleo=s.M("oleo-de-ervas",0.3,0.55,0.12,0.04,0);
    var broto=s.M("broto",0.42,0.72,0.3,0.45,0,tLeaf,0.6);
    var shiso=s.M("shiso-roxo",0.5,0.2,0.42,0.45,0,tLeaf,0.6);
    var talo=s.M("talo",0.75,0.85,0.6,0.5,0);
    s.Box(ardosia,0.32,0.012,0.2,new Xf().T(0,0.006,0),0.32);
    double T=0.012;
    Func<double,double> pz=t=>0.035*Math.Sin(t*PI*1.2)-0.005;
    var path=new List<double[]>(); for(int i=0;i<60;i++){ double t=i/59.0; path.Add(new[]{-0.12+0.19*t,T,pz(t)}); }
    s.Smear(coco,path,t=>0.016*Math.Pow(Math.Sin(PI*t),0.6)+0.0015,t=>0.003*Math.Pow(Math.Sin(PI*t),0.5)+0.0004,14,0.2);
    for(int k=0;k<5;k++){ double x=-0.085+k*0.028; double t=(x+0.12)/0.19; s.Box(peixe,0.034,0.0045,0.05,new Xf().R(0,0.35+s.Rnd(-0.1,0.1),-0.1).T(x,T+0.0042+k*0.0012,pz(t)),0); }
    for(int k=0;k<10;k++){ double x=-0.085+k*0.013+s.Rnd(-0.003,0.003); double sz=s.Rnd(0.007,0.01); s.Box(k%2==0?caju1:caju2,sz,sz,sz,new Xf().R(s.Rnd(-0.2,0.2),s.Rnd(0,2),s.Rnd(-0.2,0.2)).T(x,T+sz/2,-0.035+s.Rnd(-0.006,0.006)),0); }
    for(int k=0;k<70;k++){ double x=s.Rnd(-0.09,0.05); s.Ellipsoid(k%3==0?baru2:baru1,x,T+0.0012,-0.062+s.Rnd(-0.006,0.006),s.Rnd(0.0015,0.003),s.Rnd(0.0012,0.002),s.Rnd(0.0015,0.003),s.Rnd(0,1),s.Rnd(0,6),0,8,1,0.01); }
    double[] dr={0.0045,0.0038,0.003,0.0024,0.0018,0.0013};
    for(int k=0;k<dr.Length;k++) Dot(s,oleo,0.09+k*0.01,T,-0.01-k*0.002,dr[k]);
    for(int k=0;k<6;k++){ double x=-0.08+k*0.026; double t=(x+0.12)/0.19; Broto(s,k%3==2?shiso:broto,talo,x+0.004,T+0.008+k*0.0012,pz(t)+0.004,0.012,s.Rnd(0,6)); }
    return s.Write(Out(dir,"ii-pirarucu.glb"),"II Pirarucu Caju Baru");
  }

  // ================= III · VIEIRA =================
  public static string Vieira(string dir){
    var s=new Scene(103);
    var tFiber=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,4,3,601); double l=0.5+0.5*Math.Sin(u*2*PI*40+n*4); var c=Nz.Mix(Nz.C(0.99,0.96,0.91),Nz.C(0.93,0.88,0.81),l*0.6+n*0.4); return C4(c,l); },1.5);
    var tSear=s.Tex(512,(u,v)=>{ double px=(u-0.5)*2,pz=(v-0.5)*2; double d=Math.Sqrt(px*px+pz*pz)/0.95; double n=Nz.Fbm(u,v,6,4,602);
      var c=Nz.Mix(Nz.C(0.6,0.34,0.13),Nz.C(0.86,0.63,0.35),Nz.Ss(0.2,0.95,d)+(n-0.5)*0.5); c=Nz.Mix(c,Nz.C(0.97,0.92,0.84),Nz.Ss(0.92,1.0,d)); return C4(c,n); },3);
    var tPure=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,4,4,603); double sw=0.5+0.5*Math.Sin((u*1.5+n)*40); var c=Nz.Mix(Nz.C(0.99,0.89,0.6),Nz.C(0.95,0.8,0.48),n); return C4(c,sw*0.5+n*0.5); },2);
    var tLeaf=LeafTex(s);
    var porc=s.M("porcelana",0.97,0.965,0.95,0.16,0);
    var pure=s.M("pure-mandioquinha",1,1,1,0.3,0,tPure,0.6);
    var vieira=s.M("vieira",1,1,1,0.35,0,tFiber,0.5);
    var sear=s.M("vieira-selada",1,1,1,0.32,0,tSear,1.2);
    var tap=s.M("caviar-tapioca",0.05,0.05,0.06,0.06,0);
    var oleo=s.M("oleo-de-ervas",0.3,0.55,0.12,0.04,0);
    var broto=s.M("broto",0.42,0.72,0.3,0.45,0,tLeaf,0.6);
    var talo=s.M("talo",0.75,0.85,0.6,0.5,0);
    var pv=s.M("petala-violeta",0.56,0.32,0.78,0.45,0); var py=s.M("petala-amarela",0.99,0.82,0.22,0.45,0); var pb=s.M("petala-branca",0.98,0.97,0.95,0.45,0); var po=s.M("petala-laranja",0.99,0.5,0.15,0.45,0);
    var cen=s.M("miolo",0.95,0.7,0.15,0.6,0);
    PratoAba(s,porc);
    double F=0.0145;
    var arc=Arco(0,0,0.055,3.5,5.95,F,70);
    s.Smear(pure,arc,t=>0.019*Math.Pow(Math.Sin(PI*t),0.6)+0.002,t=>0.0065*Math.Pow(Math.Sin(PI*t),0.5)+0.0006,16,0.2);
    double[] ang={4.1,4.71,5.32};
    foreach(var a in ang){
      double x=0.055*Math.Cos(a), z=0.055*Math.Sin(a); var X=new Xf().T(x,F+0.004,z);
      s.Lathe(vieira,A(0,0.019,0.02,0.0205,0.02),A(0,0,0.002,0.016,0.018),64,X,0,1,0.02);
      s.Lathe(sear,A(0.02,0.012,0),A(0.018,0.0188,0.019),64,X,1,0.042,0);
      for(int k=0;k<10;k++){ double aa=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*0.0075; s.Ellipsoid(tap,x+rr*Math.Cos(aa),F+0.004+0.019+0.0024+(rr<0.004?0.002:0),z+rr*Math.Sin(aa),0.0026,0.0025,0.0026,0,0,0,14,1,0.01); }
      Broto(s,broto,talo,x+0.008,F+0.004+0.019,z-0.004,0.011,s.Rnd(0,6));
    }
    Flor(s,pv,cen,0.0,F,0.025,0.008,0.3); Flor(s,py,cen,-0.035,F,0.012,0.0065,1.1); Flor(s,pb,cen,0.04,F,0.015,0.007,2.0); Flor(s,po,cen,0.018,F,0.05,0.0055,0.7); Flor(s,pv,cen,-0.06,F+0.006,-0.03,0.0055,2.4);
    double[] dr={0.0042,0.0036,0.003,0.0025,0.002,0.0016,0.0012};
    for(int k=0;k<dr.Length;k++){ double a=0.6+k*0.22; Dot(s,oleo,0.075*Math.Cos(a),F,0.075*Math.Sin(a),dr[k]); }
    return s.Write(Out(dir,"iii-vieira.glb"),"III Vieira Mandioquinha Tapioca");
  }

  // ================= IV · ROBALO =================
  public static string Robalo(string dir){
    var s=new Scene(104);
    var tSpk=SpeckleTex(s);
    var tSkin=s.Tex(512,(u,v)=>{ double c0=Nz.Cell(u,v,18,604); double n=Nz.Fbm(u,v,6,4,605), b=Nz.Fbm(u,v,10,3,606); var c=Nz.Mix(Nz.C(0.84,0.74,0.56),Nz.C(0.56,0.43,0.28),n); c=Nz.Mix(c,Nz.C(0.3,0.19,0.1),Nz.Ss(0.55,0.7,b)*0.8); c=Nz.Mix(c,Nz.C(0.92,0.88,0.8),Nz.Ss(0.32,0.45,c0)*0.25); return C4(c,c0*0.6+b*0.4); },5);
    var tFlesh=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,4,3,607); double fl=Math.Abs(Math.Sin(u*2*PI*12+n*3)); var c=Nz.Mix(Nz.C(0.99,0.97,0.93),Nz.C(0.88,0.84,0.78),Math.Pow(1-fl,6)); return C4(c,fl); },2);
    var tRad=s.Tex(256,(u,v)=>{ double px=(u-0.5)*2,pz=(v-0.5)*2; double d=Math.Sqrt(px*px+pz*pz)/0.92; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,8,3,621); var c=Nz.Mix(Nz.C(0.98,0.96,0.95),Nz.C(0.96,0.86,0.92),Nz.Ss(0.5,0.85,d)+0.15*Math.Sin(ang*14)*n); if(d>0.9) c=Nz.C(0.76,0.12,0.38); return C4(c,n*0.4); },1);
    var tAsp=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,4,3,622); double node=Nz.Ss(0.9,0.97,Fr(v)); var c=Nz.Mix(Nz.C(0.5,0.68,0.27),Nz.C(0.34,0.52,0.18),n); c=Nz.Mix(c,Nz.C(0.6,0.5,0.4),node*0.5); return C4(c,n+node*0.4); },2);
    var tLeaf=LeafTex(s);
    var prato=s.M("prato-celadon",0.78,0.86,0.8,0.3,0,tSpk,0.4);
    var molho=s.M("beurre-blanc-tucupi",0.97,0.83,0.42,0.07,0);
    var oleo=s.M("oleo-de-jambu",0.3,0.55,0.12,0.04,0);
    var pele=s.M("pele-crocante",1,1,1,0.35,0,tSkin,1.4);
    var carne=s.M("robalo",1,1,1,0.4,0,tFlesh,0.6);
    var asp=s.M("aspargo",1,1,1,0.4,0,tAsp,0.6);
    var rab=s.M("rabanete",1,1,1,0.3,0,tRad,0.3);
    var broto=s.M("broto",0.42,0.72,0.3,0.45,0,tLeaf,0.6);
    var talo=s.M("talo",0.75,0.85,0.6,0.5,0);
    s.Lathe(prato,A(0,0.07,0.073,0.11,0.128,0.13,0.127,0.11,0.07,0),A(0,0,0.003,0.012,0.03,0.034,0.034,0.022,0.012,0.012),160,new Xf(),1,0.14,0);
    s.Lathe(molho,A(0.086,0.06,0.03,0),A(0.0122,0.0135,0.014,0.014),96,new Xf(),1,0.2,0,Wob(s,0.03));
    for(int k=0;k<14;k++){ double a=s.Rnd(0,2*PI), r=s.Rnd(0.05,0.08); Dot(s,oleo,r*Math.Cos(a),0.0138,r*Math.Sin(a),s.Rnd(0.0015,0.0035)); }
    var fx=new Xf().S(1.9,1,1).R(0,0.25,0).T(-0.005,0.014,0.0);
    s.Lathe(carne,A(0,0.03,0.0335,0.034,0.032),A(0,0,0.004,0.014,0.019),96,fx,0,1,0.02);
    s.Lathe(pele,A(0.032,0.025,0.012,0),A(0.019,0.0225,0.0238,0.024),96,fx,1,0.07,0);
    for(int k=0;k<3;k++){ double z=0.062+k*0.011; var pth=Line(new[]{-0.045,0.0185,z+0.004},new[]{0.06,0.0185,z-0.006},12); s.Tube(asp,pth,t=>t>0.82?0.0045+0.0016*Math.Sin((t-0.82)/0.18*PI):0.0045,12,1,0.02,true); }
    double[,] rs={{0.045,-0.05,0.3},{-0.05,-0.045,1.2},{0.068,-0.018,2.0},{-0.068,-0.01,0.6}};
    for(int k=0;k<rs.GetLength(0);k++) s.Lathe(rab,A(0,0.011,0.0115,0.011,0),A(0,0,0.001,0.002,0.002),32,new Xf().R(s.Rnd(-0.15,0.15),rs[k,2],0).T(rs[k,0],0.0138,rs[k,1]),1,0.024,0);
    for(int k=0;k<4;k++) Broto(s,broto,talo,-0.02+k*0.012,0.014+0.0238,s.Rnd(-0.008,0.008),0.012,s.Rnd(0,6));
    return s.Write(Out(dir,"iv-robalo.glb"),"IV Robalo Tucupi");
  }

  // ================= V · WAGYU =================
  public static string Wagyu(string dir){
    var s=new Scene(105);
    var tSpk=SpeckleTex(s);
    var tCrust=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,8,4,608), f=Nz.Fbm(u,v,48,2,609); var c=Nz.Mix(Nz.C(0.44,0.23,0.1),Nz.C(0.17,0.085,0.045),n*0.6+f*0.4); return C4(c,f*0.6+n*0.4); },6);
    var tIn=s.Tex(512,(u,v)=>{ double vv=v/0.89; double e=Math.Min(1-u,Math.Min(vv,1-vv)); double n=Nz.Fbm(u,v,6,4,610); double e2=e+(n-0.5)*0.05; double[] c;
      if(e2<0.04) c=Nz.Mix(Nz.C(0.2,0.1,0.05),Nz.C(0.32,0.16,0.08),n); else c=Nz.Mix(Nz.C(0.56,0.36,0.28),Nz.Mix(Nz.C(0.88,0.42,0.44),Nz.C(0.72,0.25,0.28),n),Nz.Ss(0.05,0.2,e2));
      double mb=Nz.Fbm(u,v,12,4,611); double veins=Math.Abs(mb-0.5); if(veins<0.025 && e2>0.08) c=Nz.Mix(c,Nz.C(0.97,0.9,0.86),0.7);
      if(Nz.Cell(u,v,30,612)<0.07 && e2>0.1) c=Nz.Mix(c,Nz.C(0.98,0.92,0.88),0.55); return C4(c,n*0.5+(veins<0.025?0.3:0)); },1.5);
    var tCar=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,4,3,613); double ring=Math.Pow(Math.Abs(Math.Sin(v*PI*14+n*2)),20); var c=Nz.Mix(Nz.C(0.98,0.52,0.14),Nz.C(0.85,0.36,0.08),n); c=Nz.Mix(c,Nz.C(0.7,0.3,0.06),ring*0.6); c=Nz.Mix(c,Nz.C(0.55,0.25,0.07),Nz.Ss(0.6,0.75,Nz.Fbm(u,v,8,3,614))*0.6); return C4(c,ring*0.5+n*0.5); },2);
    var tFry=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,8,3,321), sp=Nz.Fbm(u,v,32,2,322); var c=Nz.Mix(Nz.C(0.99,0.84,0.5),Nz.C(0.88,0.6,0.26),n); c=Nz.Mix(c,Nz.C(0.62,0.38,0.16),Nz.Ss(0.6,0.74,sp)*0.7); return C4(c,n); },1.5);
    var tLeaf=LeafTex(s);
    var prato=s.M("coupe-gres-preto",0.24,0.23,0.22,0.78,0,tSpk,0.5);
    var jus=s.M("jus-de-rapadura",0.26,0.09,0.035,0.04,0);
    var crosta=s.M("wagyu-crosta",1,1,1,0.55,0,tCrust,1.4);
    var miolo=s.M("wagyu-corte",1,1,1,0.38,0,tIn,0.5);
    var sal=s.M("flor-de-sal",0.99,0.99,0.98,0.2,0);
    var cen=s.M("cenoura",1,1,1,0.28,0,tCar,0.6);
    var rama=s.M("rama",0.32,0.58,0.2,0.5,0);
    var mand=s.M("mandioca-confitada",1,1,1,0.45,0,tFry,0.8);
    var broto=s.M("broto",0.42,0.72,0.3,0.45,0,tLeaf,0.6);
    var talo=s.M("talo",0.75,0.85,0.6,0.5,0);
    Coupe(s,prato,1.0);
    double F=0.012;
    s.Lathe(jus,A(0.046,0.03,0),A(F+0.0002,F+0.0009,F+0.001),96,new Xf().T(0.005,0,0.005),1,0.1,0,Wob(s,0.06));
    var pr=A(0,0.03,0.032,0.033,0.032,0.03,0); var py=A(0,0,0.003,0.015,0.027,0.03,0.03);
    s.Lathe(crosta,pr,py,48,new Xf().R(0,PI,0).T(-0.015,F+0.0009,-0.008),0,3,0.03,null,null,0,PI,miolo,0.034);
    s.Lathe(crosta,pr,py,48,new Xf().R(-PI/2,0.5,0).T(0.03,F+0.0009+0.033,0.03),0,3,0.03,null,null,PI,PI,miolo,0.034);
    for(int k=0;k<9;k++){ double lx=s.Rnd(-0.022,0.022), lz=s.Rnd(-0.026,-0.004); double x3=lx*Math.Cos(0.5)+lz*Math.Sin(0.5), z3=-lx*Math.Sin(0.5)+lz*Math.Cos(0.5); s.Box(sal,0.0028,0.0012,0.0024,new Xf().R(s.Rnd(-0.3,0.3),s.Rnd(0,3),s.Rnd(-0.3,0.3)).T(0.03+x3,F+0.0009+0.0335,0.03+z3),0); }
    var cpr=A(0,0.006,0.0072,0.0066,0.0052,0.0034,0.0014,0); var cpy=A(0,0,0.005,0.02,0.035,0.05,0.058,0.06);
    for(int k=0;k<3;k++){ double bx=-0.078+k*0.005, bz=0.045+k*0.015, ry=-0.15+k*0.12;
      s.Lathe(cen,cpr,cpy,32,new Xf().R(0,ry,-PI/2).T(bx,F+0.0072,bz),0,1,0.06);
      for(int j=0;j<3;j++){ double a=PI+ry+(j-1)*0.35; var p0=new[]{bx,F+0.0075,bz}; var p1=new[]{bx+Math.Cos(a)*0.02,F+0.012+j*0.002,bz-Math.Sin(a)*0.02}; s.Tube(rama,Line(p0,p1,4),t=>0.0011-0.0005*t,6,1,0.02,true); } }
    s.Box(mand,0.045,0.012,0.012,new Xf().R(0,0.3,0).T(0.072,F+0.0066,-0.04),0.03);
    s.Box(mand,0.045,0.012,0.012,new Xf().R(0,0.3,0).T(0.076,F+0.0066,-0.027),0.03);
    s.Box(mand,0.045,0.012,0.012,new Xf().R(0,0.3+PI/2,0).T(0.074,F+0.0186,-0.034),0.03);
    for(int k=0;k<3;k++) Broto(s,broto,talo,-0.02+k*0.006,F+0.0009+0.03,-0.02-k*0.004,0.013,s.Rnd(0,6));
    return s.Write(Out(dir,"v-wagyu.glb"),"V Wagyu Rapadura Mandioca");
  }

  // ================= VI · CAMBUCI =================
  public static string Cambuci(string dir){
    var s=new Scene(106);
    var tSpk=SpeckleTex(s);
    var tSor=s.Tex(512,(u,v)=>{ double n=Nz.Fbm(u,v,8,4,615), sp=Nz.Cell(u,v,50,616); var c=Nz.Mix(Nz.C(0.95,0.96,0.74),Nz.C(0.86,0.9,0.58),n); if(sp<0.06) c=Nz.Mix(c,Nz.C(1,1,0.95),0.7); return C4(c,n*0.7+(sp<0.06?0.3:0)); },3);
    var tMer=s.Tex(256,(u,v)=>{ double n=Nz.Fbm(u,v,8,3,617); double toast=Nz.Ss(0.55,0.95,v+(n-0.5)*0.3); var c=Nz.Mix(Nz.C(0.99,0.97,0.93),Nz.C(0.72,0.45,0.2),toast*0.85); return C4(c,n); },1);
    var tLeaf=LeafTex(s);
    var prato=s.M("coupe-gres-preto",0.24,0.23,0.22,0.78,0,tSpk,0.5);
    var sorbet=s.M("sorbet-cambuci",1,1,1,0.5,0,tSor,0.8);
    var mer=s.M("merengue",1,1,1,0.55,0,tMer,0.4);
    var c1=s.M("castanha",0.84,0.68,0.44,0.8,0); var c2=s.M("castanha-tostada",0.66,0.48,0.28,0.8,0);
    var gel=s.M("gel-cambuci",0.86,0.88,0.32,0.05,0);
    var hort=s.M("hortela",0.38,0.72,0.3,0.45,0,tLeaf,0.6);
    var talo=s.M("talo",0.75,0.85,0.6,0.5,0);
    Coupe(s,prato,0.72);
    double F=0.012;
    for(int k=0;k<80;k++){ double t=s.Rnd(0,1); double x=-0.048+0.096*t, z=0.018-0.036*t+s.Rnd(-0.009,0.009); s.Ellipsoid(k%3==0?c2:c1,x,F+0.0015,z,s.Rnd(0.0018,0.0035),s.Rnd(0.0014,0.0025),s.Rnd(0.0018,0.0035),s.Rnd(0,1),s.Rnd(0,6),0,8,1,0.01); }
    s.Ellipsoid(sorbet,0.0,F+0.0175,0.0,0.032,0.0145,0.0175,0,0.32,0,40,1,0.07,(th,r)=>1+0.05*Math.Cos(2*th)+0.02*Math.Sin(5*th));
    double[,] mp={{-0.052,-0.028,1.0},{0.05,0.03,0.85},{-0.02,0.046,0.75},{0.034,-0.044,1.05},{0.062,-0.008,0.7}};
    for(int k=0;k<mp.GetLength(0);k++){ double sc=mp[k,2]; s.Lathe(mer,A(0,0.009*sc,0.0095*sc,0.008*sc,0.005*sc,0.002*sc,0),A(0,0,0.003*sc,0.008*sc,0.013*sc,0.018*sc,0.021*sc),40,new Xf().R(0,s.Rnd(0,6),0).T(mp[k,0],F,mp[k,1]),0,1,0.03*sc,(th,r)=>1+0.12*Math.Cos(8*th)); }
    double[,] gp={{-0.035,0.03,0.0035},{-0.045,0.04,0.0025},{0.04,-0.02,0.003},{0.02,0.04,0.0022},{-0.06,0.0,0.002},{0.045,0.015,0.0018}};
    for(int k=0;k<gp.GetLength(0);k++) Dot(s,gel,gp[k,0],F,gp[k,1],gp[k,2]);
    for(int k=0;k<3;k++) Broto(s,hort,talo,-0.006+k*0.006,F+0.03,-0.003+k*0.002,0.01,s.Rnd(0,6));
    return s.Write(Out(dir,"vi-cambuci.glb"),"VI Cambuci Merengue");
  }

  // ================= VII · CACAU =================
  public static string Cacau(string dir){
    var s=new Scene(107);
    var tCrumb=CrumbTex(s,Nz.C(0.38,0.21,0.12),Nz.C(0.2,0.1,0.06),618);
    var porc=s.M("porcelana",0.97,0.965,0.95,0.16,0);
    var sable=s.M("sable-de-cacau",1,1,1,0.85,0,tCrumb,1.4);
    var choc=s.M("domo-chocolate-70",0.2,0.095,0.055,0.09,0);
    var ouro=s.M("ouro-23k",1.0,0.8,0.42,0.28,1.0); ouro.Double=true;
    var cupu=s.M("creme-de-cupuacu",0.97,0.91,0.75,0.25,0);
    var coulis=s.M("coulis-de-framboesa",0.56,0.05,0.12,0.06,0);
    var nibs=s.M("nibs-de-cacau",0.27,0.14,0.08,0.7,0);
    var tuile=s.M("tuile-de-chocolate",0.16,0.08,0.045,0.25,0);
    PratoAba(s,porc);
    double F=0.0145, b=F+0.006, R=0.035;
    s.Lathe(sable,A(0,0.037,0.038,0.037,0),A(F,F,F+0.003,F+0.006,F+0.006),96,new Xf(),1,0.08,0);
    int hk=24; var dp=new double[hk+1]; var dy=new double[hk+1]; for(int k=0;k<=hk;k++){ double ph=(PI/2)*k/hk; dp[k]=R*Math.Cos(ph); dy[k]=b+R*Math.Sin(ph); } dp[hk]=0;
    s.Lathe(choc,dp,dy,128,new Xf(),1,0.08,0);
    for(int k=0;k<8;k++){ double a=s.Rnd(0,2*PI), el=s.Rnd(1.05,1.5); double nx=Math.Cos(el)*Math.Cos(a), ny=Math.Sin(el), nz=Math.Cos(el)*Math.Sin(a);
      double p1=s.Rnd(0,6),p2=s.Rnd(0,6); double sz=s.Rnd(0.006,0.01);
      s.Lathe(ouro,A(sz,sz*0.6,0),A(0,0,0),14,new Xf().R(-nz*1.1,s.Rnd(0,6),nx*1.1).T(nx*(R+0.0006),b+ny*(R+0.0006),nz*(R+0.0006)),1,0.02,0,(th,r)=>1+0.35*Math.Sin(3*th+p1)+0.2*Math.Sin(5*th+p2),(r,th,y)=>0.0012*Math.Sin(4*th+r*900)); }
    var arc=Arco(0,0,0.07,0.35,2.2,F,60);
    s.Smear(cupu,arc,t=>0.009*Math.Pow(Math.Sin(PI*t),0.6)+0.0015,t=>0.003*Math.Pow(Math.Sin(PI*t),0.5)+0.0004,14,0.2);
    double[] dr={0.0055,0.0045,0.0036,0.0028,0.002,0.0014};
    for(int k=0;k<dr.Length;k++){ double a=2.55+k*0.17; Dot(s,coulis,0.08*Math.Cos(a),F,0.08*Math.Sin(a),dr[k]); }
    for(int k=0;k<22;k++){ double a=s.Rnd(0,2*PI), r=s.Rnd(0.04,0.06); double sz=s.Rnd(0.0025,0.004); s.Box(nibs,sz,sz*0.6,sz*0.8,new Xf().R(s.Rnd(-0.3,0.3),s.Rnd(0,3),s.Rnd(-0.3,0.3)).T(r*Math.Cos(a),F+sz*0.3,r*Math.Sin(a)),0); }
    s.Box(tuile,0.085,0.0015,0.013,new Xf().R(0,-0.5,0.42).T(0.045,b+0.02,-0.03),0);
    return s.Write(Out(dir,"vii-cacau.glb"),"VII Cacau Cupuacu Ouro");
  }
}
}
