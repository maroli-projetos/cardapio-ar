namespace Cardapio2 {

// Ficha de montagem de um hambúrguer (camadas de baixo para cima)
public class Hb {
  public string Id, Nome;
  public string Pao = "macio";      // macio | brioche
  public int Carnes = 1;
  public string Carne = "bovino";   // bovino | costela | cordeiro | frango | frango-crispy | soja | smash
  public string Queijo = "";        // mucarela | cheddar | cheddar-creme | gorgonzola
  public bool QueijoDobro, Bacon, BaconDobro, BaconCaram, CebCaram, CebChapeada, Alface, Tomate, Picles, Rucula,
              CebCrispy, Aneis, Ovo, Linguica, MucCrispy, CebRoxa, Farofa, Kids;
  public string Molho = "";         // defumada | bbq | verde | mostarda | casa | pimenta | bacon
}

class Kit {
  public Scene s; Dictionary<string,Mat> c = new Dictionary<string,Mat>();
  public Kit(Scene sc){ s = sc; }
  public Mat Get(string k, Func<Mat> mk){ Mat m; if(!c.TryGetValue(k, out m)){ m = mk(); c[k] = m; } return m; }
}

public static class Lincoln {
  const double PI = Math.PI;
  static double[] A(params double[] a){ return a; }
  static double Cl(double x){ return Math.Max(0, Math.Min(1, x)); }
  static double Fr(double x){ return x - Math.Floor(x); }
  static double[] C4(double[] c, double h){ return new[]{ c[0], c[1], c[2], h }; }
  static List<double[]> Line(double[] a, double[] b, int n){ var l = new List<double[]>(); for(int i=0;i<n;i++){ double t=(double)i/(n-1); l.Add(new[]{a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t}); } return l; }
  static Func<double,double,double> Wob(Scene s, double amt){ double p1=s.Rnd(0,6),p2=s.Rnd(0,6),p3=s.Rnd(0,6); return (th,r)=>1+amt*(Math.Sin(3*th+p1)*0.5+Math.Sin(5*th+p2)*0.3+Math.Sin(11*th+p3)*0.2); }
  static int Seed(string id){ int h = 17; foreach(char ch in id) h = h*31 + ch; return Math.Abs(h % 100000); }
  static string Out(string dir, string id){ return System.IO.Path.Combine(dir, id + ".glb"); }

  // ---------------- materiais ----------------
  static Mat Plain(Kit K, string n, double r, double g, double b, double rough){ return K.Get(n, () => K.s.M(n, r, g, b, rough, 0)); }

  static Mat Wood(Kit K){ return K.Get("tabua", () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double g = v*20 + Nz.Fbm(u,v,3,4,1)*5; double ring = Math.Pow(0.5+0.5*Math.Sin(g*2*PI),3);
    double grain = Nz.V(u*4,v*160,4,160,5); double fine = Nz.Fbm(u,v,32,3,3);
    double tt = Cl(0.45*ring+0.4*grain+0.15*fine);
    var c = Nz.Mix(Nz.C(0.62,0.43,0.26), Nz.C(0.34,0.2,0.1), tt);
    return C4(c, 0.5*ring+0.5*grain); }, 2.5); return s.M("tabua",1,1,1,0.7,0,t,1); }); }

  static Mat Bun(Kit K, bool brioche){ string n = brioche ? "pao-brioche" : "pao"; return K.Get(n, () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2; double n1=Nz.Fbm(u,v,6,4,11); double f2=Nz.Fbm(u,v,64,2,12);
    double toast = 1 - Nz.Ss(0.35, 0.95, d);
    var lo = brioche ? Nz.C(0.86,0.54,0.24) : Nz.C(0.9,0.64,0.34);
    var hi = brioche ? Nz.C(0.42,0.18,0.05) : Nz.C(0.5,0.25,0.08);
    var c = Nz.Mix(lo, hi, toast*0.95 + (n1-0.5)*0.5); double k = 0.93 + 0.07*f2;
    return new[]{c[0]*k,c[1]*k,c[2]*k,n1*0.4+f2*0.6}; }, 2.0); return s.M(n,1,1,1,brioche?0.26:0.34,0,t,0.7); }); }

  static Mat Meat(Kit K, string tipo){ return K.Get("carne-"+tipo, () => { var s = K.s;
    double[] a, b2, crust; double grill = 0, bump = 8;
    switch(tipo){
      case "costela": a=Nz.C(0.42,0.22,0.12); b2=Nz.C(0.17,0.08,0.045); crust=Nz.C(0.07,0.04,0.03); break;
      case "cordeiro": a=Nz.C(0.38,0.22,0.15); b2=Nz.C(0.16,0.09,0.06); crust=Nz.C(0.07,0.045,0.035); break;
      case "frango": a=Nz.C(0.88,0.68,0.42); b2=Nz.C(0.68,0.45,0.22); crust=Nz.C(0.3,0.17,0.07); grill=1; bump=4; break;
      case "soja": a=Nz.C(0.5,0.34,0.2); b2=Nz.C(0.3,0.19,0.1); crust=Nz.C(0.16,0.1,0.05); bump=6; break;
      case "smash": a=Nz.C(0.36,0.18,0.09); b2=Nz.C(0.15,0.07,0.035); crust=Nz.C(0.06,0.035,0.02); bump=10; break;
      default: a=Nz.C(0.46,0.25,0.13); b2=Nz.C(0.2,0.09,0.05); crust=Nz.C(0.07,0.045,0.035); break;
    }
    var t = s.Tex(512, (u,v) => { double n1=Nz.Fbm(u,v,8,5,21), n2=Nz.Fbm(u,v,40,3,22);
      var c = Nz.Mix(a, b2, n1); c = Nz.Mix(c, crust, Nz.Ss(0.56,0.7,n2));
      double h = n2*0.7+n1*0.3;
      if(grill > 0 && Fr((u+v)*7) < 0.11){ c = Nz.Mix(c, Nz.C(0.22,0.12,0.05), 0.85); h -= 0.3; }
      if(tipo=="soja" && Nz.Cell(u,v,60,23) < 0.12){ c = Nz.Mix(c, Nz.C(0.72,0.6,0.4), 0.6); }
      return C4(c, h); }, bump);
    return s.M("carne-"+tipo,1,1,1,tipo=="frango"?0.55:0.72,0,t,1.2); }); }

  static Mat Breaded(Kit K, string n, double tone, int seed){ return K.Get(n, () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double n1=Nz.Fbm(u,v,10,4,seed); double cr=Nz.Cell(u,v,34,seed+1); double cr2=Nz.Cell(u,v,70,seed+2);
    var c = Nz.Mix(Nz.C(0.93*tone,0.68*tone,0.32*tone), Nz.C(0.62*tone,0.36*tone,0.12*tone), n1*0.8+(cr<0.18?0.35:0));
    if(cr2 < 0.1) c = Nz.Mix(c, Nz.C(0.98,0.86,0.55), 0.4);
    return C4(c, 1-cr*0.8 - cr2*0.4); }, 5); return s.M(n,1,1,1,0.62,0,t,1.4); }); }

  static Mat BaconM(Kit K, bool caram){ string n = caram ? "bacon-caramelizado" : "bacon"; return K.Get(n, () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double n1=Nz.Fbm(u,v,6,4,41), n2=Nz.Fbm(u,v,24,3,42);
    double band = 0.5+0.5*Math.Sin(v*2*PI*9 + n1*5);
    var meat = caram ? Nz.C(0.42,0.1,0.04) : Nz.C(0.56,0.15,0.08);
    var fat = caram ? Nz.C(0.78,0.48,0.22) : Nz.C(0.9,0.72,0.52);
    var c = Nz.Mix(meat, fat, Nz.Ss(0.55,0.85,band));
    c = Nz.Mix(c, Nz.C(0.22,0.07,0.03), Nz.Ss(0.6,0.8,n2)*0.6);
    return C4(c, band*0.5+n2*0.5); }, 4); return s.M(n,1,1,1,caram?0.22:0.45,0,t,1); }); }

  static Mat Lettuce(Kit K){ return K.Get("alface", () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.95; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,10,4,311);
    double vein=Math.Pow(Math.Abs(Math.Cos(ang*6+n*3)),60);
    var c=Nz.Mix(Nz.C(0.8,0.86,0.55),Nz.C(0.38,0.6,0.2),Nz.Ss(0.05,0.95,d)+(n-0.5)*0.4); c=Nz.Mix(c,Nz.C(0.88,0.92,0.7),vein*0.45);
    return C4(c,vein*0.6+n*0.4); }, 3); return s.M("alface",1,1,1,0.6,0,t,1); }); }

  static Mat Tomato(Kit K){ return K.Get("tomate", () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.92; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,8,3,301);
    double[] c; double h=0.5;
    if(d>0.97){ c=Nz.C(0.62,0.06,0.04); h=0.6; }
    else if(d>0.8){ c=Nz.Mix(Nz.C(0.92,0.22,0.12),Nz.C(0.8,0.13,0.07),n); h=0.55; }
    else if(d<0.2){ c=Nz.Mix(Nz.C(0.95,0.48,0.34),Nz.C(0.88,0.3,0.2),n); h=0.5; }
    else { double sp=Math.Abs(Fr(ang*4/(2*PI)+0.125)-0.5)*2;
      if(sp>0.82){ c=Nz.C(0.9,0.2,0.11); h=0.55; }
      else { c=Nz.Mix(Nz.C(0.98,0.55,0.25),Nz.C(0.93,0.36,0.16),n); h=0.4; if(Nz.Cell(u,v,36,302)<0.2 && d>0.33 && d<0.72){ c=Nz.C(0.97,0.88,0.56); h=0.6; } } }
    return C4(c,h); }, 2); return s.M("tomate",1,1,1,0.22,0,t,0.5); }); }

  static Mat Pickle(Kit K){ return K.Get("picles", () => { var s = K.s; var t = s.Tex(256, (u,v) => {
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.96; double n=Nz.Fbm(u,v,8,3,51);
    double[] c; double h=0.4;
    if(d>0.93){ c=Nz.C(0.2,0.33,0.08); h=0.7; }
    else if(d>0.78){ c=Nz.Mix(Nz.C(0.55,0.62,0.22),Nz.C(0.45,0.55,0.18),n); }
    else { c=Nz.Mix(Nz.C(0.78,0.8,0.42),Nz.C(0.68,0.72,0.34),n); if(d>0.25 && d<0.55 && Nz.Cell(u,v,22,52)<0.16){ c=Nz.C(0.93,0.9,0.7); h=0.7; } }
    return C4(c,h); }, 2); return s.M("picles",1,1,1,0.2,0,t,0.6); }); }

  static Mat Fry(Kit K){ return K.Get("fritas", () => { var s = K.s; var t = s.Tex(256, (u,v) => {
    double n=Nz.Fbm(u,v,8,3,321), sp=Nz.Fbm(u,v,32,2,322);
    var c=Nz.Mix(Nz.C(0.99,0.82,0.44),Nz.C(0.86,0.58,0.24),n); c=Nz.Mix(c,Nz.C(0.62,0.38,0.16),Nz.Ss(0.62,0.74,sp)*0.7);
    return C4(c,n); }, 1.5); return s.M("fritas",1,1,1,0.5,0,t,0.6); }); }

  static Mat Wedge(Kit K){ return K.Get("rustica", () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double n=Nz.Fbm(u,v,8,4,331), sp=Nz.Fbm(u,v,30,2,332);
    var c=Nz.Mix(Nz.C(0.93,0.68,0.32),Nz.C(0.62,0.36,0.13),n*0.9+sp*0.3);
    if(Nz.Cell(u,v,50,333)<0.07) c=Nz.C(0.2,0.33,0.1);
    else if(Nz.Cell(u,v,70,334)<0.06) c=Nz.C(0.98,0.96,0.9);
    return C4(c,n*0.6+sp*0.4); }, 3); return s.M("rustica",1,1,1,0.5,0,t,1); }); }

  static Mat Lime(Kit K){ return K.Get("limao-polpa", () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double px=u-0.5,pz=v-0.5; double d=Math.Sqrt(px*px+pz*pz)*2/0.96; double ang=Math.Atan2(pz,px); double n=Nz.Fbm(u,v,30,2,71);
    double[] c; double h=0.4;
    if(d>0.95){ c=Nz.C(0.2,0.45,0.1); h=0.6; }
    else if(d>0.87){ c=Nz.C(0.93,0.96,0.8); h=0.55; }
    else { double sp=Math.Abs(Fr(ang*10/(2*PI))-0.5)*2;
      if(sp>0.9 || d<0.1){ c=Nz.C(0.94,0.96,0.82); h=0.6; }
      else { c=Nz.Mix(Nz.C(0.7,0.84,0.33),Nz.C(0.83,0.92,0.52),n*0.7+0.3*(0.5+0.5*Math.Sin(d*90))); h=0.3+n*0.2; } }
    return C4(c,h); }, 2); return s.M("limao-polpa",1,1,1,0.25,0,t,0.6); }); }

  static Mat Liner(Kit K){ return K.Get("papel-xadrez", () => { var s = K.s; var t = s.Tex(512, (u,v) => {
    double n=Nz.Fbm(u,v,8,3,81); bool a = Fr(u*10)<0.5, b = Fr(v*10)<0.5;
    var c = (a^b) ? Nz.C(0.72,0.1,0.08) : Nz.C(0.95,0.93,0.88);
    if(a && b) c = Nz.C(0.95,0.93,0.88); if(!a && !b) c = Nz.C(0.82,0.42,0.38);
    double k=0.94+0.06*n; return new[]{c[0]*k,c[1]*k,c[2]*k,n}; }, 1); var m = s.M("papel-xadrez",1,1,1,0.85,0,t,0.5); m.Double = true; return m; }); }

  static Mat Smile(Kit K){ return K.Get("smile", () => { var s = K.s; var t = s.Tex(256, (u,v) => {
    double px=u-0.5, pz=v-0.5; double n=Nz.Fbm(u,v,8,3,91);
    var c = Nz.Mix(Nz.C(0.97,0.8,0.45),Nz.C(0.86,0.6,0.26),n); double h = 0.6;
    double e1 = Math.Sqrt((px+0.14)*(px+0.14)+(pz+0.1)*(pz+0.1)), e2 = Math.Sqrt((px-0.14)*(px-0.14)+(pz+0.1)*(pz+0.1));
    double rr = Math.Sqrt(px*px+(pz+0.02)*(pz+0.02));
    bool mouth = pz > 0.03 && Math.Abs(rr-0.22) < 0.035;
    if(e1 < 0.055 || e2 < 0.055 || mouth){ c = Nz.C(0.55,0.32,0.12); h = 0.0; }
    return C4(c,h); }, 4); return s.M("smile",1,1,1,0.5,0,t,1); }); }

  static Mat Panceta(Kit K){ return K.Get("panceta", () => { var s = K.s; var t = s.Tex(256, (u,v) => {
    double n=Nz.Fbm(u,v,6,4,61), n2=Nz.Fbm(u,v,24,3,62); double band = Fr(v*2.2 + n*0.3);
    var c = band < 0.35 ? Nz.C(0.78,0.42,0.18) : (band < 0.6 ? Nz.C(0.92,0.72,0.46) : Nz.C(0.62,0.3,0.15));
    c = Nz.Mix(c, Nz.C(0.42,0.2,0.08), Nz.Ss(0.55,0.75,n2)*0.7);
    return C4(c, n2*0.7+band*0.3); }, 4); return s.M("panceta",1,1,1,0.35,0,t,1.2); }); }

  static Mat Linguica(Kit K){ return K.Get("linguica", () => { var s = K.s; var t = s.Tex(256, (u,v) => {
    double n=Nz.Fbm(u,v,8,3,71); var c = Nz.Mix(Nz.C(0.68,0.3,0.22),Nz.C(0.5,0.18,0.12),n);
    if(Nz.Cell(u,v,40,72)<0.14) c = Nz.C(0.92,0.78,0.7);
    double px=u-0.5,pz=v-0.5; if(Math.Sqrt(px*px+pz*pz)>0.44) c = Nz.C(0.38,0.16,0.08);
    return C4(c,n); }, 2); return s.M("linguica",1,1,1,0.35,0,t,0.8); }); }

  static Mat Gorgonzola(Kit K){ return K.Get("gorgonzola", () => { var s = K.s; var t = s.Tex(256, (u,v) => {
    double n=Nz.Fbm(u,v,8,3,73); var c = Nz.Mix(Nz.C(0.96,0.94,0.85),Nz.C(0.9,0.87,0.74),n);
    double cl = Nz.Cell(u,v,18,74); if(cl < 0.14) c = Nz.Mix(Nz.C(0.32,0.42,0.42),Nz.C(0.45,0.52,0.48),n);
    return C4(c, cl); }, 3); return s.M("gorgonzola",1,1,1,0.55,0,t,1); }); }

  static Mat Sauce(Kit K, string tipo){
    switch(tipo){
      case "bbq": return Plain(K,"molho-bbq",0.36,0.1,0.05,0.15);
      case "verde": return Plain(K,"maionese-lincoln",0.74,0.84,0.5,0.25);
      case "mostarda": return Plain(K,"mostarda-mel",0.93,0.7,0.16,0.2);
      case "casa": return Plain(K,"molho-casa",0.96,0.78,0.58,0.25);
      case "pimenta": return Plain(K,"geleia-pimenta",0.72,0.08,0.05,0.08);
      case "bacon": return Plain(K,"maionese-bacon",0.93,0.82,0.66,0.25);
      case "caesar": return Plain(K,"molho-caesar",0.95,0.9,0.74,0.25);
      case "cheddar": return Plain(K,"cheddar-cremoso",0.99,0.6,0.08,0.18);
      default: return Plain(K,"maionese-defumada",0.92,0.76,0.56,0.25);
    }
  }

  // ---------------- peças ----------------
  static void Board(Kit K, double w, double d){
    K.s.Box(Wood(K), w, 0.02, d, new Xf().T(0,0.01,0), 0.3);
  }
  static void Paper(Kit K, double x, double size){
    var p = Plain(K,"papel-manteiga",0.94,0.91,0.83,0.8); p.Double = true;
    K.s.Box(p, size, 0.0006, size, new Xf().R(0,0.38,0).T(x,0.0204,0), 0);
  }
  static void Slice(Scene s, Mat m, double cx, double b, double Rp, double rot, double thick){
    Func<double,double,double> sq = (th,r) => Math.Pow(Math.Pow(Math.Abs(Math.Cos(th+rot)),6)+Math.Pow(Math.Abs(Math.Sin(th+rot)),6),-1.0/6);
    double[] f = A(0,0.34,0.6,0.78,0.9,1,1,0.9,0.78,0.6,0.34,0); var pr = new double[f.Length]; for(int i=0;i<f.Length;i++) pr[i]=f[i]*Rp;
    var py = A(b,b,b,b,b,b,b+thick,b+thick,b+thick,b+thick,b+thick,b+thick);
    double ph = s.Rnd(0,6);
    s.Lathe(m, pr, py, 128, new Xf().T(cx,0,0), 1, Rp*2.6, 0, sq,
      (r,th,y) => { double eff = r*sq(th,r); double t = Math.Max(0,(eff-Rp*0.86)/(Rp*0.4)); return -0.02*Math.Pow(t,1.6)*(0.65+0.35*Math.Sin(5*th+ph)); });
  }
  static void Drip(Scene s, Mat m, double cx, double b, double Rd, double amt, double thick){
    double ph = s.Rnd(0,6);
    s.Lathe(m, A(0,Rd*0.5,Rd*0.9,Rd,Rd*0.92,0), A(b,b,b,b+thick*0.5,b+thick,b+thick), 96, new Xf().T(cx,0,0), 1, Rd*2.4, 0,
      (th,r) => 1+0.06*Math.Sin(7*th+ph),
      (r,th,y) => { double t = Math.Max(0,(r-Rd*0.75)/(Rd*0.25)); return -amt*t*Math.Pow(Math.Max(0,Math.Sin(6*th+ph)),3); });
  }
  static void Arc(Scene s, Mat m, double px, double py, double pz, double rc, double a0, double sweep, double rad){
    var path = new List<double[]>(); for(int j=0;j<6;j++){ double a = a0 + sweep*j/5; path.Add(new[]{ px+rc*Math.Cos(a), py + 0.0008*Math.Sin(j), pz+rc*Math.Sin(a) }); }
    s.Tube(m, path, t => rad, 5, 1, 0.02, true);
  }
  static void FryStick(Scene s, Mat m, double x, double y, double z, double yaw, double tilt, double len, double rad){
    double dx = Math.Cos(yaw)*len/2, dz = Math.Sin(yaw)*len/2, dy = Math.Sin(tilt)*len/2;
    s.Tube(m, Line(new[]{x-dx,y-dy,z-dz}, new[]{x+dx,y+dy,z+dz}, 4), t => rad, 4, 1, 0.03, true);
  }
  static void LimeHalf(Kit K, double x, double y, double z, double r, double tilt, double yaw){
    var s = K.s; var rind = Plain(K,"limao-casca",0.3,0.55,0.12,0.35); var xf = new Xf().R(tilt,yaw,0).T(x,y,z);
    int k = 10; var pr = new double[k+1]; var py = new double[k+1];
    for(int i=0;i<=k;i++){ double ph = -PI/2 + (PI/2)*i/k; pr[i] = r*Math.Cos(ph); py[i] = r*0.85*(1+Math.Sin(ph)); } pr[0]=0;
    s.Lathe(rind, pr, py, 40, xf, 0, 2, 0.02);
    s.Lathe(Lime(K), A(r,0), A(r*0.85,r*0.85), 40, xf, 1, r*2.05, 0);
  }
  static void RamekinSauce(Kit K, double x, double z, double r, double h, string molho){
    var louca = Plain(K,"ramequim",0.96,0.96,0.94,0.12);
    Pratos.Ramekin(K.s, louca, x, 0, z, r, h);
    K.s.Lathe(Sauce(K,molho), A(r*0.95,r*0.58,0), A(h*0.79,h*0.92,h*0.99), 48, new Xf().T(x,0,z), 1, r*2, 0);
  }

  // ================= HAMBÚRGUER (montagem por camadas) =================
  public static string Burger(string dir, Hb h){
    var s = new Scene(Seed(h.Id)); var K = new Kit(s);
    bool smash = h.Carne == "smash";
    double R = h.Kids ? 0.046 : (smash ? 0.05 : (h.Pao=="brioche" ? 0.056 : 0.055));
    double cx = h.Kids ? -0.04 : 0;
    var X = new Xf().T(cx,0,0);
    Board(K, 0.26, 0.18); Paper(K, cx, 0.15);
    double b = 0.0207;
    var pao = Bun(K, h.Pao=="brioche");
    s.Lathe(pao, A(0,R*0.9,R,R*1.03,R,0), A(b,b,b+0.003,b+0.009,b+0.016,b+0.017), 72, X, 1, R*2.4, 0, Wob(s,0.02));
    b += 0.016;
    if(h.Alface){
      double lr = R*1.22, lb = b+0.0005;
      s.Lathe(Lettuce(K), A(0,lr*0.43,lr*0.72,lr*0.93,lr,lr*0.93,lr*0.72,lr*0.43,0), A(lb,lb,lb,lb,lb+0.002,lb+0.004,lb+0.004,lb+0.004,lb+0.004), 144, X, 1, lr*2.2, 0,
        (th,r) => 1+0.06*Math.Sin(7*th+1)+0.035*Math.Sin(13*th)+0.02*Math.Sin(23*th), (r,th,y) => { double t = r/lr; return t*t*(0.005*Math.Sin(15*th)+0.003*Math.Sin(31*th)-0.006); });
      b = lb + 0.004;
    }
    if(h.Tomate){
      double tr = Math.Min(0.042, R*0.8);
      s.Lathe(Tomato(K), A(0,tr,tr*1.04,tr,0), A(b,b,b+0.003,b+0.006,b+0.006), 64, new Xf().T(cx+0.013,0,0.006), 1, tr*2.2, 0);
      s.Lathe(Tomato(K), A(0,tr,tr*1.04,tr,0), A(b,b,b+0.003,b+0.006,b+0.006), 64, new Xf().R(0,1.1,0).T(cx-0.015,0.001,-0.008), 1, tr*2.2, 0);
      b += 0.006;
    }
    if(h.Rucula){
      var rc = Plain(K,"rucula",0.24,0.44,0.12,0.45); rc.Double = true;
      for(int i=0;i<14;i++){ double a = 2*PI*i/14 + s.Rnd(-0.2,0.2); double rr = R*s.Rnd(0.55,0.95);
        s.Ellipsoid(rc, cx+rr*Math.Cos(a), b+0.001+s.Rnd(0,0.002), rr*Math.Sin(a), 0.022, 0.0012, 0.008, s.Rnd(-0.15,0.15), -a, 0, 12, 1, 0.05); }
      b += 0.003;
    }
    double Rp = smash ? 0.058 : (h.Kids ? 0.05 : (h.Carne=="frango-crispy" ? 0.06 : 0.057));
    for(int i=0;i<h.Carnes;i++){
      if(smash){
        double p1=s.Rnd(0,6), p2=s.Rnd(0,6);
        s.Lathe(Meat(K,"smash"), A(0,Rp*0.9,Rp,Rp*0.97,0), A(b,b,b+0.004,b+0.0075,b+0.008), 128, X, 1, Rp*2.3, 0,
          (th,r) => 1+0.06*Math.Sin(9*th+p1)+0.035*Math.Sin(17*th+p2)+0.025*Math.Sin(29*th), (r,th,y) => r>0.01 ? 0.0008*Math.Sin(23*th)*(r/Rp) : 0);
        b += 0.008;
      } else if(h.Carne=="frango-crispy"){
        s.Lathe(Breaded(K,"frango-empanado",1.0,401), A(0,Rp*0.92,Rp,Rp*1.02,Rp*0.96,0), A(b,b,b+0.005,b+0.011,b+0.019,b+0.02), 96, X, 1, Rp*2.3, 0, Wob(s,0.08),
          (r,th,y) => r>0.01 ? 0.0015*Math.Sin(13*th)*(r/Rp) : 0);
        b += 0.02;
      } else {
        double H = h.Kids ? 0.015 : (h.Carne=="soja" ? 0.015 : 0.017);
        s.Lathe(Meat(K,h.Carne), A(0,Rp*0.95,Rp,Rp*1.01,Rp*0.97,0), A(b,b,b+H*0.22,b+H*0.6,b+H*0.97,b+H), 96, X, 1, Rp*2.2, 0, Wob(s,0.035),
          (r,th,y) => r>0.01 ? 0.0012*Math.Sin(17*th)*(r/Rp) : 0);
        b += H;
      }
      bool queijoAqui = h.Queijo != "" && (h.Carnes > 1 || true);
      if(queijoAqui){
        if(h.Queijo=="cheddar-creme"){ Drip(s, Sauce(K,"cheddar"), cx, b, Rp*0.95, 0.012, 0.004); b += 0.004; }
        else if(h.Queijo=="gorgonzola"){
          var g = Gorgonzola(K);
          s.Lathe(g, A(0,Rp*0.5,Rp*0.8,Rp*0.85,0), A(b,b,b+0.001,b+0.002,b+0.002), 64, X, 1, Rp*2, 0, Wob(s,0.1));
          for(int k=0;k<24;k++){ double a=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*Rp*0.82; double q=s.Rnd(0.004,0.007);
            s.Ellipsoid(g, cx+rr*Math.Cos(a), b+0.002+q*0.4, rr*Math.Sin(a), q, q*0.7, q*0.9, s.Rnd(0,3), s.Rnd(0,3), 0, 10, 1, 0.03, Wob(s,0.2)); }
          b += 0.005;
        } else {
          bool ched = h.Queijo=="cheddar";
          var qm = ched ? Plain(K,"cheddar",0.99,0.64,0.1,0.25) : Plain(K,"mucarela",0.97,0.9,0.68,0.28);
          Slice(s, qm, cx, b, Rp*0.93, s.Rnd(0,1.5), 0.003); b += 0.003;
          if(h.QueijoDobro){ Slice(s, qm, cx, b, Rp*0.97, s.Rnd(0,1.5), 0.003); b += 0.003; }
        }
      }
    }
    if(h.MucCrispy){
      double mr = 0.047;
      s.Lathe(Breaded(K,"mucarela-crispy",1.06,411), A(0,mr*0.92,mr,mr*1.02,mr*0.96,0), A(b,b,b+0.005,b+0.01,b+0.019,b+0.02), 96, X, 1, mr*2.3, 0, Wob(s,0.06));
      var ooze = Plain(K,"mucarela-derretida",0.98,0.94,0.8,0.3);
      for(int k=0;k<3;k++){ double a = s.Rnd(0,2*PI); s.Ellipsoid(ooze, cx+mr*0.98*Math.Cos(a), b+0.009, mr*0.98*Math.Sin(a), 0.006, 0.008, 0.006, 0, 0, 0, 16, 1, 0.03); }
      b += 0.02;
    }
    if(h.Ovo){
      var clara = Plain(K,"clara",0.98,0.97,0.93,0.3); var gema = Plain(K,"gema",0.98,0.6,0.08,0.12);
      s.Lathe(clara, A(0,0.045,0.062,0.066,0.056,0), A(b,b,b+0.001,b+0.002,b+0.0035,b+0.0035), 96, X, 1, 0.12, 0, Wob(s,0.14));
      s.Ellipsoid(gema, cx+0.006, b+0.0035, 0.004, 0.016, 0.006, 0.016, 0, 0, 0, 32, 1, 0.04);
      b += 0.006;
    }
    if(h.Linguica){
      var lg = Linguica(K);
      for(int k=0;k<7;k++){ double a = 2*PI*k/7 + 0.3; double rr = k==6 ? 0 : 0.03; if(k==6){ a=0; }
        double px = k==6 ? cx : cx+rr*Math.Cos(a), pz = k==6 ? 0 : rr*Math.Sin(a);
        s.Lathe(lg, A(0,0.013,0.0135,0.013,0), A(b,b,b+0.003,b+0.006,b+0.006), 32, new Xf().R(s.Rnd(-0.1,0.1),0,s.Rnd(-0.1,0.1)).T(px,0,pz), 1, 0.028, 0); }
      b += 0.006;
    }
    if(h.Bacon || h.BaconCaram){
      var bm = BaconM(K, h.BaconCaram); int n = h.BaconDobro ? 4 : 2;
      for(int k=0;k<n;k++){
        int layer = k/2; double zz = (k%2==0 ? -1 : 1)*0.012 + s.Rnd(-0.004,0.004); double rot = s.Rnd(-0.3,0.3) + (layer==1 ? 0.5 : 0); double L = 0.135; double ph = s.Rnd(0,6);
        var path = new List<double[]>();
        for(int j=0;j<16;j++){ double x = -L/2 + L*j/15; double y = b+0.0022+layer*0.003+0.0022*Math.Sin(x*75+ph) - Math.Max(0,Math.Abs(x)-Rp*0.95)*0.5;
          path.Add(new[]{ cx + x*Math.Cos(rot) - zz*Math.Sin(rot), y, x*Math.Sin(rot) + zz*Math.Cos(rot) }); }
        s.Smear(bm, path, t => 0.0085*(0.9+0.1*Math.Sin(t*9)), t => 0.0022, 8, 0.07);
      }
      b += h.BaconDobro ? 0.008 : 0.005;
    }
    if(h.CebCaram || h.CebChapeada){
      var cm = h.CebCaram ? Plain(K,"cebola-caramelizada",0.46,0.24,0.08,0.22) : Plain(K,"cebola-chapeada",0.82,0.62,0.36,0.35);
      for(int k=0;k<46;k++){ double a=s.Rnd(0,2*PI), rr=Math.Pow(s.Rnd(0,1),0.35)*Rp*1.02;
        Arc(s, cm, cx+rr*Math.Cos(a), b+0.0018+s.Rnd(0,0.003), rr*Math.Sin(a), s.Rnd(0.008,0.016), s.Rnd(0,2*PI), s.Rnd(1.2,2.2), 0.0021); }
      b += 0.005;
    }
    if(h.CebRoxa){
      var cr = Plain(K,"cebola-roxa",0.62,0.28,0.48,0.3);
      for(int k=0;k<6;k++){ double a=s.Rnd(0,2*PI), rr=s.Rnd(0,Rp*0.6);
        s.Torus(cr, s.Rnd(0.012,0.019), 0.0014, new Xf().R(s.Rnd(-0.08,0.08),0,s.Rnd(-0.08,0.08)).T(cx+rr*Math.Cos(a), b+0.0015, rr*Math.Sin(a))); }
      b += 0.003;
    }
    if(h.Picles){
      for(int k=0;k<6;k++){ double a = 2*PI*k/6 + s.Rnd(-0.2,0.2); double rr = k==5 ? 0.0 : 0.026;
        s.Lathe(Pickle(K), A(0,0.016,0.0165,0.016,0), A(b,b,b+0.0014,b+0.0028,b+0.0028), 40, new Xf().R(s.Rnd(-0.12,0.12),0,s.Rnd(-0.12,0.12)).T(cx+rr*Math.Cos(a), 0.0005*k, rr*Math.Sin(a)), 1, 0.034, 0); }
      b += 0.006;
    }
    if(h.Farofa){
      var fm = Plain(K,"farofa-bacon",0.58,0.24,0.1,0.5);
      for(int k=0;k<110;k++){ double a=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*Rp*0.88; double q=s.Rnd(0.0015,0.003);
        s.Ellipsoid(fm, cx+rr*Math.Cos(a), b+s.Rnd(0,0.003), rr*Math.Sin(a), q, q*0.7, q, s.Rnd(0,3), s.Rnd(0,3), 0, 6, 1, 0.02); }
      b += 0.003;
    }
    if(h.Aneis){
      var am = Breaded(K,"aneis-cebola",1.0,421);
      double[][] pos = { new[]{-0.034,-0.014,0.0}, new[]{0.032,0.018,0.003}, new[]{0.008,-0.038,0.006}, new[]{-0.006,0.036,0.004} };
      foreach(var p in pos) s.Torus(am, 0.024, 0.0066, new Xf().R(s.Rnd(-0.1,0.1),0,s.Rnd(-0.1,0.1)).T(cx+p[0], b+0.0062+p[2]*0.5, p[1]));
      b += 0.013;
    }
    if(h.CebCrispy){
      var cc = Plain(K,"cebola-crispy",0.72,0.45,0.16,0.55);
      for(int k=0;k<70;k++){ double a=s.Rnd(0,2*PI), rr=Math.Sqrt(s.Rnd(0,1))*Rp*0.8;
        Arc(s, cc, cx+rr*Math.Cos(a), b+0.0012+s.Rnd(0,0.003), rr*Math.Sin(a), s.Rnd(0.004,0.008), s.Rnd(0,2*PI), s.Rnd(1,2), 0.0011); }
      b += 0.004;
    }
    if(h.Molho != ""){ Drip(s, Sauce(K,h.Molho), cx, b, Rp*0.85, 0.01, 0.002); b += 0.002; }
    // pão de cima (sem gergelim, como nas fotos da casa)
    double hk = (h.Pao=="brioche" ? 1.12 : 1.0) * (h.Kids ? 0.85 : 1.0) * (smash ? 0.9 : 1.0);
    double[] tr2 = A(0,R*0.98,R*1.04,R*1.02,R*0.91,R*0.73,R*0.45,0);
    double[] ty2 = A(b,b,b+0.004*hk,b+0.012*hk,b+0.024*hk,b+0.033*hk,b+0.039*hk,b+0.041*hk);
    s.Lathe(pao, tr2, ty2, 128, X, 1, R*2.4, 0, Wob(s,0.015));
    if(h.Kids){
      var sm = Smile(K);
      for(int k=0;k<7;k++){ double px = 0.075 + s.Rnd(-0.03,0.03), pz = s.Rnd(-0.055,0.055);
        s.Lathe(sm, A(0,0.017,0.018,0.017,0), A(0,0,0.004,0.008,0.008), 40, new Xf().R(s.Rnd(-0.25,0.25),s.Rnd(0,6),s.Rnd(-0.25,0.25)).T(px,0.021+k*0.0012,pz), 1, 0.036, 0); }
    }
    return h.Id + "|" + s.Write(Out(dir,h.Id), h.Nome);
  }

  // ================= PORÇÕES =================
  // Travessa esmaltada preta com papel xadrez. Retorna a altura do fundo interno.
  static double Bowl(Kit K, double Rb, double depth){
    var s = K.s; var esm = Plain(K,"travessa-esmaltada",0.07,0.07,0.075,0.3); var borda = Plain(K,"borda-inox",0.8,0.8,0.82,0.25); borda.Metal = 0.9;
    s.Lathe(esm, A(0,Rb*0.68,Rb*0.72,Rb*0.97,Rb*1.0,Rb*0.97,Rb*0.7,0), A(0,0,0.002,depth*0.93,depth,depth*0.95,0.004,0.004), 96, new Xf(), 1, Rb*2.2, 0);
    s.Torus(borda, Rb*0.995, 0.0022, new Xf().T(0,depth,0));
    s.Lathe(Liner(K), A(0,Rb*0.7,Rb*0.95,Rb*1.1), A(0.0048,0.0048,depth*0.95,depth+0.016), 96, new Xf(), 1, Rb*2.4, 0,
      (th,r) => 1+0.05*Math.Sin(9*th), (r,th,y) => r > Rb*0.97 ? 0.006*Math.Sin(9*th) : 0);
    return 0.0055;
  }
  // parede interna da travessa: raio útil em função da altura
  static Func<double,double> Wall(double Rb, double depth, double r0, double r1, double margin){ return y => Math.Max(0.01, Rb*(r0+(r1-r0)*Cl(y/depth)) - margin); }
  static void Pile(Scene s, int n, double Rc, double Hmax, double y0, Action<double,double,double,double,double> put){ Pile(s,n,Rc,Hmax,y0,null,put); }
  static void Pile(Scene s, int n, double Rc, double Hmax, double y0, Func<double,double> wall, Action<double,double,double,double,double> put){
    for(int i=0;i<n;i++){ double r = Rc*Math.Sqrt(s.Rnd(0,1)), a = s.Rnd(0,2*PI); double dome = Math.Pow(Math.Max(0,1-(r/Rc)*(r/Rc)),0.8);
      double y = y0 + Hmax*dome*((double)i/n) + s.Rnd(0,0.003);
      if(wall != null){ double w = wall(y); if(r > w) r = w*Math.Sqrt(s.Rnd(0.5,1)); }
      put(r*Math.Cos(a), y, r*Math.Sin(a), s.Rnd(0,2*PI), s.Rnd(-0.35,0.35)); }
  }
  static double Top(double x, double z, double Rc, double Hmax, double y0){ double r = Math.Sqrt(x*x+z*z); return y0 + Hmax*Math.Pow(Math.Max(0,1-(r/Rc)*(r/Rc)),0.8); }

  public static string Fritas(string dir, string id, string nome, bool kg, string extra){
    var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = kg ? 0.13 : 0.1, depth = kg ? 0.065 : 0.055; double y0 = Bowl(K,Rb,depth); double Rc = Rb*0.82, Hm = kg ? 0.085 : 0.07;
    var fm = Fry(K);
    Pile(s, kg ? 230 : 130, Rc, Hm, y0+0.006, Wall(Rb,depth,0.7,0.97,0.036), (x,y,z,yaw,tilt) => FryStick(s, fm, x, y, z, yaw, tilt*0.6, s.Rnd(0.055,0.085), 0.0055));
    Toppings(K, extra, Rc, Hm, y0+0.006, kg);
    if(extra != "cheddar") RamekinSauce(K, Rb+0.04, 0.03, 0.024, 0.026, "verde");
    return id + "|" + s.Write(Out(dir,id), nome);
  }
  static void Toppings(Kit K, string extra, double Rc, double Hm, double y0, bool kg){
    var s = K.s;
    if(extra == "bacon" || extra == "cheddar"){
      var bb = Plain(K,"bacon-cubos",0.52,0.16,0.08,0.4);
      for(int k=0;k<(kg?150:90);k++){ double r=Rc*0.78*Math.Sqrt(s.Rnd(0,1)), a=s.Rnd(0,2*PI); double x=r*Math.Cos(a), z=r*Math.Sin(a);
        s.Box(bb, s.Rnd(0.006,0.009), 0.004, s.Rnd(0.005,0.007), new Xf().R(s.Rnd(-0.4,0.4),s.Rnd(0,6),s.Rnd(-0.4,0.4)).T(x, Top(x,z,Rc,Hm,y0)+0.002, z), 0.02); }
    }
    if(extra == "cheddar"){
      var ch = Sauce(K,"cheddar");
      for(int k=0;k<(kg?7:5);k++){ double z0 = -Rc*0.6 + Rc*1.2*k/((kg?7:5)-1); var path = new List<double[]>();
        for(int j=0;j<18;j++){ double x = -Rc*0.8 + Rc*1.6*j/17; double z = z0 + 0.012*Math.Sin(x*40+k); if(x*x+z*z > Rc*Rc*0.6) continue; path.Add(new[]{x, Top(x,z,Rc,Hm,y0)+0.003, z}); }
        if(path.Count > 3) s.Smear(ch, path, t => 0.007, t => 0.003, 8, 0.05); }
    }
  }
  public static string Rusticas(string dir, string id, string nome, bool kg, bool bacon){
    var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = kg ? 0.13 : 0.1, depth = kg ? 0.065 : 0.055; double y0 = Bowl(K,Rb,depth); double Rc = Rb*0.8, Hm = kg ? 0.08 : 0.065;
    var wm = Wedge(K);
    Pile(s, kg ? 95 : 55, Rc, Hm, y0+0.008, Wall(Rb,depth,0.7,0.97,0.03), (x,y,z,yaw,tilt) => s.Ellipsoid(wm, x, y, z, 0.032, 0.009, 0.013, tilt, yaw, s.Rnd(-0.5,0.5), 18, 0, 3, (th,r)=>1+0.25*Math.Abs(Math.Sin(th*1.5)), 0.03));
    if(bacon) Toppings(K, "bacon", Rc, Hm, y0+0.008, kg);
    RamekinSauce(K, Rb+0.04, 0.03, 0.024, 0.026, "verde");
    return id + "|" + s.Write(Out(dir,id), nome);
  }
  public static string Aneis(string dir){
    string id = "aneis-cebola-450"; var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = 0.1, depth = 0.055; double y0 = Bowl(K,Rb,depth); var am = Breaded(K,"aneis-cebola",1.0,421);
    Pile(s, 26, Rb*0.7, 0.07, y0+0.01, Wall(Rb,depth,0.7,0.97,0.03), (x,y,z,yaw,tilt) => s.Torus(am, s.Rnd(0.018,0.03), 0.0065, new Xf().R(tilt*1.2,yaw,s.Rnd(-0.4,0.4)).T(x,y,z)));
    RamekinSauce(K, Rb+0.04, 0.03, 0.024, 0.026, "verde");
    return id + "|" + s.Write(Out(dir,id), "Aneis de cebola 450 g");
  }
  public static string Tilapia(string dir, string id, string nome, bool comFritas){
    var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = comFritas ? 0.13 : 0.1, depth = comFritas ? 0.065 : 0.055; double y0 = Bowl(K,Rb,depth); double Rc = Rb*0.8, Hm = comFritas ? 0.08 : 0.065;
    var tm = Breaded(K,"tilapia-empanada",1.1,431); var fm = Fry(K);
    int n = comFritas ? 150 : 30;
    for(int i=0;i<n;i++){
      double r = Rc*Math.Sqrt(s.Rnd(0,1)), a = s.Rnd(0,2*PI); double x=r*Math.Cos(a), z=r*Math.Sin(a);
      double y = y0+0.007 + Hm*Math.Pow(Math.Max(0,1-(r/Rc)*(r/Rc)),0.8)*((double)i/n) + s.Rnd(0,0.003);
      double w = Wall(Rb,depth,0.7,0.97,0.036)(y); if(r > w){ r = w*Math.Sqrt(s.Rnd(0.5,1)); x = r*Math.Cos(a); z = r*Math.Sin(a); }
      bool peixe = !comFritas || (i % 4 == 0) || x > 0.02;
      if(peixe) s.Ellipsoid(tm, x, y, z, s.Rnd(0.026,0.034), 0.009, 0.012, s.Rnd(-0.3,0.3), s.Rnd(0,6), s.Rnd(-0.3,0.3), 20, 0, 3, Wob(s,0.14), 0.03);
      else FryStick(s, fm, x, y, z, s.Rnd(0,6), s.Rnd(-0.3,0.3), s.Rnd(0.055,0.085), 0.0055);
    }
    RamekinSauce(K, Rb+0.04, 0.03, 0.024, 0.026, "verde");
    LimeHalf(K, Rb*0.55, Top(Rb*0.55,-Rb*0.3,Rc,Hm,y0)+0.004, -Rb*0.3, 0.02, 0.5, 0.4);
    return id + "|" + s.Write(Out(dir,id), nome);
  }
  public static string Frango(string dir){
    string id = "frango-passarinho-1kg"; var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = 0.13, depth = 0.065; double y0 = Bowl(K,Rb,depth); double Rc = Rb*0.8, Hm = 0.085;
    var fm = Breaded(K,"frango-frito",0.92,441); var salsa = Plain(K,"salsinha",0.2,0.42,0.1,0.5);
    Pile(s, 42, Rc, Hm, y0+0.012, Wall(Rb,depth,0.7,0.97,0.024), (x,y,z,yaw,tilt) => s.Ellipsoid(fm, x, y, z, s.Rnd(0.02,0.028), s.Rnd(0.014,0.018), s.Rnd(0.016,0.02), tilt, yaw, s.Rnd(-0.6,0.6), 20, 0, 3, Wob(s,0.2), 0.03));
    for(int k=0;k<60;k++){ double r=Rc*Math.Sqrt(s.Rnd(0,1)), a=s.Rnd(0,2*PI); double x=r*Math.Cos(a), z=r*Math.Sin(a); s.Box(salsa,0.003,0.0008,0.003,new Xf().R(0,s.Rnd(0,6),0).T(x,Top(x,z,Rc,Hm,y0+0.012)+0.012,z),0); }
    LimeHalf(K, Rb+0.035, 0, 0.04, 0.022, 0, 0); LimeHalf(K, Rb+0.03, 0, -0.01, 0.022, 0.35, 1);
    return id + "|" + s.Write(Out(dir,id), "Frango a passarinho 1 kg");
  }
  public static string PancetaP(string dir){
    string id = "panceta-500"; var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = 0.1, depth = 0.055; double y0 = Bowl(K,Rb,depth); var pm = Panceta(K);
    Pile(s, 34, Rb*0.78, 0.06, y0+0.01, Wall(Rb,depth,0.7,0.97,0.02), (x,y,z,yaw,tilt) => { double q = s.Rnd(0.02,0.027); s.Box(pm, q, q*0.85, q*1.1, new Xf().R(tilt,yaw,s.Rnd(-0.5,0.5)).T(x,y,z), 0.025); });
    LimeHalf(K, Rb+0.035, 0, 0.03, 0.022, 0, 0); LimeHalf(K, Rb+0.03, 0, -0.02, 0.022, 0.35, 1);
    return id + "|" + s.Write(Out(dir,id), "Panceta suina 500 g");
  }
  public static string Caesar(string dir){
    string id = "salada-caesar"; var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = 0.12; var louca = Plain(K,"bowl-ceramica",0.95,0.95,0.93,0.15);
    s.Lathe(louca, A(0,Rb*0.45,Rb*0.5,Rb*0.92,Rb,Rb*0.97,Rb*0.88,Rb*0.45,0), A(0,0,0.006,0.05,0.06,0.061,0.05,0.008,0.008), 96, new Xf(), 1, Rb*2.2, 0);
    var verde = Lettuce(K); var roxa = Plain(K,"folha-roxa",0.45,0.12,0.22,0.4); roxa.Double = true; verde.Double = true;
    double Rc = Rb*0.8, Hm = 0.045, y0 = 0.012;
    Pile(s, 160, Rc, Hm, y0, Wall(Rb,0.05,0.5,0.92,0.03), (x,y,z,yaw,tilt) => s.Ellipsoid(s.Rnd(0,1)<0.2?roxa:verde, x, y, z, s.Rnd(0.03,0.045), 0.003, s.Rnd(0.018,0.028), tilt*1.5, yaw, s.Rnd(-0.6,0.6), 16, 1, 0.08, Wob(s,0.25)));
    var cen = Plain(K,"cenoura",0.96,0.5,0.12,0.4);
    for(int k=0;k<40;k++){ double r=Rc*0.9*Math.Sqrt(s.Rnd(0,1)), a=s.Rnd(0,2*PI); double x=r*Math.Cos(a), z=r*Math.Sin(a); double yy=Top(x,z,Rc,Hm,y0)+0.004;
      FryStick(s, cen, x, yy, z, s.Rnd(0,6), s.Rnd(-0.2,0.2), s.Rnd(0.02,0.035), 0.0012); }
    var frango = Meat(K,"frango");
    for(int k=0;k<9;k++){ double a = 2*PI*k/9 + s.Rnd(-0.2,0.2), r = s.Rnd(0.01,0.05); double x=r*Math.Cos(a), z=r*Math.Sin(a);
      s.Box(frango, 0.045, 0.01, 0.014, new Xf().R(s.Rnd(-0.2,0.2),-a+s.Rnd(-0.4,0.4),s.Rnd(-0.15,0.15)).T(x,Top(x,z,Rc,Hm,y0)+0.008,z), 0.05); }
    var croute = Breaded(K,"croutons",1.05,451);
    for(int k=0;k<14;k++){ double r=Rc*0.85*Math.Sqrt(s.Rnd(0,1)), a=s.Rnd(0,2*PI); double x=r*Math.Cos(a), z=r*Math.Sin(a); double q=s.Rnd(0.011,0.015);
      s.Box(croute, q, q*0.9, q, new Xf().R(s.Rnd(0,1),s.Rnd(0,6),s.Rnd(0,1)).T(x,Top(x,z,Rc,Hm,y0)+0.009,z), 0.02); }
    var cr = Plain(K,"cebola-roxa",0.62,0.28,0.48,0.3);
    for(int k=0;k<6;k++){ double r=Rc*0.7*Math.Sqrt(s.Rnd(0,1)), a=s.Rnd(0,2*PI); double x=r*Math.Cos(a), z=r*Math.Sin(a);
      s.Torus(cr, s.Rnd(0.01,0.016), 0.0011, new Xf().R(s.Rnd(-0.3,0.3),0,s.Rnd(-0.3,0.3)).T(x,Top(x,z,Rc,Hm,y0)+0.006,z)); }
    var molho = Sauce(K,"caesar");
    for(int k=0;k<4;k++){ var path = new List<double[]>(); double z0 = -0.04 + 0.027*k;
      for(int j=0;j<14;j++){ double x = -0.07 + 0.14*j/13; double z = z0 + 0.01*Math.Sin(x*50+k); path.Add(new[]{x, Top(x,z,Rc,Hm,y0)+0.012, z}); }
      s.Smear(molho, path, t => 0.004, t => 0.0022, 8, 0.05); }
    return id + "|" + s.Write(Out(dir,id), "Salada com molho Caesar");
  }
  public static string Smiles(string dir){
    string id = "batata-smile-250"; var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = 0.085, depth = 0.045; double y0 = Bowl(K,Rb,depth); var sm = Smile(K);
    Pile(s, 20, Rb*0.7, 0.035, y0+0.006, Wall(Rb,depth,0.7,0.97,0.02), (x,y,z,yaw,tilt) => s.Lathe(sm, A(0,0.017,0.018,0.017,0), A(0,0,0.004,0.008,0.008), 40, new Xf().R(tilt,yaw,s.Rnd(-0.3,0.3)).T(x,y,z), 1, 0.036, 0));
    return id + "|" + s.Write(Out(dir,id), "Batata smile 250 g");
  }
  public static string FritasKids(string dir){
    string id = "batata-palito-infantil-250"; var s = new Scene(Seed(id)); var K = new Kit(s);
    double Rb = 0.085, depth = 0.045; double y0 = Bowl(K,Rb,depth); var fm = Fry(K);
    Pile(s, 70, Rb*0.78, 0.05, y0+0.006, Wall(Rb,depth,0.7,0.97,0.034), (x,y,z,yaw,tilt) => FryStick(s, fm, x, y, z, yaw, tilt, s.Rnd(0.05,0.075), 0.005));
    return id + "|" + s.Write(Out(dir,id), "Batata palito infantil 250 g");
  }

  // ================= CARDÁPIO COMPLETO =================
  public static List<Hb> Lanches(){
    var L = new List<Hb>();
    L.Add(new Hb{ Id="abraham-lincoln", Nome="Abraham Lincoln", Queijo="mucarela", Bacon=true, CebCaram=true, Alface=true, Tomate=true });
    L.Add(new Hb{ Id="abraham-lincoln-duplo", Nome="Abraham Lincoln Duplo", Carnes=2, Queijo="mucarela", Bacon=true, CebCaram=true, Alface=true, Tomate=true });
    L.Add(new Hb{ Id="lincoln-classico", Nome="Lincoln Classico", Bacon=true, Molho="defumada" });
    L.Add(new Hb{ Id="franklin-roosevelt", Nome="Franklin Roosevelt", Queijo="cheddar", Bacon=true, Rucula=true, CebCrispy=true, Molho="pimenta" });
    L.Add(new Hb{ Id="essencial", Nome="Pao, carne e queijo", Queijo="cheddar" });
    L.Add(new Hb{ Id="james-garfield", Nome="James Garfield", Pao="brioche", Carne="frango-crispy", Queijo="cheddar-creme", Alface=true, Tomate=true, CebCrispy=true });
    L.Add(new Hb{ Id="thomas-jefferson", Nome="Thomas Jefferson", Pao="brioche", MucCrispy=true });
    L.Add(new Hb{ Id="richard-nixon", Nome="Richard Nixon", Carne="cordeiro", Queijo="mucarela", Alface=true, Tomate=true, CebChapeada=true, Molho="casa" });
    L.Add(new Hb{ Id="lincoln-gold", Nome="Lincoln Gold", Carne="costela", Queijo="gorgonzola", BaconCaram=true, CebCrispy=true, Alface=true, Tomate=true });
    L.Add(new Hb{ Id="john-adams", Nome="John Adams", Carne="soja", Queijo="cheddar", Alface=true, Tomate=true });
    L.Add(new Hb{ Id="john-kennedy", Nome="John Kennedy", Queijo="mucarela", QueijoDobro=true, Bacon=true, BaconDobro=true });
    L.Add(new Hb{ Id="barack-obama", Nome="Barack Obama", Linguica=true, Bacon=true, CebCaram=true });
    L.Add(new Hb{ Id="chicken-bacon", Nome="Chicken Bacon", Pao="brioche", Carne="frango", Queijo="mucarela", Bacon=true, CebRoxa=true, Molho="bacon" });
    L.Add(new Hb{ Id="joe-biden", Nome="Joe Biden", Queijo="cheddar", Ovo=true, Bacon=true, Molho="mostarda" });
    L.Add(new Hb{ Id="lincoln-bbq", Nome="Lincoln BBQ", Queijo="mucarela", Bacon=true, Alface=true, Picles=true, Molho="bbq" });
    L.Add(new Hb{ Id="donald-trump", Nome="Donald Trump", Queijo="cheddar-creme", Aneis=true, Molho="bbq" });
    L.Add(new Hb{ Id="george-washington", Nome="George Washington", Queijo="cheddar", Farofa=true });
    L.Add(new Hb{ Id="bill-clinton", Nome="Bill Clinton", Carne="frango", Queijo="mucarela", CebCaram=true, Alface=true, Tomate=true });
    L.Add(new Hb{ Id="lincoln-american", Nome="Lincoln American", Queijo="cheddar", Alface=true, Tomate=true });
    string[] tam = { "single", "double", "triplo" };
    for(int i=0;i<3;i++){
      L.Add(new Hb{ Id="smash-"+tam[i], Nome="Smash "+tam[i], Carne="smash", Carnes=i+1, Queijo="cheddar", Molho="verde" });
      L.Add(new Hb{ Id="smash-salada-"+tam[i], Nome="Smash Salada "+tam[i], Carne="smash", Carnes=i+1, Queijo="cheddar", Alface=true, Tomate=true, CebRoxa=true, Molho="verde" });
      L.Add(new Hb{ Id="smash-american-"+tam[i], Nome="Smash American "+tam[i], Carne="smash", Carnes=i+1, Queijo="cheddar", Bacon=true, Ovo=true, Molho="verde" });
    }
    L.Add(new Hb{ Id="combo-kids", Nome="Combo Lincoln Kids", Kids=true, Queijo="cheddar" });
    return L;
  }

  public static string Gerar(string dir, string only){
    var sb = new StringBuilder();
    Action<string,Func<string>> run = (id, f) => { if(only == "" || only == id){ sb.AppendLine(f()); } };
    foreach(var h in Lanches()){ var hh = h; run(hh.Id, () => Burger(dir, hh)); }
    run("salada-caesar", () => Caesar(dir));
    run("panceta-500", () => PancetaP(dir));
    run("tilapia-fritas-1kg", () => Tilapia(dir, "tilapia-fritas-1kg", "Iscas de tilapia com fritas 1 kg", true));
    run("tilapia-500", () => Tilapia(dir, "tilapia-500", "Iscas de tilapia 500 g", false));
    run("frango-passarinho-1kg", () => Frango(dir));
    run("fritas-cheddar-bacon-1kg", () => Fritas(dir, "fritas-cheddar-bacon-1kg", "Fritas com cheddar e bacon 1 kg", true, "cheddar"));
    run("fritas-cheddar-bacon-500", () => Fritas(dir, "fritas-cheddar-bacon-500", "Fritas com cheddar e bacon 500 g", false, "cheddar"));
    run("aneis-cebola-450", () => Aneis(dir));
    run("fritas-bacon-1kg", () => Fritas(dir, "fritas-bacon-1kg", "Fritas com bacon 1 kg", true, "bacon"));
    run("fritas-bacon-500", () => Fritas(dir, "fritas-bacon-500", "Fritas com bacon 500 g", false, "bacon"));
    run("fritas-1kg", () => Fritas(dir, "fritas-1kg", "Fritas palito 1 kg", true, ""));
    run("fritas-500", () => Fritas(dir, "fritas-500", "Fritas palito 500 g", false, ""));
    run("rusticas-500", () => Rusticas(dir, "rusticas-500", "Fritas rusticas 500 g", false, false));
    run("rusticas-1kg", () => Rusticas(dir, "rusticas-1kg", "Fritas rusticas 1 kg", true, false));
    run("rusticas-bacon-1kg", () => Rusticas(dir, "rusticas-bacon-1kg", "Fritas rusticas com bacon 1 kg", true, true));
    run("rusticas-bacon-500", () => Rusticas(dir, "rusticas-bacon-500", "Fritas rusticas com bacon 500 g", false, true));
    run("batata-smile-250", () => Smiles(dir));
    run("batata-palito-infantil-250", () => FritasKids(dir));
    return sb.ToString();
  }
}
}
