// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Characters, weapons, horses, animations, menus and battle maps.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks; using System.Xml;

public class Flat { public double[] P,N,U; public int[] F; public int n{ get{ return P.Length/3; } } }

public class Geo {
	List<double> P=new List<double>(),N=new List<double>(),U=new List<double>(),W=new List<double>(); List<int> B=new List<int>(),F=new List<int>(); int n;
	public void Add(Flat a,int[] b,double[] w){ foreach(int f in a.F) F.Add(f+n); P.AddRange(a.P); N.AddRange(a.N); U.AddRange(a.U); B.AddRange(b); W.AddRange(w); n+=a.n; }
	public void Add(Flat a,int bone){ var b=new int[a.n*3]; var w=new double[a.n*3]; for(int i=0;i<a.n;i++){ b[i*3]=bone; w[i*3]=1; } Add(a,b,w); }
	public double MaxY(){ double m=-1e9; for(int i=1;i<P.Count;i+=3) m=Math.Max(m,P[i]); return m; }
	static double R(double v){ return Math.Round(v,MidpointRounding.ToEven); }
	public static short S(double v){ return (short)Math.Max(-32767,Math.Min(32767,R(v))); }
	public static void Normal(BinaryWriter w,double x,double y,double z){ double l=Math.Sqrt(x*x+y*y+z*z)+1e-9; w.Write((sbyte)R(x/l*127)); w.Write((sbyte)R(y/l*127)); w.Write((sbyte)R(z/l*127)); w.Write((sbyte)0); }
	public static byte[] Save(IList<Geo> L){
		var m=new MemoryStream(); var w=new BinaryWriter(m); w.Write(L.Count); foreach(var g in L){ w.Write(g.n); w.Write(g.F.Count); }
		foreach(var g in L){ if(g.n>65535) throw new Exception("model too large");
			for(int i=0;i<g.n;i++){ for(int k=0;k<3;k++) w.Write(S(g.P[i*3+k]*8192)); w.Write((short)0); Normal(w,g.N[i*3],g.N[i*3+1],g.N[i*3+2]); w.Write((ushort)(int)R(g.U[i*2]*4096)); w.Write((ushort)(int)R(g.U[i*2+1]*4096));
				int b=(int)R(g.W[i*3+1]*255),c=(int)R(g.W[i*3+2]*255),a=255-b-c; int b0=g.B[i*3]; w.Write((byte)(b0*3)); w.Write((byte)((b>0?g.B[i*3+1]:b0)*3)); w.Write((byte)((c>0?g.B[i*3+2]:b0)*3)); w.Write((byte)0); w.Write((byte)a); w.Write((byte)b); w.Write((byte)c); w.Write((byte)0); }
			foreach(int f in g.F) w.Write((ushort)f); while(m.Length%4!=0) w.Write((byte)0); }
		return m.ToArray(); }
}

public partial class Conv {
	public Data D; public SortedDictionary<string,byte[]> Out=new SortedDictionary<string,byte[]>(StringComparer.Ordinal); object lk=new object();
	public Dictionary<string,bool> mtex=new Dictionary<string,bool>();        // pictures used by maps, true: with see-through parts
	Bone[] SK,HK; double[][] RH,RHo;
	public Conv(Data d){ D=d; SK=d.skel["skel_human"]; HK=d.skel["skel_horse"]; RH=Rest(SK); RHo=Rest(HK); }
	public void File_(string n,byte[] b){ lock(lk) Out[n]=b; }
	void Tex(string n,Img a,int f,bool mip=true){ File_(n+".t3x",T3x.Make(a,f,mip)); }
	void UseTex(string t,bool al){ lock(lk){ bool o; mtex.TryGetValue(t,out o); mtex[t]=o||al; } }
	// 3x4 matrices as 12 numbers, row by row
	static double[] Mul(double[] a,double[] b){ var o=new double[12]; for(int i=0;i<3;i++) for(int j=0;j<4;j++) o[i*4+j]=a[i*4]*b[j]+a[i*4+1]*b[4+j]+a[i*4+2]*b[8+j]+(j==3?a[i*4+3]:0); return o; }
	static double[][] Rest(Bone[] sk){ var G=new double[sk.Length][]; for(int i=0;i<sk.Length;i++){ var b=sk[i]; var M=new double[12]; for(int r=0;r<3;r++){ for(int c=0;c<3;c++) M[r*4+c]=b.R[c*3+r]; M[r*4+3]=b.t[r]; } G[i]=b.parent<0?M:Mul(G[b.parent],M); } return G; }
	static double[] Inv(double[] m){ double a=m[0],b=m[1],c=m[2],d=m[4],e=m[5],f=m[6],g=m[8],h=m[9],i=m[10],q=1/(a*(e*i-f*h)-b*(d*i-f*g)+c*(d*h-e*g)); var o=new[]{(e*i-f*h)*q,(c*h-b*i)*q,(b*f-c*e)*q,0,(f*g-d*i)*q,(a*i-c*g)*q,(c*d-a*f)*q,0,(d*h-e*g)*q,(b*g-a*h)*q,(a*e-b*d)*q,0}; for(int r=0;r<3;r++) o[r*4+3]=-(o[r*4]*m[3]+o[r*4+1]*m[7]+o[r*4+2]*m[11]); return o; }
	public static void At(double[] M,double[] v,int i,bool move){ double x=v[i],y=v[i+1],z=v[i+2]; for(int r=0;r<3;r++) v[i+r]=M[r*4]*x+M[r*4+1]*y+M[r*4+2]*z+(move?M[r*4+3]:0); }
	public static Flat FlatOf(BMesh m,float[] pos=null){ var p=pos??m.pos; var o=new Flat{P=new double[m.nv*3],N=new double[m.nv*3],U=new double[m.nv*2],F=(int[])m.f.Clone()}; for(int i=0;i<m.nv;i++){ for(int k=0;k<3;k++){ o.P[i*3+k]=p[m.vi[i]*3+k]; o.N[i*3+k]=m.vn[i*3+k]; } o.U[i*2]=m.uv[i*2]; o.U[i*2+1]=m.uv[i*2+1]; } return o; }
	/// the three strongest bones of every corner
	static void Weights(BMesh m,out int[] B,out double[] W){
		int n=m.pos.Length/3; var a=new double[n,28]; for(int k=0;k<m.rigBone.Count;k++) for(int i=0;i<m.rigV[k].Length;i++) a[m.rigV[k][i],m.rigBone[k]]+=m.rigW[k][i];
		B=new int[m.nv*3]; W=new double[m.nv*3]; for(int i=0;i<m.nv;i++){ int v=m.vi[i]; double s=0; for(int k=0;k<3;k++){ int b=-1; for(int j=0;j<28;j++){ bool used=false; for(int q=0;q<k;q++) used|=B[i*3+q]==j; if(!used&&(b<0||a[v,j]>a[v,b])) b=j; } B[i*3+k]=b; W[i*3+k]=a[v,b]; s+=a[v,b]; } s=Math.Max(s,1e-6); for(int k=0;k<3;k++) W[i*3+k]/=s; } }
	static void Mirror(Flat a){ for(int i=0;i<a.n;i++){ a.P[i*3]*=-1; a.N[i*3]*=-1; a.U[i*2]=1-a.U[i*2]; } for(int i=0;i<a.F.Length;i+=3){ int t=a.F[i]; a.F[i]=a.F[i+2]; a.F[i+2]=t; } }
	static void OnBone(Flat a,double[] M){ for(int i=0;i<a.n;i++){ At(M,a.P,i*3,true); At(M,a.N,i*3,false); } }
	static double Median(IEnumerable<double> e){ var a=e.ToArray(); Array.Sort(a); int n=a.Length; return n%2==1?a[n/2]:(a[n/2-1]+a[n/2])/2; }
	static void Shift(double[] U){ for(int c=0;c<2;c++){ double m=1e9; for(int i=c;i<U.Length;i+=2) m=Math.Min(m,U[i]); m=Math.Floor(m); for(int i=c;i<U.Length;i+=2) U[i]-=m; } }

	// ---------------------------------------------------------------- characters: one picture for clothes, helmet, face, boots and hands
	static readonly Dictionary<string,int[]> RECT=new Dictionary<string,int[]>{{"armor",new[]{0,0,256,256}},{"helm",new[]{256,0,128,128}},{"face",new[]{384,0,128,128}},{"boot",new[]{256,128,128,128}},{"hand",new[]{384,128,128,128}}};
	static void Fit(Flat a,int[] r){ for(int c=0;c<2;c++){ var v=new double[a.n]; for(int i=0;i<a.n;i++) v[i]=a.U[i*2+c]; double m=Math.Floor(Median(v)); for(int i=0;i<a.n;i++){ double u=Math.Min(Math.Max(v[i]-m,.004),.996); a.U[i*2+c]=c==0?(r[0]+u*r[2])/512:1-(r[1]+(1-u)*r[3])/256; } } }
	static void OneColour(Flat a,double u,double v){ for(int i=0;i<a.n;i++){ a.U[i*2]=u; a.U[i*2+1]=v; } }
	Flat Rigid(BMesh m,int bone,string k,bool mirror){ var a=FlatOf(m,k=="hand"&&m.frames.Count>1?m.frames[1].p:null); if(mirror) Mirror(a); OnBone(a,RH[bone]); Fit(a,RECT[k]); return a; }
	void AddRig(Geo g,BMesh m,string k){ var a=FlatOf(m); int[] B; double[] W; if(m.rigBone.Count>0) Weights(m,out B,out W); else { B=new int[a.n*3]; W=new double[a.n*3]; for(int i=0;i<a.n;i++) W[i*3]=1; } Fit(a,RECT[k]); g.Add(a,B,W); }
	Img TexOf(BMesh m,int s){ return D.Pic(D.MatOf(m.mat).tex,s); }
	List<BMesh> Need(string n,int lod){ var q=D.Parts(n,lod); if(q.Count==0) Log.Say("missing model: "+n); return q; }
	public void Outfit(string name,string armor,string boots,string helm,string glove,string face){
		var A=Img.Fill(512,256,0,0,0,255); Action<string,Img> put=(k,im)=>{ var r=RECT[k]; A.Put(im.Resize(r[2],r[3]),r[0],r[1]); }; var geos=new List<Geo>();
		for(int lod=0;lod<4;lod++){
			var g=new Geo(); foreach(var z in new[]{new[]{armor,"armor"},new[]{boots,"boot"}}){ var ms=Need(z[0],lod); foreach(var m in ms) AddRig(g,m,z[1]); if(lod==0&&ms.Count>0) put(z[1],TexOf(ms[0],256)); }
			var hm=Need(helm,lod); foreach(var m in hm) g.Add(Rigid(m,9,"helm",false),9);
			if(lod==0){ if(hm.Count>0) put("helm",TexOf(hm[0],512)); put("face",D.Pic(face,256)); g.Add(Rigid(D.mesh["male_head"],9,"face",false),9); g.Add(Rigid(D.mesh["male_head"],9,"face",true),9); }
			else { BMesh hd; if(D.mesh.TryGetValue("male_head.lod"+lod,out hd)){ var a=Rigid(hd,9,"face",false); OneColour(a,(384+64)/512.0,1-40/256.0); g.Add(a,9); } }
			foreach(var s in new[]{"L","R"}){ int b=s=="L"?13:18; if(lod>=1){ var a=Rigid(D.mesh["m_hand"+s+".lod"+Math.Min(lod,2)],b,"hand",false); OneColour(a,(384+36)/512.0,1-(128+100)/256.0); g.Add(a,b); continue; }
				var ms=D.Parts(glove=="hand"?"m_hand"+s:glove+"_"+s,0); if(ms.Count==0) ms=Need("m_hand"+s,0); foreach(var m in ms) g.Add(Rigid(m,b,"hand",false),b); if(s=="L") put("hand",TexOf(ms[0],256)); }
			geos.Add(g); }
		File_("o_"+name+".msh",Geo.Save(geos)); Tex("o_"+name,A,T3x.ETC1); }
	/// the woman from the tavern: long dress, boots, hair
	public void Woman(){
		var A=Img.Fill(512,256,0,0,0,255); Action<string,Img> put=(k,im)=>{ var r=RECT[k]; A.Put(im.Resize(r[2],r[3]),r[0],r[1]); }; var g=new Geo();
		foreach(var z in new[]{new[]{"green_dress","armor"},new[]{"leather_boots_a","boot"}}){ var ms=Need(z[0],0); foreach(var m in ms) AddRig(g,m,z[1]); put(z[1],TexOf(ms[0],256)); }
		var hr=Need("woman_hair_p",0); foreach(var m in hr) g.Add(Rigid(m,9,"helm",false),9); put("helm",Tint(TexOf(hr[0],256),new double[]{104,60,34}));
		g.Add(Rigid(D.mesh["female_head"],9,"face",false),9); g.Add(Rigid(D.mesh["female_head"],9,"face",true),9); put("face",D.Pic("womanface_b",256));
		foreach(var s in new[]{"L","R"}) foreach(var m in Need("m_hand"+s,0)) g.Add(Rigid(m,s=="L"?13:18,"hand",false),s=="L"?13:18); put("hand",TexOf(D.Parts("m_handL")[0],256));
		File_("o_wirtin.msh",Geo.Save(new[]{g})); Tex("o_wirtin",A,T3x.ETC1); }
	public static Img Tint(Img a,double[] c){ var o=new Img(a.w,a.h); double m=0; int n=a.w*a.h; for(int i=0;i<n;i++) m+=(a.d[i*4]+a.d[i*4+1]+a.d[i*4+2])/3.0; m=Math.Max(1,m/n); for(int i=0;i<n;i++){ double l=(a.d[i*4]+a.d[i*4+1]+a.d[i*4+2])/3.0/m; for(int k=0;k<3;k++) o.d[i*4+k]=(byte)Math.Min(255,l*c[k]); o.d[i*4+3]=a.d[i*4+3]; } return o; }

	// ---------------------------------------------------------------- weapons, shields, horses
	public void Weapon(string n,HashSet<string> used){
		var geos=new List<Geo>(); string tx=null; for(int lod=0;lod<3;lod++){ var ms=Need(n,lod); if(ms.Count==0) return; var g=new Geo(); foreach(var m in ms){ string t=Data.TexKey(D.MatOf(m.mat)); if(tx==null) tx=t; if(t==tx) g.Add(FlatOf(m),0); } geos.Add(g); }
		lock(used) used.Add(tx); File_("w_"+n+".msh",Geo.Save(geos)); }
	public void Horse(string n){
		var geos=new List<Geo>(); string tx=null; for(int lod=0;lod<4;lod++){ var g=new Geo(); foreach(var m in Need(n,lod)){ int[] B; double[] W; Weights(m,out B,out W); g.Add(FlatOf(m),B,W); if(lod==0) tx=D.MatOf(m.mat).tex; } geos.Add(g); }
		Tex("h_"+n,D.Pic(tx,256).Resize(256,256),T3x.ETC1); File_("h_"+n+".msh",Geo.Save(geos)); }

	// ---------------------------------------------------------------- animations, 20 poses a second
	static double[] KeyAt(Key b,int d,double t){
		var o=new double[d]; if(b.t.Length==0) return o; int i=0; while(i<b.t.Length&&b.t[i]<=t) i++; i=Math.Max(0,i-1); int j=Math.Min(i+1,b.t.Length-1); if(j==i){ Array.Copy(b.v,i*d,o,0,d); return o; }
		double f=Math.Min(1,Math.Max(0,(t-b.t[i])/(double)(b.t[j]-b.t[i]))),s=1; if(d==4){ double q=0; for(int k=0;k<4;k++) q+=b.v[i*4+k]*b.v[j*4+k]; if(q<0) s=-1; } for(int k=0;k<d;k++) o[k]=b.v[i*d+k]*(1-f)+s*b.v[j*d+k]*f; return o; }
	public void Anims(string[][] CL){
		var body=new MemoryStream(); var bw=new BinaryWriter(body); var m=new MemoryStream(); var w=new BinaryWriter(m); int bas=16+CL.Length*28; w.Write(new[]{(byte)'A',(byte)'N',(byte)'I',(byte)'M'}); w.Write(CL.Length); w.Write(0L);
		foreach(var c in CL){
			var A=D.anim[c[1]]; int a=int.Parse(c[2]),b=int.Parse(c[3]),nb=A.bones.Length; double dur=Txt.D(c[4]); int nf=Math.Max(2,Math.Min(Math.Abs(b-a)+1,(int)Math.Round(dur*20,MidpointRounding.ToEven)+1)); var nm=new byte[12]; System.Text.Encoding.ASCII.GetBytes(c[0]).CopyTo(nm,0);
			w.Write(nm); w.Write((ushort)nb); w.Write((ushort)nf); w.Write((float)dur); w.Write(int.Parse(c[5])); w.Write((int)(bas+body.Length)); double[][] prev=null;
			for(int f=0;f<nf;f++){ double t=a+(b-a)*(double)f/(nf-1); var rt=KeyAt(A.root,3,t); for(int k=0;k<3;k++) bw.Write(Geo.S(rt[k]*8192)); bw.Write((short)0); var q=new double[nb][];
				for(int i=0;i<nb;i++){ q[i]=KeyAt(A.bones[i],4,t); double l=Math.Sqrt(q[i].Sum(x=>x*x)); if(prev!=null){ double s=0; for(int k=0;k<4;k++) s+=q[i][k]*prev[i][k]; if(s<0) l=-l; } for(int k=0;k<4;k++){ q[i][k]/=l; bw.Write((short)Math.Round(q[i][k]*32767,MidpointRounding.ToEven)); } } prev=q; } }
		w.Write(body.ToArray()); File_("anims.bin",m.ToArray());
		m=new MemoryStream(); w=new BinaryWriter(m); foreach(var z in new[]{Tuple.Create(SK,RH),Tuple.Create(HK,RHo)}){ w.Write(z.Item1.Length); for(int i=0;i<z.Item1.Length;i++){ w.Write(z.Item1[i].parent); foreach(double v in z.Item1[i].t) w.Write((float)v); foreach(double v in Inv(z.Item2[i])) w.Write((float)v); } } File_("skel.bin",m.ToArray()); }

	// ---------------------------------------------------------------- menus and letters
	void Full(string n,string t,int w,int h,int W,int H,double cx,double cy){ var o=Img.Fill(W,H,0,0,0,255); o.Put(D.Pic(t,1024).Cover(w,h,cx,cy),0,0); Tex(n,o,T3x.RGB565,false); }
	public void Ui(){
		Full("ui_title","loadscreen",400,240,512,256,.5,.3); Full("ui_menu","main_menu_nord",320,240,512,256,.75,.2); Full("ui_win","pic_victory",256,256,256,256,.5,.5); Full("ui_lose","pic_defeat",256,256,256,256,.5,.5);
		var b=D.Pic("banners_kingdoms",1024); var o=Img.Fill(512,128,0,0,0,255); int[] R={1,0,0,0,0,1},C={1,1,2,0,3,0}; for(int i=0;i<6;i++) o.Put(b.Crop(C[i]*220,R[i]*512,215,500).Resize(64,128),i*64,0); Tex("ui_banners",o,T3x.RGB565,false);
		var F=Dds.Load(D.TexPath("font"),2048); var x=new XmlDocument(); x.Load(D.P("Data/font_data.xml")); double s=.27; o=Img.Fill(512,256,255,255,255,0); int px=1,py=1,rowh=0; var tab=new Dictionary<int,double[]>();
		foreach(XmlElement c in x.GetElementsByTagName("character")){ int k=int.Parse(c.GetAttribute("code")); if(k>255) continue; Func<string,double> g=n=>{ var v=c.GetAttribute(n); return v==""?0:Txt.D(v); }; double w=g("w")-g("u"),h=g("h")-g("v"); if(w<=0){ tab[k]=new double[]{0,0,0,0,0,0,g("postshift")*s}; continue; }
			int W=Math.Max(1,(int)Math.Ceiling(w*s)),H=Math.Max(1,(int)Math.Ceiling(h*s)); if(px+W+1>512){ px=1; py+=rowh+1; rowh=0; } if(py+H>255){ Log.Say("too many letters"); break; }
			var a=F.Crop((int)g("u"),(int)g("v"),(int)g("w")-(int)g("u"),(int)g("h")-(int)g("v")).Resize(W,H); for(int i=3;i<a.d.Length;i+=4){ a.d[i]=(byte)Math.Min(255,a.d[i]*1.55); a.d[i-1]=a.d[i-2]=a.d[i-3]=255; } o.Put(a,px,py);
			tab[k]=new double[]{px,py,W,H,g("preshift")*s,-g("yadjust")*s,g("postshift")*s}; px+=W+1; rowh=Math.Max(rowh,H); }
		var m=new MemoryStream(); var bw=new BinaryWriter(m); for(int k=0;k<256;k++){ double[] t; if(!tab.TryGetValue(k,out t)) t=new double[7]; for(int i=0;i<4;i++) bw.Write((short)t[i]); for(int i=4;i<7;i++) bw.Write((float)t[i]); } File_("font.bin",m.ToArray()); Tex("ui_font",o,T3x.A8,false); }
	public void Event(string p){ Full("p_"+p,"pic_"+p,256,256,256,256,.5,.5); }

	// ---------------------------------------------------------------- battle maps
	class Part { public double[] V,U,C; public int[] F; }
	class Bat { public string t; public bool al,small; public List<Part> L=new List<Part>(); }
	static readonly double[] SUN=Unit(.45,-.5,.74); static double[] Unit(double x,double y,double z){ double l=Math.Sqrt(x*x+y*y+z*z); return new[]{x/l,y/l,z/l}; }
	static readonly string[] SKIP={"barrier_1","barrier_2","barrier_4","barrier_8","ramp","light","torch","smoke","sound","fire","fan","barrier_box","barrier_cap"},SMALL={"cabbage","squash","basket","sack","bucket","straw","broom","bread","fish","net","mat_","plate","chair","bowl","wood_"};
	static readonly HashSet<string> TREES1=new HashSet<string>{"basak","aspen","oak","plane","palm"};
	static double Clip(double v,double a,double b){ return v<a?a:v>b?b:v; }
	static double[] Grad(double[] H,int n,double cs,bool x){ var o=new double[n*n]; for(int j=0;j<n;j++) for(int i=0;i<n;i++){ int k=x?i:j,a=Math.Max(0,k-1),b=Math.Min(n-1,k+1); o[j*n+i]=((x?H[j*n+b]:H[b*n+i])-(x?H[j*n+a]:H[a*n+i]))/((b-a)*cs); } return o; }
	static byte[] PackBits(bool[] G,int gn){ int st=(gn+7)/8; var o=new byte[st*gn]; for(int y=0;y<gn;y++) for(int x=0;x<gn;x++) if(G[y*gn+x]) o[y*st+x/8]|=(byte)(1<<(x&7)); return o; }
	public void Map(string name,string scn,double size,string ground,string sky,double[] tint,double[] fog,bool arena,HashSet<string> drop){
		var O=D.Scene(scn); var fl=O.Where(o=>o.type==4).ToList(); var pr=O.Where(o=>o.type==0).ToList(); double half=size/2; double[] C={Median(pr.Select(o=>o.p[0])),Median(pr.Select(o=>o.p[1]))},org={C[0]-half,C[1]-half}; int n=(int)(size/3)+1; double cs=size/(n-1);
		var H=new double[n*n];
		if(arena){ double b=(float)Median(pr.Where(o=>o.name.Contains("barrier")||o.name.Contains("palisade")).Select(o=>o.p[2])); for(int i=0;i<H.Length;i++) H[i]=b-1.95+1.75; }
		else { // the ground follows the feet of all plants
			int m=fl.Count; var gx=new double[m]; var gy=new double[m]; for(int k=0;k<m;k++){ gx[k]=(fl[k].p[0]-org[0])/cs; gy[k]=(fl[k].p[1]-org[1])/cs; } var T=new double[n*n]; var W=new double[n*n];
			Parallel.For(0,n,j=>{ for(int i=0;i<n;i++){ double a=0,b=0; for(int k=0;k<m;k++){ double dx=i-gx[k],dy=j-gy[k],d=dx*dx+dy*dy,w=1/(d*Math.Sqrt(d)+.5); a+=w*fl[k].p[2]; b+=w; } H[j*n+i]=a/b; } });
			for(int k=0;k<m;k++) if(Math.Min(gx[k],gy[k])>=0&&Math.Max(gx[k],gy[k])<=n-1){ int z=(int)Math.Round(gy[k],MidpointRounding.ToEven)*n+(int)Math.Round(gx[k],MidpointRounding.ToEven); T[z]+=fl[k].p[2]; W[z]++; }
			for(int it=0;it<300;it++){ var Q=new double[n*n]; for(int j=0;j<n;j++) for(int i=0;i<n;i++){ double A=(H[Math.Max(0,j-1)*n+i]+H[Math.Min(n-1,j+1)*n+i]+H[j*n+Math.Max(0,i-1)]+H[j*n+Math.Min(n-1,i+1)])/4; int z=j*n+i; Q[z]=W[z]>0?.4*A+.6*T[z]/W[z]:A; } H=Q; } }
		Func<double,double,double> hz=(x,y)=>{ double u=Clip((x-org[0])/cs,0,n-1.001),v=Clip((y-org[1])/cs,0,n-1.001); int i=(int)u,j=(int)v; double a=u-i,b=v-j; return (H[j*n+i]*(1-a)+H[j*n+i+1]*a)*(1-b)+(H[(j+1)*n+i]*(1-a)+H[(j+1)*n+i+1]*a)*b; };
		int gn=(int)(size*2); var G=new bool[gn*gn]; var bats=new List<Bat>(); var bi=new Dictionary<string,Bat>();
		Func<string,bool,string,bool,Bat> bat=(t,al,cell,small)=>{ string k=t+"|"+al+"|"+cell+"|"+small; Bat b; if(!bi.TryGetValue(k,out b)){ b=new Bat{t=t,al=al,small=small}; bi[k]=b; bats.Add(b); } return b; };
		Action<string,SObj,bool,bool> put=(mn,o,small,isfl)=>{
			int k=0; var ms=D.Parts(mn,0); int tri=ms.Sum(m=>m.nf),lim=isfl?350:700; while(tri>lim&&k<3){ var q=D.Parts(mn,k+1); int qt=q.Sum(m=>m.nf); if(q.Count>0&&qt==tri&&k>0) break; k++; if(q.Count>0){ ms=q; tri=qt; } } if(ms.Count==0) return;
			double ext=0; for(int c=0;c<3;c++){ double lo=1e9,hi=-1e9; foreach(var m in ms) for(int i=c;i<m.pos.Length;i+=3){ lo=Math.Min(lo,m.pos[i]); hi=Math.Max(hi,m.pos[i]); } ext=Math.Max(ext,(hi-lo)*o.s[c]); }
			foreach(var m in ms){ var mt=D.MatOf(m.mat); string t=Data.TexKey(mt); if(D.TexPath(t)==null) continue; bool al=(mt.flags&0xF000)!=0; var a=FlatOf(m); Place(a,o); var c=new double[a.n*3];
				for(int i=0;i<a.n;i++){ double l=al?.95:.52+.6*Clip(a.N[i*3]*SUN[0]+a.N[i*3+1]*SUN[1]+a.N[i*3+2]*SUN[2],0,1)+.08*a.N[i*3+2]; uint cc=m.vc[i]; for(int q=0;q<3;q++) c[i*3+q]=Clip(l*tint[q]*255,0,255)*(.35+.65*((cc>>(16-8*q))&255)/255.0); }
				UseTex(t,al); Shift(a.U); bat(t,al,(int)((o.p[0]-org[0])/40)+","+(int)((o.p[1]-org[1])/40),small).L.Add(new Part{V=a.P,U=a.U,C=c,F=a.F});
				if(!isfl&&ext>.9) for(int f=0;f<a.F.Length;f+=3){ var X=new double[3]; var Y=new double[3]; var Z=new double[3]; for(int q=0;q<3;q++){ X[q]=a.P[a.F[f]*3+q]; Y[q]=a.P[a.F[f+1]*3+q]-X[q]; Z[q]=a.P[a.F[f+2]*3+q]-X[q]; }
					int s=(int)Math.Min(60,Math.Max(Math.Sqrt(Y[0]*Y[0]+Y[1]*Y[1]+Y[2]*Y[2]),Math.Sqrt(Z[0]*Z[0]+Z[1]*Z[1]+Z[2]*Z[2]))/.3+2);
					for(int v=0;v<s;v++) for(int u=0;u<s;u++){ double fu=u/(double)(s-1),fv=v/(double)(s-1); if(fu+fv>1.0001) continue; double x=X[0]+Y[0]*fu+Z[0]*fv,y=X[1]+Y[1]*fu+Z[1]*fv,h=X[2]+Y[2]*fu+Z[2]*fv-hz(x,y); if(h<=.45||h>=1.7) continue; int gx=(int)((x-org[0])*2),gy=(int)((y-org[1])*2); if(gx>=0&&gy>=0&&gx<gn&&gy<gn) G[gy*gn+gx]=true; } } } };
		foreach(var o in O){ if(drop!=null&&drop.Contains(o.name)) continue; if(Math.Max(Math.Abs(o.p[0]-C[0]),Math.Abs(o.p[1]-C[1]))>half-1) continue;
			if(o.type==0){ string ms; if(!D.props.TryGetValue(o.name,out ms)||ms=="0") continue; string q=o.name.Replace("arena_barrier",""); if(SKIP.Any(s=>o.name.Contains("spr_"+s)||q.Contains("_"+s))) continue; put(ms,o,SMALL.Any(s=>ms.StartsWith(s,StringComparison.Ordinal)),false); }
			else if(o.type==4&&D.flora.ContainsKey(o.name)){ bool tree=o.name.Contains("tree")||o.name.Contains("pine")||TREES1.Contains(o.name); var k=D.flora[o.name]; put(k[((o.e%k.Count)+k.Count)%k.Count],o,!tree,true); if(tree) G[(int)((o.p[1]-org[1])*2)*gn+(int)((o.p[0]-org[0])*2)]=true; } }
		// ground
		var GX=Grad(H,n,cs,true); var GY=Grad(H,n,cs,false); var rng=new Rnd(5); var ns=new double[n*n]; foreach(int q in new[]{2,5,9}){ int k=(n+q)/q+1; var r=new double[k*k]; for(int i=0;i<r.Length;i++) r[i]=rng.D(); for(int j=0;j<n;j++) for(int i=0;i<n;i++) ns[j*n+i]+=r[j/q*k+i/q]/3; }
		var shade=new double[n*n]; for(int i=0;i<n*n;i++){ double l=Math.Sqrt(GX[i]*GX[i]+GY[i]*GY[i]+1); shade[i]=Clip((.42+.62*Clip((-GX[i]*SUN[0]-GY[i]*SUN[1]+SUN[2])/l,0,1))*(.86+.28*ns[i]),0,1.2); }
		UseTex(ground,false); const int CH=12;
		for(int cy=0;cy<n-1;cy+=CH) for(int cx=0;cx<n-1;cx+=CH){ int y1=Math.Min(cy+CH,n-1),x1=Math.Min(cx+CH,n-1),w=x1-cx+1,h=y1-cy+1; var p=new Part{V=new double[w*h*3],U=new double[w*h*2],C=new double[w*h*3],F=new int[(w-1)*(h-1)*6]};
			for(int j=0;j<h;j++) for(int i=0;i<w;i++){ int k=j*w+i,X=cx+i,Y=cy+j; p.V[k*3]=org[0]+X*cs; p.V[k*3+1]=org[1]+Y*cs; p.V[k*3+2]=H[Y*n+X]; p.U[k*2]=X*cs/5-Math.Floor(cx*cs/5); p.U[k*2+1]=Y*cs/5-Math.Floor(cy*cs/5); for(int q=0;q<3;q++) p.C[k*3+q]=Clip(shade[Y*n+X]*tint[q]*255,0,255); }
			int f=0,half2=(w-1)*(h-1)*3; for(int j=0;j<h-1;j++) for(int i=0;i<w-1;i++){ int k=j*w+i; p.F[f]=k;p.F[f+1]=k+1;p.F[f+2]=k+w+1; p.F[half2+f]=k;p.F[half2+f+1]=k+w+1;p.F[half2+f+2]=k+w; f+=3; } bat(ground,false,"t"+cy+","+cx,false).L.Add(p); }
		// steep ground cannot be walked on
		for(int y=0;y<gn;y++) for(int x=0;x<gn;x++){ int i=(int)Clip((int)((x+.5)/2/cs),0,n-1),j=(int)Clip((int)((y+.5)/2/cs),0,n-1); if(Math.Abs(GX[j*n+i])+Math.Abs(GY[j*n+i])>1.1) G[y*gn+x]=true; }
		// the two armies start where there is much room around and between them
		var D2=new double[gn*gn]; for(int i=0;i<D2.Length;i++) D2[i]=G[i]?0:1e3; for(int it=0;it<40;it++){ var q=new double[gn*gn]; for(int y=0;y<gn;y++) for(int x=0;x<gn;x++){ int z=y*gn+x; double v=Math.Min(Math.Min(y>0?D2[z-gn]:0,y<gn-1?D2[z+gn]:0),Math.Min(x>0?D2[z-1]:0,x<gn-1?D2[z+1]:0))+1; q[z]=Math.Min(D2[z],v); } D2=q; } for(int i=0;i<D2.Length;i++) D2[i]=Math.Min(D2[i],40);
		double lm=(size/2-(arena?8:14))*(arena?.6:.8); var p2=new List<double[]>(); for(int y=0;y<gn;y+=6) for(int x=0;x<gn;x+=6) if(D2[y*gn+x]>=(arena?5:11)){ double a=x/6*6/2.0,b=y/6*6/2.0; if(Math.Sqrt((a-half)*(a-half)+(b-half)*(b-half))<lm) p2.Add(new[]{a,b}); }
		rng.Shuffle(p2); if(p2.Count>400) p2.RemoveRange(400,p2.Count-400); double want=arena?22:62,best=-1e9; double[] sa={half-want/2,half},sb={half+want/2,half};
		for(int i=0;i<p2.Count;i++) for(int j=i+1;j<p2.Count;j++){ var a=p2[i]; var b=p2[j]; double d=Math.Sqrt((a[0]-b[0])*(a[0]-b[0])+(a[1]-b[1])*(a[1]-b[1])); if(Math.Abs(d-want)>=want*.2) continue; var q=new double[60]; for(int k=0;k<60;k++){ double t=k/59.0; q[k]=D2[(int)((a[1]+(b[1]-a[1])*t)*2)*gn+(int)((a[0]+(b[0]-a[0])*t)*2)]; } Array.Sort(q); double cl=0; for(int k=0;k<8;k++) cl+=q[k]/8; double mx=(a[0]+b[0])/2-half,my=(a[1]+b[1])/2-half,s=cl-Math.Sqrt(mx*mx+my*my)*(arena?.5:.12); if(s>best){ best=s; sa=a; sb=b; } }
		// write
		var items=new List<Bat>(); foreach(var b in bats){ var cur=new Bat{t=b.t,al=b.al,small=b.small}; int cnt=0; foreach(var x in b.L){ if(cnt+x.V.Length/3>60000){ items.Add(cur); cur=new Bat{t=b.t,al=b.al,small=b.small}; cnt=0; } cur.L.Add(x); cnt+=x.V.Length/3; } items.Add(cur); }
		items=items.OrderBy(b=>b.al).ThenBy(b=>b.t,StringComparer.Ordinal).ToList(); var tl=new List<string>(); var vb=new MemoryStream(); var ib=new MemoryStream(); var bt=new MemoryStream(); BinaryWriter vw=new BinaryWriter(vb),iw=new BinaryWriter(ib),tw=new BinaryWriter(bt);
		foreach(var b in items){ if(!tl.Contains(b.t)) tl.Add(b.t); var L=b.L; foreach(var x in L) for(int i=0;i<x.V.Length;i+=3){ x.V[i]-=org[0]; x.V[i+1]-=org[1]; } BatchOut(tl.IndexOf(b.t)|(b.al?256:0)|(b.small?512:0),L,vw,iw,tw,3); }
		var mo=new MemoryStream(); var mw=new BinaryWriter(mo); MapHead(mw,n,gn,items.Count,vb,ib,tl,arena?1:0,size,cs,new[]{sa[0],sa[1],sb[0],sb[1]},fog,sky); foreach(double v in H) mw.Write((float)v); mw.Write(PackBits(G,gn)); mw.Write(bt.ToArray()); mw.Write(vb.ToArray()); mw.Write(ib.ToArray()); while(mo.Length%4!=0) mw.Write((byte)0); File_("map_"+name+".bin",mo.ToArray());
		var mm=new Img(128,128); var col=D.Pic(ground,256).Mean(); for(int y=0;y<128;y++) for(int x=0;x<128;x++){ int gx=x*gn/128,gy=y*gn/128,z=(y*128+x)*4; double s=shade[(n-1-gy*n/gn)*n+gx*n/gn]; bool g=G[(gn-1-gy)*gn+gx]; for(int q=0;q<3;q++) mm.d[z+q]=g?(byte)new[]{70,50,35}[q]:(byte)Clip(col[q]*s*1.1,0,255); mm.d[z+3]=255; } Tex("mm_"+name,mm,T3x.RGB565,false); }
	static void Place(Flat a,SObj o){ for(int i=0;i<a.n;i++){ double x=a.P[i*3]*o.s[0],y=a.P[i*3+1]*o.s[1],z=a.P[i*3+2]*o.s[2],u=a.N[i*3],v=a.N[i*3+1],w=a.N[i*3+2],l=0; for(int k=0;k<3;k++){ a.P[i*3+k]=x*o.M[k]+y*o.M[3+k]+z*o.M[6+k]+o.p[k]; double q=u*o.M[k]+v*o.M[3+k]+w*o.M[6+k]; a.N[i*3+k]=q; l+=q*q; } l=Math.Sqrt(l)+1e-9; for(int k=0;k<3;k++) a.N[i*3+k]/=l; } }
	/// one batch: corners (position, picture, colour), triangles and the ball around it
	static void BatchOut(int flags,List<Part> L,BinaryWriter vw,BinaryWriter iw,BinaryWriter tw,int cc){
		double[] lo={1e9,1e9,1e9},hi={-1e9,-1e9,-1e9},c=new double[3]; int nf=0; foreach(var x in L){ nf+=x.F.Length; for(int i=0;i<x.V.Length;i++){ lo[i%3]=Math.Min(lo[i%3],x.V[i]); hi[i%3]=Math.Max(hi[i%3],x.V[i]); } } for(int k=0;k<3;k++) c[k]=(lo[k]+hi[k])/2; double r=0; foreach(var x in L) for(int i=0;i<x.V.Length;i+=3){ double a=x.V[i]-c[0],b=x.V[i+1]-c[1],d=x.V[i+2]-c[2]; r=Math.Max(r,a*a+b*b+d*d); }
		tw.Write(flags); tw.Write((int)(vw.BaseStream.Length/24)); tw.Write((int)(iw.BaseStream.Length/2)); tw.Write(nf); foreach(double v in c) tw.Write((float)v); tw.Write((float)Math.Sqrt(r)); int o=0;
		foreach(var x in L){ int n=x.V.Length/3; for(int i=0;i<n;i++){ for(int k=0;k<3;k++) vw.Write((float)x.V[i*3+k]); vw.Write((float)x.U[i*2]); vw.Write((float)x.U[i*2+1]); for(int k=0;k<cc;k++) vw.Write((byte)x.C[i*cc+k]); if(cc==3) vw.Write((byte)255); } foreach(int f in x.F) iw.Write((ushort)(f+o)); o+=n; } }
	static void Name32(BinaryWriter w,string s){ var b=new byte[32]; System.Text.Encoding.ASCII.GetBytes(s).CopyTo(b,0); w.Write(b); }
	static void MapHead(BinaryWriter w,int n,int gn,int nb,Stream vb,Stream ib,List<string> tl,int kind,double size,double cs,double[] sp,double[] fog,string sky){
		w.Write(new[]{(byte)'W',(byte)'M',(byte)'A',(byte)'P'}); w.Write(n); w.Write(gn); w.Write(nb); w.Write((int)(vb.Length/24)); w.Write((int)(ib.Length/2)); w.Write(tl.Count); w.Write(kind); w.Write(0); w.Write((float)size); w.Write((float)cs); w.Write(0f); foreach(double v in sp) w.Write((float)v); foreach(double v in fog) w.Write((float)v); foreach(var t in tl) Name32(w,"t_"+t); Name32(w,sky); }
	public void Sky(string s){ var m=D.mesh[s]; var a=FlatOf(m); for(int i=0;i<a.P.Length;i++) a.P[i]*=2; var g=new Geo(); g.Add(a,0); File_(s+".msh",Geo.Save(new[]{g})); Tex(s,TexOf(m,1024).Resize(1024,512),T3x.RGB565,false); }
	public void MapTex(string t,bool al){ Tex("t_"+t,D.Pic(t,256,!al).Resize(256,256),al?T3x.ETC1A4:T3x.ETC1); }
}
