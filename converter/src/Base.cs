// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Readers for the file formats of the original game (BRF resources, DDS pictures, SCO scenes) and small helpers.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;

public class Bone { public int parent; public string name; public double[] R=new double[9]; public double[] t=new double[3]; }
public class Key { public int[] t; public double[] v; }          // v: 4 (rotation) or 3 (position) numbers for each time
public class Anim { public string name; public Key[] bones; public Key root; }
public class Mat { public string name,tex; public uint flags; }
public class Frame { public int t; public float[] p,n; }
public class BMesh {
	public string name,mat; public uint flags; public float[] pos; public int nv,nf;
	public List<int> rigBone=new List<int>(); public List<int[]> rigV=new List<int[]>(); public List<float[]> rigW=new List<float[]>();
	public List<Frame> frames=new List<Frame>(); public int[] vi; public uint[] vc; public float[] vn,uv; public int[] f; }

public class Reader {
	public byte[] b; public int p; public Reader(byte[] x){ b=x; }
	public int I(){ int v=BitConverter.ToInt32(b,p); p+=4; return v; }
	public float F(){ float v=BitConverter.ToSingle(b,p); p+=4; return v; }
	public float[] Fs(int n){ var r=new float[n]; Buffer.BlockCopy(b,p,r,0,4*n); p+=4*n; return r; }
	public int[] Is(int n){ var r=new int[n]; Buffer.BlockCopy(b,p,r,0,4*n); p+=4*n; return r; }
	public string S(){ int n=I(); if(n<0||n>300) throw new Exception("bad text length "+n); string s=Encoding.GetEncoding(28591).GetString(b,p,n); p+=n; return s; }
}

public static class Brf {
	static BMesh Mesh(Reader r,int ver){
		var m=new BMesh(); m.name=r.S(); m.flags=(uint)r.I(); m.mat=r.S(); m.pos=r.Fs(r.I()*3);
		for(int k=r.I();k>0;k--){ int b=r.I(),n=r.I(); var v=new int[n]; var w=new float[n]; for(int i=0;i<n;i++){ v[i]=r.I(); w[i]=r.F(); } m.rigBone.Add(b); m.rigV.Add(v); m.rigW.Add(w); }
		for(int k=r.I();k>0;k--){ var f=new Frame(); f.t=r.I(); f.p=r.Fs(r.I()*3); f.n=r.Fs(r.I()*3); m.frames.Add(f); }
		int c=m.nv=r.I(); m.vi=new int[c]; m.vc=new uint[c]; m.vn=new float[c*3]; m.uv=new float[c*2];
		for(int i=0;i<c;i++){ m.vi[i]=r.I(); m.vc[i]=(uint)r.I(); for(int k=0;k<3;k++) m.vn[i*3+k]=r.F(); if(ver!=0&&(m.flags&0x10000)!=0) r.p+=13; m.uv[i*2]=r.F(); m.uv[i*2+1]=r.F(); if(ver==0) r.p+=8; }
		m.nf=r.I(); m.f=r.Is(m.nf*3); return m; }
	static Key K(Reader r,int d){ int n=r.I(); var k=new Key{t=new int[n],v=new double[n*d]}; for(int i=0;i<n;i++){ k.t[i]=r.I(); for(int j=0;j<d;j++) k.v[i*d+j]=r.F(); } return k; }
	public static void Load(string path,Data d,Action<BMesh> onMesh){
		var r=new Reader(File.ReadAllBytes(path)); int ver=0;
		for(;;){
			string t=r.S(); if(t=="end") break; if(t=="rfver "){ ver=r.I(); continue; }
			if(t=="texture"){ for(int n=r.I();n>0;n--){ r.S(); r.I(); } continue; }
			if(t!="mesh"&&t!="material"&&t!="skeleton"&&t!="skeleton_anim") break; // shaders and collision bodies come last and are not needed
			for(int n=r.I();n>0;n--){
				if(t=="mesh") onMesh(Mesh(r,ver));
				else if(t=="material"){ var m=new Mat(); m.name=r.S(); m.flags=(uint)r.I(); r.S(); m.tex=r.S(); r.S(); r.S(); r.S(); r.S(); r.p+=16; if(d!=null&&!d.mat.ContainsKey(m.name)) d.mat[m.name]=m; }
				else if(t=="skeleton"){ string nm=r.S(); var L=new List<Bone>(); for(int k=r.I();k>0;k--){ var b=new Bone(); b.parent=r.I(); b.name=r.S(); if(ver!=0) r.I(); for(int i=0;i<9;i++) b.R[i]=r.F(); for(int i=0;i<3;i++) b.t[i]=r.F(); L.Add(b); } if(d!=null) d.skel[nm]=L.ToArray(); }
				else { var a=new Anim(); a.name=r.S(); a.bones=new Key[r.I()]; for(int k=0;k<a.bones.Length;k++) a.bones[k]=K(r,4); a.root=K(r,3); if(d!=null&&!d.anim.ContainsKey(a.name)) d.anim[a.name]=a; } } } }
}

public class SObj { public int type,e,m; public string name; public double[] M=new double[9],p=new double[3],s=new double[3]; }

public class Data {
	public string root; public Dictionary<string,BMesh> mesh=new Dictionary<string,BMesh>(); public List<string> order=new List<string>();
	public Dictionary<string,Mat> mat=new Dictionary<string,Mat>(); public Dictionary<string,Anim> anim=new Dictionary<string,Anim>(); public Dictionary<string,Bone[]> skel=new Dictionary<string,Bone[]>();
	Dictionary<string,string> tex=new Dictionary<string,string>(); Dictionary<string,List<string>> family=new Dictionary<string,List<string>>();
	public Dictionary<string,string> props=new Dictionary<string,string>(); public Dictionary<string,List<string>> flora=new Dictionary<string,List<string>>();
	public string P(string rel){ return Path.Combine(root,rel.Replace('/',Path.DirectorySeparatorChar)); }
	public Data(string r){
		root=r;
		foreach(var d in new[]{"TexturesHD","Textures","Modules/Native/Textures"}) if(Directory.Exists(P(d))) foreach(var f in Directory.GetFiles(P(d))) if(Path.GetExtension(f).ToLowerInvariant()==".dds") tex[Path.GetFileNameWithoutExtension(f).ToLowerInvariant()]=f;
		var L=Directory.GetFiles(P("CommonRes"),"*.brf"); Array.Sort(L,(a,b)=>string.CompareOrdinal(a,b));
		foreach(var f in L) try{ Brf.Load(f,this,m=>{ if(!mesh.ContainsKey(m.name)){ mesh[m.name]=m; order.Add(m.name); } }); }catch(Exception e){ Log.Say("skipped "+Path.GetFileName(f)+": "+e.Message); }
		foreach(var n in order){ int i=0; while((i=n.IndexOf('.',i+1))>=0) Fam(n.Substring(0,i)).Add(n); Fam(n).Add(n); }
		foreach(var l in File.ReadAllLines(P("Modules/Native/scene_props.txt"),Encoding.GetEncoding(28591))){ var t=Txt.Split(l); if(t.Length>=4&&t[0].StartsWith("spr_")) props[t[0]]=t[3]; }
		var q=File.ReadAllLines(P("Data/flora_kinds.txt"),Encoding.GetEncoding(28591)).Select(x=>Txt.Split(x)).ToList(); for(int i=1;i<q.Count;){ if(q[i].Length<3) { i++; continue; } string n=q[i][0]; int c=int.Parse(q[i][2]); var k=flora[n]=new List<string>(); i++; for(int z=0;z<c;z++) k.Add(q[i++][0]); while(i<q.Count&&(q[i].Length!=3||!q[i][1].All(char.IsDigit))) i++; } }
	List<string> Fam(string n){ List<string> l; if(!family.TryGetValue(n,out l)) family[n]=l=new List<string>(); return l; }
	public string TexPath(string n){ n=n.ToLowerInvariant(); if(n.EndsWith(".dds")) n=n.Substring(0,n.Length-4); string p; return tex.TryGetValue(n,out p)?p:null; }
	public Mat MatOf(string n){ Mat m; return mat.TryGetValue(n,out m)?m:new Mat{name=n,tex="none"}; }
	public static string TexKey(Mat m){ return m.tex.ToLowerInvariant().Replace(".dds",""); }
	List<BMesh> AtLod(string name,int l){
		var o=new List<BMesh>(); List<string> fam; if(!family.TryGetValue(name,out fam)) return o;
		foreach(var k in fam){ int ln=0; bool ok=true; foreach(var q in k.Substring(name.Length).Split('.').Skip(1)){ int v; if(q.StartsWith("lod")&&q.Length>3&&q.Substring(3).All(char.IsDigit)) ln=int.Parse(q.Substring(3)); else if(q.Length==0||!q.All(char.IsDigit)) ok=false; else v=0; } if(ok&&ln==l&&mesh[k].nf>0) o.Add(mesh[k]); }
		return o; }
	/// all parts of an object at a level of detail; falls back to the next finer one
	public List<BMesh> Parts(string name,int lod=0){ for(int l=lod;l>=0;l--){ var o=AtLod(name,l); if(o.Count>0) return o; } return new List<BMesh>(); }
	public List<SObj> Scene(string name){
		var r=new Reader(File.ReadAllBytes(P("Modules/Native/SceneObj/"+name+".sco"))); if((uint)r.I()!=0xfffffd33) throw new Exception("unknown scene format: "+name); r.I(); int n=r.I(); var o=new List<SObj>();
		for(;n>0;n--){ var s=new SObj(); s.type=r.I(); r.I(); r.I(); for(int i=0;i<9;i++) s.M[i]=r.F(); for(int i=0;i<3;i++) s.p[i]=r.F(); s.name=r.S(); s.e=r.I(); s.m=r.I(); for(int i=0;i<3;i++) s.s[i]=r.F(); o.Add(s); }
		return o; }
	public Img Pic(string t,int size=512,bool opaque=true){ string p=TexPath(t); if(p==null){ Log.Say("missing picture: "+t); return Img.Fill(size,size,160,160,160,160); } var a=Dds.Load(p,size); if(opaque) for(int i=3;i<a.d.Length;i+=4) a.d[i]=255; return a; }
}

public static class Txt {
	public static string[] Split(string l){ return l.Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries); }
	public static double D(string s){ return double.Parse(s,System.Globalization.CultureInfo.InvariantCulture); }
	/// language file "id|text"; an empty table when that language is not installed
	public static Dictionary<string,string> Csv(string p){ var d=new Dictionary<string,string>(); if(File.Exists(p)) foreach(var l in File.ReadAllLines(p,Encoding.UTF8)){ int i=l.IndexOf('|'); if(i>0) d[l.Substring(0,i)]=l.Substring(i+1).Trim(); } return d; }
}

public static class Log { public static Action<string> Out=s=>Console.WriteLine(s); static object lk=new object(); public static List<string> All=new List<string>(); public static void Say(string s){ lock(lk){ All.Add(s); Out(s); } } }

/// the random numbers of numpy's RandomState (Mersenne Twister), so that every PC builds exactly the same world
public class Rnd {
	uint[] m=new uint[624]; int i=624; bool has; double g;
	public Rnd(uint s){ for(int k=0;k<624;k++){ m[k]=s; s=1812433253u*(s^(s>>30))+(uint)k+1; } }
	public uint U(){ if(i>=624){ for(int k=0;k<624;k++){ uint y=(m[k]&0x80000000u)|(m[(k+1)%624]&0x7fffffffu); m[k]=m[(k+397)%624]^(y>>1)^((y&1)!=0?0x9908b0dfu:0); } i=0; } uint x=m[i++]; x^=x>>11; x^=(x<<7)&0x9d2c5680u; x^=(x<<15)&0xefc60000u; return x^(x>>18); }
	public double D(){ uint a=U()>>5,b=U()>>6; return (a*67108864.0+b)/9007199254740992.0; }
	public double Uni(double a,double b){ return a+(b-a)*D(); }
	public int Int(int n){ uint r=(uint)n-1; if(r==0) return 0; uint k=r; k|=k>>1;k|=k>>2;k|=k>>4;k|=k>>8;k|=k>>16; uint v; do v=U()&k; while(v>r); return (int)v; }
	public double Gauss(){ if(has){ has=false; return g; } double a,b,r; do{ a=2*D()-1; b=2*D()-1; r=a*a+b*b; }while(r>=1||r==0); double f=Math.Sqrt(-2*Math.Log(r)/r); g=f*a; has=true; return f*b; }
	public double Gamma(double s){ double b=s-1/3.0,c=1/Math.Sqrt(9*b); for(;;){ double x,v; do{ x=Gauss(); v=1+c*x; }while(v<=0); v=v*v*v; double u=D(); if(u<1-.0331*(x*x)*(x*x)) return b*v; if(Math.Log(u)<.5*x*x+b*(1-v+Math.Log(v))) return b*v; } }
	public void Shuffle<T>(IList<T> a){ for(int k=a.Count-1;k>0;k--){ int j=Int(k+1); T t=a[j]; a[j]=a[k]; a[k]=t; } }
	public int[] Perm(int n){ var a=Enumerable.Range(0,n).ToArray(); Shuffle(a); return a; }
}
