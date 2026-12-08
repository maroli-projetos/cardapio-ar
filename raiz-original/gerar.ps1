param([string]$Out)
$code = @'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

public class Mat { public string Name; public double R,G,B,A,Rough,Metal; }

public class Part {
  public List<float> P = new List<float>();
  public List<int> I = new List<int>();
}

public class Scene {
  public List<Mat> Mats = new List<Mat>();
  public Dictionary<Mat, Part> Parts = new Dictionary<Mat, Part>();
  public Random Rng;
  public Scene(int seed) { Rng = new Random(seed); }

  public Mat M(string name, double r, double g, double b, double rough, double metal) {
    var m = new Mat{Name=name,R=r,G=g,B=b,A=1,Rough=rough,Metal=metal};
    Mats.Add(m); Parts[m] = new Part(); return m;
  }
  public double Rnd(double a, double b) { return a + Rng.NextDouble()*(b-a); }

  // Lathe: profile (r,y) bottom-center -> outward -> up -> top-center (CCW in r-y plane)
  public void Lathe(Mat m, double[] pr, double[] py, int segs,
      Func<double,double,double> rMul, Func<double,double,double,double> yOff,
      double sx, double sy, double sz, double rotX, double rotY, double tx, double ty, double tz, bool closed) {
    var part = Parts[m];
    int baseIdx = part.P.Count/3;
    int n = pr.Length;
    double cx = Math.Cos(rotX), sxr = Math.Sin(rotX), cy = Math.Cos(rotY), syr = Math.Sin(rotY);
    for (int i=0;i<n;i++) for (int j=0;j<segs;j++) {
      double th = 2*Math.PI*j/segs;
      double r = pr[i] * (rMul==null?1:rMul(th, pr[i]));
      double y = py[i] + (yOff==null?0:yOff(pr[i], th, py[i]));
      double x = r*Math.Cos(th), z = r*Math.Sin(th);
      x*=sx; y*=sy; z*=sz;
      double y2 = y*cx - z*sxr, z2 = y*sxr + z*cx; y=y2; z=z2;
      double x3 = x*cy + z*syr, z3 = -x*syr + z*cy; x=x3; z=z3;
      part.P.Add((float)(x+tx)); part.P.Add((float)(y+ty)); part.P.Add((float)(z+tz));
    }
    int rows = closed ? n : n-1;
    for (int i=0;i<rows;i++) for (int j=0;j<segs;j++) {
      int i1=(i+1)%n, j1=(j+1)%segs;
      int a=baseIdx+i*segs+j, b=baseIdx+i1*segs+j, c=baseIdx+i*segs+j1, d=baseIdx+i1*segs+j1;
      part.I.Add(a); part.I.Add(b); part.I.Add(c);
      part.I.Add(c); part.I.Add(b); part.I.Add(d);
    }
  }
  public void Simple(Mat m, double[] pr, double[] py, int segs, double tx, double ty, double tz) {
    Lathe(m, pr, py, segs, null, null, 1,1,1, 0,0, tx,ty,tz, false);
  }
  public void Ellipsoid(Mat m, double cxp, double cyp, double czp, double rx, double ry, double rz, double rotX, double rotY, int segs, Func<double,double,double> rMul) {
    int rings = Math.Max(6, segs/2);
    var pr = new double[rings+1]; var py = new double[rings+1];
    for (int k=0;k<=rings;k++){ double ph = -Math.PI/2 + Math.PI*k/rings; pr[k]=Math.Cos(ph); py[k]=Math.Sin(ph); }
    pr[0]=0; pr[rings]=0;
    Lathe(m, pr, py, segs, rMul, null, rx, ry, rz, rotX, rotY, cxp, cyp, czp, false);
  }
  public void Torus(Mat m, double R, double a, double rotX, double rotY, double tx, double ty, double tz) {
    int k = 16; var pr = new double[k]; var py = new double[k];
    for (int i=0;i<k;i++){ double ph = -Math.PI/2 + 2*Math.PI*i/k; pr[i]=R+a*Math.Cos(ph); py[i]=a*Math.Sin(ph); }
    Lathe(m, pr, py, 48, null, null, 1,1,1, rotX, rotY, tx,ty,tz, true);
  }

  static float[] Normals(Part p) {
    var nrm = new float[p.P.Count];
    for (int t=0;t<p.I.Count;t+=3) {
      int a=p.I[t]*3,b=p.I[t+1]*3,c=p.I[t+2]*3;
      double ux=p.P[b]-p.P[a], uy=p.P[b+1]-p.P[a+1], uz=p.P[b+2]-p.P[a+2];
      double vx=p.P[c]-p.P[a], vy=p.P[c+1]-p.P[a+1], vz=p.P[c+2]-p.P[a+2];
      double nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
      foreach (int q in new[]{a,b,c}) { nrm[q]+=(float)nx; nrm[q+1]+=(float)ny; nrm[q+2]+=(float)nz; }
    }
    for (int i=0;i<nrm.Length;i+=3){ double l=Math.Sqrt(nrm[i]*nrm[i]+nrm[i+1]*nrm[i+1]+nrm[i+2]*nrm[i+2]); if(l<1e-12){nrm[i+1]=1;continue;} nrm[i]/=(float)l;nrm[i+1]/=(float)l;nrm[i+2]/=(float)l; }
    return nrm;
  }
  static string F(double v){ return v.ToString("0.######", CultureInfo.InvariantCulture); }
  static double Lin(double c){ return Math.Pow(c, 2.2); }

  public string Write(string path, string name) {
    var bin = new MemoryStream(); var bw = new BinaryWriter(bin);
    var views = new List<string>(); var accs = new List<string>(); var prims = new List<string>(); var mats = new List<string>();
    double[] gmin = {1e9,1e9,1e9}, gmax = {-1e9,-1e9,-1e9};
    int mi = 0;
    foreach (var m in Mats) {
      var p = Parts[m];
      mats.Add("{\"name\":\""+m.Name+"\",\"pbrMetallicRoughness\":{\"baseColorFactor\":["+F(Lin(m.R))+","+F(Lin(m.G))+","+F(Lin(m.B))+","+F(m.A)+"],\"metallicFactor\":"+F(m.Metal)+",\"roughnessFactor\":"+F(m.Rough)+"}}");
      if (p.I.Count==0) { mi++; continue; }
      var nrm = Normals(p);
      double[] mn={1e9,1e9,1e9}, mx={-1e9,-1e9,-1e9};
      for (int i=0;i<p.P.Count;i++){ int k=i%3; mn[k]=Math.Min(mn[k],p.P[i]); mx[k]=Math.Max(mx[k],p.P[i]); }
      for (int k=0;k<3;k++){ gmin[k]=Math.Min(gmin[k],mn[k]); gmax[k]=Math.Max(gmax[k],mx[k]); }
      int vc = p.P.Count/3;
      long off = bin.Position; foreach (var f in p.P) bw.Write(f);
      views.Add("{\"buffer\":0,\"byteOffset\":"+off+",\"byteLength\":"+(p.P.Count*4)+",\"target\":34962}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5126,\"count\":"+vc+",\"type\":\"VEC3\",\"min\":["+F(mn[0])+","+F(mn[1])+","+F(mn[2])+"],\"max\":["+F(mx[0])+","+F(mx[1])+","+F(mx[2])+"]}");
      int pa = accs.Count-1;
      off = bin.Position; foreach (var f in nrm) bw.Write(f);
      views.Add("{\"buffer\":0,\"byteOffset\":"+off+",\"byteLength\":"+(nrm.Length*4)+",\"target\":34962}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5126,\"count\":"+vc+",\"type\":\"VEC3\"}");
      int na = accs.Count-1;
      off = bin.Position; foreach (var ix in p.I) bw.Write((uint)ix);
      views.Add("{\"buffer\":0,\"byteOffset\":"+off+",\"byteLength\":"+(p.I.Count*4)+",\"target\":34963}");
      accs.Add("{\"bufferView\":"+(views.Count-1)+",\"componentType\":5125,\"count\":"+p.I.Count+",\"type\":\"SCALAR\"}");
      int ia = accs.Count-1;
      prims.Add("{\"attributes\":{\"POSITION\":"+pa+",\"NORMAL\":"+na+"},\"indices\":"+ia+",\"material\":"+mi+"}");
      mi++;
    }
    bw.Flush();
    byte[] binBytes = bin.ToArray();
    string json = "{\"asset\":{\"version\":\"2.0\",\"generator\":\"cardapio-ar\"},\"scene\":0,\"scenes\":[{\"nodes\":[0]}],\"nodes\":[{\"name\":\""+name+"\",\"mesh\":0}],\"meshes\":[{\"name\":\""+name+"\",\"primitives\":["+string.Join(",",prims)+"]}],\"materials\":["+string.Join(",",mats)+"],\"accessors\":["+string.Join(",",accs)+"],\"bufferViews\":["+string.Join(",",views)+"],\"buffers\":[{\"byteLength\":"+binBytes.Length+"}]}";
    byte[] jb = Encoding.UTF8.GetBytes(json);
    int jpad = (4 - jb.Length%4)%4;
    int bpad = (4 - binBytes.Length%4)%4;
    using (var fs = new FileStream(path, FileMode.Create)) using (var w = new BinaryWriter(fs)) {
      int total = 12 + 8 + jb.Length + jpad + 8 + binBytes.Length + bpad;
      w.Write(0x46546C67); w.Write(2); w.Write(total);
      w.Write(jb.Length+jpad); w.Write(0x4E4F534A); w.Write(jb); for(int i=0;i<jpad;i++) w.Write((byte)0x20);
      w.Write(binBytes.Length+bpad); w.Write(0x004E4942); w.Write(binBytes); for(int i=0;i<bpad;i++) w.Write((byte)0);
    }
    return name+": largura "+F((gmax[0]-gmin[0])*100)+" cm, altura "+F((gmax[1]-gmin[1])*100)+" cm, profundidade "+F((gmax[2]-gmin[2])*100)+" cm";
  }
}

public static class Pratos {
  static Func<double,double,double> Wobble(Random r, double amt) {
    double p1=r.NextDouble()*6, p2=r.NextDouble()*6, p3=r.NextDouble()*6;
    return (th, rr) => 1 + amt*(Math.Sin(3*th+p1)*0.5 + Math.Sin(5*th+p2)*0.3 + Math.Sin(11*th+p3)*0.2);
  }

  public static string Burger(string dir) {
    var s = new Scene(7);
    var madeira = s.M("madeira", 0.62,0.42,0.25, 0.75, 0);
    var pao = s.M("pao", 0.80,0.50,0.22, 0.55, 0);
    var carne = s.M("carne", 0.30,0.15,0.08, 0.85, 0);
    var queijo = s.M("queijo", 0.98,0.72,0.15, 0.35, 0);
    var tomate = s.M("tomate", 0.86,0.16,0.10, 0.3, 0);
    var alface = s.M("alface", 0.42,0.70,0.22, 0.5, 0);
    var gergelim = s.M("gergelim", 0.97,0.92,0.78, 0.5, 0);
    // tabua 20 cm
    s.Lathe(madeira, new[]{0,0.098,0.1,0.1,0.098,0}, new[]{0,0,0.002,0.016,0.018,0.018}, 72, null, null,1,1,1,0,0,0,0,0,false);
    double b = 0.018;
    s.Lathe(pao, new[]{0,0.05,0.055,0.057,0.055,0}, new[]{b,b,b+0.003,b+0.009,b+0.015,b+0.016}, 64, Wobble(s.Rng,0.02), null,1,1,1,0,0,0,0,0,false);
    b += 0.015;
    s.Lathe(carne, new[]{0,0.055,0.058,0.059,0.057,0}, new[]{b,b,b+0.004,b+0.011,b+0.017,b+0.018}, 64, Wobble(s.Rng,0.04),
      (r,th,y)=> (r>0.01? 0.0012*Math.Sin(17*th)*(r/0.058) : 0),1,1,1,0,0,0,0,0,false);
    b += 0.018;
    // queijo quadrado derretido (4 lados)
    double[] qr = {0,0.03,0.05,0.062,0.072,0.078,0.078,0.072,0.062,0.05,0.03,0};
    double[] qy = {b,b,b,b,b,b,b+0.003,b+0.003,b+0.003,b+0.003,b+0.003,b+0.003};
    s.Lathe(queijo, qr, qy, 4, null, (r,th,y)=> { double t=Math.Max(0,(r-0.052)/0.026); return -0.016*t*t; }, 1,1,1,0,Math.PI/4,0,0,0,false);
    b += 0.003;
    s.Lathe(tomate, new[]{0,0.046,0.048,0.046,0}, new[]{b,b,b+0.003,b+0.006,b+0.006}, 48, null, null,1,1,1,0,0, 0.012,0,0.005,false);
    b += 0.006;
    s.Lathe(alface, new[]{0,0.03,0.05,0.064,0.068,0.064,0.05,0.03,0}, new[]{b,b,b,b,b+0.002,b+0.004,b+0.004,b+0.004,b+0.004}, 96,
      (th,r)=> 1+0.06*Math.Sin(7*th+1),
      (r,th,y)=> { double t=r/0.068; return t*t*(0.007*Math.Sin(13*th) - 0.004); }, 1,1,1,0,0,0,0,0,false);
    b += 0.004;
    var tr = new[]{0,0.054,0.057,0.056,0.05,0.04,0.025,0};
    var ty = new[]{b,b,b+0.004,b+0.012,b+0.024,b+0.033,b+0.039,b+0.041};
    s.Lathe(pao, tr, ty, 72, Wobble(s.Rng,0.015), null,1,1,1,0,0,0,0,0,false);
    for (int k=0;k<45;k++) {
      double ang = s.Rnd(0,2*Math.PI), rr = Math.Sqrt(s.Rnd(0,1))*0.045;
      // altura da cupula no raio rr (interpolada)
      double h = b+0.041;
      for (int i=tr.Length-1;i>0;i--) if (rr<=tr[i-1] && rr>=tr[i]) { double t=(rr-tr[i])/(tr[i-1]-tr[i]); h = ty[i]+t*(ty[i-1]-ty[i]); }
      s.Ellipsoid(gergelim, rr*Math.Cos(ang), h+0.0003, rr*Math.Sin(ang), 0.0022,0.0009,0.0012, 0, s.Rnd(0,3.14), 8, null);
    }
    return s.Write(Path.Combine(dir,"hamburguer.glb"), "Hamburguer artesanal");
  }

  public static string Pizza(string dir) {
    var s = new Scene(11);
    var forma = s.M("forma", 0.55,0.55,0.57, 0.45, 0.85);
    var massa = s.M("massa", 0.86,0.62,0.34, 0.8, 0);
    var molho = s.M("molho", 0.70,0.12,0.06, 0.45, 0);
    var muss = s.M("mussarela", 0.98,0.94,0.82, 0.4, 0);
    var manj = s.M("manjericao", 0.14,0.42,0.10, 0.35, 0);
    var tom = s.M("tomate", 0.85,0.18,0.10, 0.3, 0);
    s.Lathe(forma, new[]{0,0.185,0.188,0.188,0.183,0}, new[]{0,0,0.002,0.006,0.007,0.004}, 96, null,null,1,1,1,0,0,0,0,0,false);
    double t = 0.004;
    s.Lathe(massa, new[]{0,0.168,0.174,0.177,0.175,0.168,0.158,0.150,0},
                   new[]{t,t,t+0.004,t+0.011,t+0.018,t+0.023,t+0.021,t+0.012,t+0.009}, 128, Wobble(s.Rng,0.012),
                   (r,th,y)=> (r>0.15? 0.002*Math.Sin(9*th+r*80):0),1,1,1,0,0,0,0,0,false);
    s.Lathe(molho, new[]{0.152,0.12,0.06,0}, new[]{t+0.0105,t+0.011,t+0.011,t+0.011}, 96, Wobble(s.Rng,0.02), null,1,1,1,0,0,0,0,0,false);
    for (int k=0;k<11;k++) {
      double ang = k*2*Math.PI/9 + s.Rnd(-0.3,0.3), rr = k<9? s.Rnd(0.06,0.115) : s.Rnd(0,0.03);
      if (k==10) ang += Math.PI;
      double rad = s.Rnd(0.022,0.032);
      s.Ellipsoid(muss, rr*Math.Cos(ang), t+0.012, rr*Math.Sin(ang), rad, 0.0045, rad*s.Rnd(0.8,1.1), 0, s.Rnd(0,3), 24, Wobble(s.Rng,0.08));
    }
    for (int k=0;k<6;k++) {
      double ang = k*2*Math.PI/6 + 0.4, rr = s.Rnd(0.04,0.1);
      s.Ellipsoid(tom, rr*Math.Cos(ang), t+0.0125, rr*Math.Sin(ang), 0.019, 0.0025, 0.019, 0, 0, 24, null);
    }
    for (int k=0;k<7;k++) {
      double ang = k*2*Math.PI/7 + 1.1, rr = s.Rnd(0.02,0.11);
      s.Ellipsoid(manj, rr*Math.Cos(ang), t+0.0175, rr*Math.Sin(ang), 0.021, 0.0016, 0.011, s.Rnd(-0.15,0.15), s.Rnd(0,6.28), 16, null);
    }
    return s.Write(Path.Combine(dir,"pizza.glb"), "Pizza margherita");
  }

  public static string Acai(string dir) {
    var s = new Scene(23);
    var cer = s.M("ceramica", 0.24,0.36,0.42, 0.3, 0);
    var acai = s.M("acai", 0.30,0.07,0.22, 0.35, 0);
    var ban = s.M("banana", 0.97,0.91,0.68, 0.55, 0);
    var mor = s.M("morango", 0.82,0.10,0.14, 0.3, 0);
    var gra = s.M("granola", 0.68,0.46,0.22, 0.85, 0);
    var coco = s.M("coco", 0.98,0.97,0.94, 0.7, 0);
    s.Lathe(cer, new[]{0,0.034,0.036,0.036,0.058,0.073,0.075,0.074,0.071,0.069,0.055,0.032,0},
                 new[]{0,0,0.002,0.006,0.028,0.062,0.07,0.072,0.07,0.063,0.031,0.012,0.012}, 96, null,null,1,1,1,0,0,0,0,0,false);
    // superficie do acai (cupula baixa)
    s.Lathe(acai, new[]{0.0705,0.065,0.05,0.03,0}, new[]{0.063,0.067,0.07,0.072,0.073}, 72, Wobble(s.Rng,0.01),
       (r,th,y)=> 0.0015*Math.Sin(5*th)*Math.Sin(r*90),1,1,1,0,0,0,0,0,false);
    // banana em arco
    for (int k=0;k<6;k++) {
      double ang = -0.6 + k*0.27, rr = 0.045;
      double x = rr*Math.Cos(ang), z = rr*Math.Sin(ang);
      s.Lathe(ban, new[]{0,0.0135,0.0145,0.0135,0}, new[]{0,0,0.0025,0.005,0.005}, 24, null,null,1,1,1, 0.35, -ang, x, 0.07, z, false);
    }
    // morangos (metades)
    for (int k=0;k<4;k++) {
      double ang = 2.2 + k*0.42, rr = 0.043;
      s.Lathe(mor, new[]{0,0.008,0.0115,0.011,0.008,0.004,0}, new[]{0,0,0.004,0.01,0.017,0.022,0.024}, 20, null,null,1,1,0.55, -Math.PI/2+0.25, -ang+Math.PI/2, rr*Math.Cos(ang), 0.074, rr*Math.Sin(ang), false);
    }
    // granola
    for (int k=0;k<70;k++) {
      double ang = s.Rnd(3.9,5.6), rr = s.Rnd(0.022,0.064);
      s.Ellipsoid(gra, rr*Math.Cos(ang), 0.071+s.Rnd(0,0.004), rr*Math.Sin(ang), s.Rnd(0.002,0.0045), s.Rnd(0.0015,0.003), s.Rnd(0.002,0.004), s.Rnd(0,1), s.Rnd(0,6), 8, null);
    }
    // coco ralado no centro
    for (int k=0;k<40;k++) {
      double ang = s.Rnd(0,6.28), rr = Math.Sqrt(s.Rnd(0,1))*0.018;
      s.Ellipsoid(coco, rr*Math.Cos(ang), 0.0735, rr*Math.Sin(ang), 0.0025, 0.0006, 0.0008, 0, s.Rnd(0,6), 6, null);
    }
    return s.Write(Path.Combine(dir,"acai.glb"), "Bowl de acai");
  }

  public static string Cheesecake(string dir) {
    var s = new Scene(31);
    var prato = s.M("prato", 0.96,0.95,0.93, 0.25, 0);
    var base_ = s.M("base", 0.66,0.43,0.22, 0.9, 0);
    var creme = s.M("creme", 0.99,0.94,0.82, 0.6, 0);
    var calda = s.M("calda", 0.50,0.04,0.12, 0.12, 0);
    var framb = s.M("framboesa", 0.82,0.12,0.28, 0.45, 0);
    var mirt = s.M("mirtilo", 0.16,0.16,0.36, 0.35, 0);
    var hort = s.M("hortela", 0.25,0.58,0.22, 0.4, 0);
    s.Lathe(prato, new[]{0,0.07,0.072,0.075,0.118,0.125,0.124,0.116,0.076,0}, new[]{0,0,0.002,0.006,0.014,0.02,0.022,0.018,0.011,0.011}, 96, null,null,1,1,1,0,0,0,0,0,false);
    double y=0.011;
    s.Lathe(base_, new[]{0,0.089,0.091,0.091,0}, new[]{y,y,y+0.002,y+0.012,y+0.012}, 96, Wobble(s.Rng,0.006), null,1,1,1,0,0,0,0,0,false);
    y+=0.012;
    s.Lathe(creme, new[]{0,0.0905,0.0905,0.089,0}, new[]{y,y,y+0.042,y+0.045,y+0.045}, 96, null, null,1,1,1,0,0,0,0,0,false);
    y+=0.045;
    // calda com escorridos pela lateral
    s.Lathe(calda, new[]{0,0.08,0.088,0.0912,0.0915}, new[]{y+0.004,y+0.004,y+0.0035,y+0.001,y-0.003}, 120, null,
      (r,th,yy)=> { if (r<0.09) return 0; double d = Math.Max(0, Math.Sin(7*th)+Math.Sin(3*th+1)*0.6); return -0.012*d*d; },1,1,1,0,0,0,0,0,false);
    // frutas
    for (int k=0;k<16;k++) {
      double ang = s.Rnd(0,6.28), rr = Math.Sqrt(s.Rnd(0.02,1))*0.065;
      s.Ellipsoid(framb, rr*Math.Cos(ang), y+0.011, rr*Math.Sin(ang), 0.0085,0.009,0.0085, 0,0, 14, (th,r)=>1+0.06*Math.Sin(8*th));
    }
    for (int k=0;k<20;k++) {
      double ang = s.Rnd(0,6.28), rr = Math.Sqrt(s.Rnd(0.02,1))*0.07;
      s.Ellipsoid(mirt, rr*Math.Cos(ang), y+0.009, rr*Math.Sin(ang), 0.0055,0.005,0.0055, 0,0, 12, null);
    }
    s.Ellipsoid(hort, 0.006, y+0.021, 0.004, 0.016,0.0015,0.008, 0.3, 0.8, 16, null);
    s.Ellipsoid(hort, -0.004, y+0.022, -0.006, 0.014,0.0015,0.007, -0.3, 2.3, 16, null);
    return s.Write(Path.Combine(dir,"cheesecake.glb"), "Cheesecake de frutas vermelhas");
  }

  public static string Cappuccino(string dir) {
    var s = new Scene(41);
    var louca = s.M("louca", 0.97,0.96,0.94, 0.2, 0);
    var espuma = s.M("espuma", 0.86,0.72,0.52, 0.7, 0);
    var cafe = s.M("cafe", 0.42,0.24,0.12, 0.5, 0);
    var canela = s.M("canela", 0.50,0.30,0.16, 0.9, 0);
    s.Lathe(louca, new[]{0,0.028,0.03,0.031,0.066,0.07,0.069,0.064,0.032,0}, new[]{0,0,0.002,0.004,0.011,0.015,0.017,0.014,0.008,0.008}, 96, null,null,1,1,1,0,0,0,0,0,false);
    s.Lathe(louca, new[]{0,0.024,0.026,0.026,0.038,0.045,0.046,0.045,0.042,0.041,0.035,0},
                   new[]{0.008,0.008,0.009,0.012,0.028,0.058,0.068,0.07,0.068,0.058,0.03,0.02}, 96, null,null,1,1,1,0,0,0,0,0,false);
    s.Torus(louca, 0.016, 0.0045, Math.PI/2, 0, 0.051, 0.043, 0);
    s.Lathe(cafe, new[]{0.0415,0.035}, new[]{0.0615,0.0618}, 72, null, null,1,1,1,0,0,0,0,0,false);
    s.Lathe(espuma, new[]{0.035,0.025,0.012,0}, new[]{0.0618,0.0635,0.0645,0.065}, 72, Wobble(s.Rng,0.05), null,1,1,1,0,0,0,0,0,false);
    for (int k=0;k<60;k++) {
      double ang = s.Rnd(0,6.28), rr = Math.Sqrt(s.Rnd(0,1))*0.022;
      s.Ellipsoid(canela, rr*Math.Cos(ang), 0.0648, rr*Math.Sin(ang), 0.0012,0.0003,0.0012, 0,0, 6, null);
    }
    return s.Write(Path.Combine(dir,"cappuccino.glb"), "Cappuccino");
  }
}
'@
Add-Type -TypeDefinition $code -Language CSharp
[Pratos]::Burger($Out)
[Pratos]::Pizza($Out)
[Pratos]::Acai($Out)
[Pratos]::Cheesecake($Out)
[Pratos]::Cappuccino($Out)
Get-ChildItem $Out | Select-Object Name, Length
