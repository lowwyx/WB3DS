// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Sound: Ogg Vorbis and WAV reading, and the sound and music files of the game.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;

/// A small decoder for Ogg Vorbis, written after the public Vorbis I specification (floor type 1, all residue types).
public class Vorbis {
	class Book { public int dim,n; public int[] len; public uint[] code; public float[] vq; public int[] fast,next0,next1,leaf; }
	class Floor { public int[] cls,dim,sub,master; public int[][] books; public int mult; public int[] x,order,lo,hi; }
	class Res { public int type,begin,end,part,ncls,book; public int[][] books; }
	class Mapp { public int[] mag,ang,mux,floor,res; }
	byte[] pk; int bp; List<Book> B=new List<Book>(); List<Floor> F=new List<Floor>(); List<Res> R=new List<Res>(); List<Mapp> M=new List<Mapp>(); List<int[]> modes=new List<int[]>(); int[] bs=new int[2]; public int ch,rate;
	bool Eop{ get{ return bp>pk.Length*8; } }
	int G(int n){ int v=0; for(int i=0;i<n;i++,bp++) if(bp>>3<pk.Length&&(pk[bp>>3]>>(bp&7)&1)!=0) v|=1<<i; return v; }
	static int Il(int v){ int n=0; while(v>0){ n++; v>>=1; } return n; }
	static List<byte[]> Packets(byte[] b,out long total){ var L=new List<byte[]>(); var cur=new MemoryStream(); int p=0; total=-1; while(p+27<=b.Length&&b[p]=='O'&&b[p+1]=='g'&&b[p+2]=='g'&&b[p+3]=='S'){ long g=BitConverter.ToInt64(b,p+6); if(g>=0) total=g; int n=b[p+26],q=p+27+n; for(int i=0;i<n;i++){ int l=b[p+27+i]; if(q+l>b.Length) return L; cur.Write(b,q,l); q+=l; if(l<255){ L.Add(cur.ToArray()); cur=new MemoryStream(); } } p=q; } return L; }
	Book ReadBook(){
		var k=new Book(); if(G(24)!=0x564342) throw new Exception("bad codebook"); k.dim=G(16); int n=k.n=G(24); k.len=new int[n]; if(G(1)==0){ bool sp=G(1)==1; for(int i=0;i<n;i++) k.len[i]=sp&&G(1)==0?0:G(5)+1; } else { int l=G(5)+1; for(int i=0;i<n;){ int c=G(Il(n-i)); for(int j=0;j<c&&i<n;j++) k.len[i++]=l; l++; } }
		// Huffman tree: always take the lowest free leaf
		var n0=new List<int>{0}; var n1=new List<int>{0}; var lf=new List<int>{-1}; var av=new uint[33]; bool first=true;
		for(int i=0;i<n;i++){ int l=k.len[i]; if(l==0) continue; uint c; if(first){ c=0; for(int j=1;j<=l;j++) av[j]=1u<<(32-j); first=false; } else { int z=l; while(z>0&&av[z]==0) z--; if(z==0) throw new Exception("bad codebook tree"); c=av[z]; av[z]=0; for(int y=l;y>z;y--) av[y]=c+(1u<<(32-y)); }
			int at=0; for(int j=0;j<l;j++){ bool bit=(c>>(31-j)&1)!=0; int nx=bit?n1[at]:n0[at]; if(nx==0){ nx=lf.Count; n0.Add(0); n1.Add(0); lf.Add(-1); if(bit) n1[at]=nx; else n0[at]=nx; } at=nx; } lf[at]=i; }
		k.next0=n0.ToArray(); k.next1=n1.ToArray(); k.leaf=lf.ToArray(); int t=G(4); if(t>0){ float mn=Fl(),dl=Fl(); int vb=G(4)+1; bool sq=G(1)==1; int q; if(t==1){ q=(int)Math.Floor(Math.Pow(n,1.0/k.dim)); while(Pow(q+1,k.dim)<=n) q++; while(Pow(q,k.dim)>n) q--; } else q=n*k.dim; var m=new int[q]; for(int i=0;i<q;i++) m[i]=G(vb); k.vq=new float[n*k.dim]; for(int i=0;i<n;i++){ float last=0; long dv=1; for(int j=0;j<k.dim;j++){ float v=m[t==1?(int)(i/dv%q):i*k.dim+j]*dl+mn+last; if(sq) last=v; k.vq[i*k.dim+j]=v; dv*=q; } } }
		return k; }
	static long Pow(int a,int b){ long r=1; while(b-->0){ r*=a; if(r>1L<<40) return r; } return r; }
	float Fl(){ uint v=(uint)G(16)|(uint)G(16)<<16; double m=v&0x1fffff; if((v&0x80000000u)!=0) m=-m; return (float)(m*Math.Pow(2,(int)((v&0x7fe00000u)>>21)-788)); }
	int Dec(Book k){ int at=0; while(k.leaf[at]<0){ if(bp>>3>=pk.Length){ bp=pk.Length*8+1; return -1; } bool b=(pk[bp>>3]>>(bp&7)&1)!=0; bp++; at=b?k.next1[at]:k.next0[at]; if(at==0) return -1; } return k.leaf[at]; }
	void Setup(){
		for(int n=G(8)+1;n>0;n--) B.Add(ReadBook()); for(int n=G(6)+1;n>0;n--) G(16);
		for(int n=G(6)+1;n>0;n--){ if(G(16)!=1) throw new Exception("old floor type"); var f=new Floor(); int p=G(5); f.cls=new int[p]; int mx=-1; for(int i=0;i<p;i++) mx=Math.Max(mx,f.cls[i]=G(4)); f.dim=new int[mx+1]; f.sub=new int[mx+1]; f.master=new int[mx+1]; f.books=new int[mx+1][]; for(int i=0;i<=mx;i++){ f.dim[i]=G(3)+1; f.sub[i]=G(2); if(f.sub[i]>0) f.master[i]=G(8); f.books[i]=new int[1<<f.sub[i]]; for(int j=0;j<f.books[i].Length;j++) f.books[i][j]=G(8)-1; }
			f.mult=G(2)+1; int rb=G(4); var x=new List<int>{0,1<<rb}; foreach(int c in f.cls) for(int j=0;j<f.dim[c];j++) x.Add(G(rb)); f.x=x.ToArray(); f.order=Enumerable.Range(0,x.Count).OrderBy(i=>x[i]).ToArray(); f.lo=new int[x.Count]; f.hi=new int[x.Count]; for(int i=2;i<x.Count;i++){ int a=0,b=1; for(int j=0;j<i;j++){ if(x[j]<x[i]&&x[j]>x[a]) a=j; if(x[j]>x[i]&&x[j]<x[b]) b=j; } f.lo[i]=a; f.hi[i]=b; } F.Add(f); }
		for(int n=G(6)+1;n>0;n--){ var r=new Res{type=G(16),begin=G(24),end=G(24),part=G(24)+1,ncls=G(6)+1,book=G(8)}; var c=new int[r.ncls]; for(int i=0;i<r.ncls;i++){ c[i]=G(3); if(G(1)==1) c[i]|=G(5)<<3; } r.books=new int[r.ncls][]; for(int i=0;i<r.ncls;i++){ r.books[i]=new int[8]; for(int j=0;j<8;j++) r.books[i][j]=(c[i]>>j&1)!=0?G(8):-1; } R.Add(r); }
		for(int n=G(6)+1;n>0;n--){ G(16); var m=new Mapp(); int sm=G(1)==1?G(4)+1:1,cp=G(1)==1?G(8)+1:0; m.mag=new int[cp]; m.ang=new int[cp]; for(int i=0;i<cp;i++){ m.mag[i]=G(Il(ch-1)); m.ang[i]=G(Il(ch-1)); } G(2); m.mux=new int[ch]; if(sm>1) for(int i=0;i<ch;i++) m.mux[i]=G(4); m.floor=new int[sm]; m.res=new int[sm]; for(int i=0;i<sm;i++){ G(8); m.floor[i]=G(8); m.res[i]=G(8); } M.Add(m); }
		for(int n=G(6)+1;n>0;n--){ int fl=G(1); G(16); G(16); modes.Add(new[]{fl,G(8)}); } }
	static readonly int[] RANGE={256,128,86,64};
	static int Line(int x0,int y0,int x1,int y1,int x){ int dy=y1-y0,o=Math.Abs(dy)*(x-x0)/(x1-x0); return dy<0?y0-o:y0+o; }
	bool FloorRead(Floor f,int n,float[] cur){
		if(G(1)==0) return false; int rg=RANGE[f.mult-1],q=Il(rg-1); var y=new int[f.x.Length]; y[0]=G(q); y[1]=G(q); int o=2; foreach(int c in f.cls){ int cb=f.sub[c],v=0; if(cb>0) v=Dec(B[f.master[c]]); if(v<0) return false; for(int j=0;j<f.dim[c];j++){ int b=f.books[c][v&(1<<cb)-1]; v>>=cb; y[o]=b>=0?Dec(B[b]):0; if(y[o]<0) return false; o++; } }
		var use=new bool[y.Length]; use[0]=use[1]=true; for(int i=2;i<y.Length;i++){ int a=f.lo[i],b=f.hi[i],p=Line(f.x[a],y[a],f.x[b],y[b],f.x[i]),v=y[i],hr=rg-p,lr=p,rm=(hr<lr?hr:lr)*2; if(v!=0){ use[a]=use[b]=use[i]=true; if(v>=rm) y[i]=hr>lr?v-lr+p:p-v+hr-1; else y[i]=(v&1)!=0?p-(v+1)/2:p+v/2; } else y[i]=p; }
		int lx=0,ly=y[0]*f.mult; foreach(int i in f.order.Skip(1)) if(use[i]){ int hy=y[i]*f.mult,hx=f.x[i]; Draw(lx,ly,hx,hy,n,cur); lx=hx; ly=hy; } for(int x=lx;x<n;x++) cur[x]=DB[Math.Min(255,Math.Max(0,ly))]; return true; }
	static readonly float[] DB=Enumerable.Range(0,256).Select(i=>(float)Math.Exp((i-255)*.0629609)).ToArray(); // the table of the specification runs evenly from -140 dB to 0 dB
	static void Draw(int x0,int y0,int x1,int y1,int n,float[] o){ int dy=y1-y0,ad=x1-x0; if(ad<=0) return; int b=dy/ad,sy=dy<0?b-1:b+1,ay=Math.Abs(dy)-Math.Abs(b)*ad,y=y0,e=0; if(x0<n) o[x0]=DB[Math.Min(255,Math.Max(0,y))]; for(int x=x0+1;x<x1&&x<n;x++){ e+=ay; if(e>=ad){ e-=ad; y+=sy; } else y+=b; o[x]=DB[Math.Min(255,Math.Max(0,y))]; } }
	void Residue(Res r,List<float[]> v,bool[] skip,int n){
		if(r.type==2){ if(skip.All(s=>s)) return; int c=v.Count; var z=new float[n*c]; Part(r,new List<float[]>{z},new[]{false},n*c,1); for(int i=0;i<n;i++) for(int k=0;k<c;k++) v[k][i]=z[i*c+k]; } else Part(r,v,skip,n,r.type); }
	void Part(Res r,List<float[]> v,bool[] skip,int n,int type){
		int b=Math.Min(r.begin,n),e=Math.Min(r.end,n); if(e<=b) return; var cb=B[r.book]; int cw=cb.dim,np=(e-b)/r.part; var cl=v.Select(x=>new int[np+cw]).ToArray();
		for(int pass=0;pass<8;pass++) for(int p=0;p<np;){ if(pass==0) for(int c=0;c<v.Count;c++) if(!skip[c]){ int t=Dec(cb); if(t<0) return; for(int i=cw-1;i>=0;i--){ cl[c][p+i]=t%r.ncls; t/=r.ncls; } }
			for(int i=0;i<cw&&p<np;i++,p++) for(int c=0;c<v.Count;c++) if(!skip[c]){ int bk=r.books[cl[c][p]][pass]; if(bk<0) continue; var k=B[bk]; int o=b+p*r.part; var d=v[c]; if(type==0){ int st=r.part/k.dim; for(int j=0;j<st;j++){ int t=Dec(k); if(t<0) return; for(int q=0;q<k.dim;q++) d[o+j+q*st]+=k.vq[t*k.dim+q]; } } else for(int j=0;j<r.part;){ int t=Dec(k); if(t<0) return; for(int q=0;q<k.dim&&j<r.part;q++,j++) d[o+j]+=k.vq[t*k.dim+q]; } } } }
	// inverse MDCT through a complex FFT of a quarter of the size
	class Mdct { int n,n4; double[] c,s,tw; int[] rev;
		public Mdct(int N){ n=N; n4=N/4; c=new double[n4]; s=new double[n4]; for(int k=0;k<n4;k++){ double a=2*Math.PI*(k+.125)/N; c[k]=Math.Cos(a); s[k]=Math.Sin(a); } tw=new double[n4]; for(int k=0;k<n4/2;k++){ tw[2*k]=Math.Cos(2*Math.PI*k/n4); tw[2*k+1]=-Math.Sin(2*Math.PI*k/n4); } rev=new int[n4]; int b=0; while(1<<b<n4) b++; for(int i=0;i<n4;i++){ int r=0; for(int j=0;j<b;j++) if((i>>j&1)!=0) r|=1<<(b-1-j); rev[i]=r; } }
		public void Run(float[] X,float[] y){ int n2=n/2; var re=new double[n4]; var im=new double[n4];
			for(int k=0;k<n4;k++){ double a=X[2*k],b=X[n2-1-2*k]; int r=rev[k]; re[r]=a*c[k]+b*s[k]; im[r]=b*c[k]-a*s[k]; }
			for(int l=2;l<=n4;l<<=1){ int h=l/2,st=n4/l; for(int i=0;i<n4;i+=l) for(int j=0;j<h;j++){ double wr=tw[2*j*st],wi=tw[2*j*st+1],xr=re[i+j+h]*wr-im[i+j+h]*wi,xi=re[i+j+h]*wi+im[i+j+h]*wr; re[i+j+h]=re[i+j]-xr; im[i+j+h]=im[i+j]-xi; re[i+j]+=xr; im[i+j]+=xi; } }
			var u=new double[n2]; for(int k=0;k<n4;k++){ double a=re[k],b=im[k],pr=a*c[k]+b*s[k],pi=b*c[k]-a*s[k]; u[2*k]=pr; u[n2-1-2*k]=-pi; }
			// u is the folded signal; unfold it to the full window
			for(int i=0;i<n4;i++){ y[i]=(float)u[n4+i]; y[n2-1-i]=(float)-u[n4+i]; y[n2+i]=(float)-u[n4-1-i]; y[n-1-i]=(float)-u[n4-1-i]; } } }
	/// decodes a file to one channel
	public static float[] Load(string path,out int rate,double maxSec){ var v=new Vorbis(); var o=v.Run(File.ReadAllBytes(path),maxSec); rate=v.rate; return o; }
	float[] Run(byte[] file,double maxSec){
		long total; var P=Packets(file,out total); if(P.Count<4) throw new Exception("not an Ogg Vorbis file"); pk=P[0]; bp=88; ch=G(8); rate=G(16)|G(16)<<16; bp+=96; bs[0]=1<<G(4); bs[1]=1<<G(4); pk=P[2]; bp=56; Setup();
		var md=new[]{new Mdct(bs[0]),new Mdct(bs[1])}; var win=bs.Select(n=>Enumerable.Range(0,n/2).Select(i=>{ double q=Math.Sin((i+.5)/n*Math.PI); return (float)Math.Sin(Math.PI/2*q*q); }).ToArray()).ToArray(); var o=new List<float>(); float[][] prev=null; int pn=0; int mb=Il(modes.Count-1);
		for(int z=3;z<P.Count&&o.Count<maxSec*rate;z++){
			pk=P[z]; bp=0; if(pk.Length==0||G(1)!=0) continue; var mode=modes[G(mb)]; int big=mode[0],n=bs[big],pw=big,nw=big; if(big==1){ pw=G(1); nw=G(1); } var mp=M[mode[1]]; var cur=new float[ch][]; var has=new bool[ch]; var res=new float[ch][];
			for(int c=0;c<ch;c++){ cur[c]=new float[n/2]; res[c]=new float[n/2]; has[c]=FloorRead(F[mp.floor[mp.mux[c]]],n/2,cur[c]); } var no=has.Select(h=>!h).ToArray(); for(int i=0;i<mp.mag.Length;i++) if(has[mp.mag[i]]||has[mp.ang[i]]) no[mp.mag[i]]=no[mp.ang[i]]=false;
			for(int s=0;s<mp.floor.Length;s++){ var ix=Enumerable.Range(0,ch).Where(c=>mp.mux[c]==s).ToArray(); Residue(R[mp.res[s]],ix.Select(c=>res[c]).ToList(),ix.Select(c=>no[c]).ToArray(),n/2); }
			for(int i=mp.mag.Length-1;i>=0;i--){ var a=res[mp.mag[i]]; var b=res[mp.ang[i]]; for(int j=0;j<n/2;j++){ float m=a[j],g=b[j],nm,ng; if(m>0){ if(g>0){ nm=m; ng=m-g; } else { ng=m; nm=m+g; } } else { if(g>0){ nm=m; ng=m+g; } else { ng=m; nm=m-g; } } a[j]=nm; b[j]=ng; } }
			var pcm=new float[ch][]; for(int c=0;c<ch;c++){ pcm[c]=new float[n]; if(has[c]){ for(int j=0;j<n/2;j++) res[c][j]*=cur[c][j]; md[big].Run(res[c],pcm[c]); }
				int ln=bs[pw],rn=bs[nw]; for(int j=0;j<n/2;j++){ int a=j-(n/4-ln/4),b=j-(n/4-rn/4); pcm[c][j]*=a<0?0:a>=ln/2?1:win[pw][a]; pcm[c][n/2+j]*=b<0?1:b>=rn/2?0:win[nw][rn/2-1-b]; } }
			if(prev!=null){ int len=pn/4+n/4; for(int j=0;j<len;j++){ float s=0; for(int c=0;c<ch;c++){ int a=pn/2+j,b=n/2-len+j; if(a<pn) s+=prev[c][a]; if(b>=0) s+=pcm[c][b]; } o.Add(s/ch); } } prev=pcm; pn=n; }
		if(total>0&&o.Count>total) o.RemoveRange((int)total,o.Count-(int)total); return o.ToArray(); }
}

public partial class Conv {
	static float[] Wav(string p,out int rate){ var b=File.ReadAllBytes(p); int q=12,ch=1,bits=16; rate=44100; while(q+8<=b.Length){ string id=System.Text.Encoding.ASCII.GetString(b,q,4); int n=BitConverter.ToInt32(b,q+4); if(id=="fmt "){ ch=BitConverter.ToInt16(b,q+10); rate=BitConverter.ToInt32(b,q+12); bits=BitConverter.ToInt16(b,q+22); } if(id=="data"){ n=Math.Min(n,b.Length-q-8); int st=ch*bits/8; var o=new float[n/st]; for(int i=0;i<o.Length;i++) for(int c=0;c<ch;c++){ int z=q+8+i*st+c*bits/8; o[i]+=(bits==8?(b[z]-128)/128f:BitConverter.ToInt16(b,z)/32768f)/ch; } return o; } q+=8+n+(n&1); } throw new Exception("bad wav: "+p); }
	static float[] Rate(float[] a,int from,int to){ // windowed sinc
		if(from==to) return a; double r=from/(double)to,f=Math.Max(1,r); int n=(int)(a.Length/r),w=(int)Math.Ceiling(12*f); var o=new float[n]; Parallel.For(0,n/4096+1,k=>{ for(int i=k*4096;i<Math.Min(n,k*4096+4096);i++){ double c=i*r,s=0,t=0; int lo=(int)Math.Ceiling(c-w),hi=(int)Math.Floor(c+w); for(int j=Math.Max(0,lo);j<=Math.Min(a.Length-1,hi);j++){ double x=(j-c)/f,y=Math.Abs(x)<1e-9?1:Math.Sin(Math.PI*x)/(Math.PI*x); y*=.5+.5*Math.Cos(Math.PI*(j-c)/w); s+=y*a[j]; t+=y; } o[i]=(float)(t!=0?s/t:0); } }); return o; }
	float[] Dec(string p,int rate,double sec){ int r; var a=p.EndsWith(".wav",StringComparison.OrdinalIgnoreCase)?Wav(p,out r):Vorbis.Load(p,out r,sec+.5); a=Rate(a,r,rate); int n=(int)(sec*rate); if(a.Length>n) Array.Resize(ref a,n); return a; }
	static double Peak(float[] a){ double m=1e-6; foreach(float v in a) m=Math.Max(m,Math.Abs(v)); return m; }
	static float[] Door(int r){ int n=(int)(r*.9); var g=new Rnd(3); var no=new double[n]; for(int i=0;i<n;i++) no[i]=g.Gauss(); var o=new float[n]; for(int i=0;i<n;i++){ double t=i/(double)r,lo=0; for(int k=Math.Max(0,i-30);k<Math.Min(n,i+30);k++) lo+=no[k]/60; double a=.10*Math.Sin(2*Math.PI*(310+90*Math.Sin(t*21))*t)*Math.Exp(-((t-.2)/.12)*((t-.2)/.12))*(.5+.5*Math.Sign(Math.Sin(t*190))); foreach(var z in new[]{new[]{.5,1.0},new[]{.62,.35}}) if(t>=z[0]){ double u=t-z[0]; a+=z[1]*(Math.Sin(2*Math.PI*72*u)*Math.Exp(-u*16)+3*lo*Math.Exp(-u*28)+.25*no[i]*Math.Exp(-u*160)); } o[i]=(float)a; } return o; }
	static float[] Birds(int r,int sec){ var a=new float[r*sec+r]; var q=new Rnd(5); foreach(var z in new[]{new[]{.30,3400,2.6},new[]{.18,4300,3.7},new[]{.12,2700,5.1}}){ double t0=q.Uni(0,2); while(t0<sec-1.5){ double x=t0; for(int k=q.Int(5)+3;k>0;k--){ double d=q.Uni(.05,.13),f1=q.Uni(-.12,.12),f2=q.Uni(-.2,.25),v=z[0]*q.Uni(.5,1),ph=0; int m=(int)(d*r),i=(int)(x*r); for(int j=0;j<m;j++){ double u=j/(double)m; ph+=z[1]*(1+f1+f2*u+.03*Math.Sin(u*40))/r; if(i+j<a.Length) a[i+j]+=(float)(Math.Sin(2*Math.PI*ph)*Math.Pow(Math.Sin(Math.PI*u),1.5)*v); } x+=d+q.Uni(.02,.09); } t0=x-Math.Log(1-q.D())*z[2]; } } Array.Resize(ref a,r*sec); return a; }
	static readonly int[] STEP={7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,22385,24623,27086,29794,32767}; static readonly int[] SX={-1,-1,-1,-1,2,4,6,8};
	static byte[] Ima(float[] a,int rate){ int n=a.Length/1024,ix=40; var m=new MemoryStream(); var w=new BinaryWriter(m); w.Write(n); w.Write(rate); for(int b=0;b<n;b++){ int pr=(int)(a[b*1024]*32767); w.Write((short)pr); w.Write((byte)ix); w.Write((byte)0); int hold=0; for(int t=0;t<1024;t++){ int st=STEP[ix],d=(int)(a[b*1024+t]*32767)-pr,sg=d<0?8:0; d=Math.Abs(d); int c=Math.Min(7,d*4/st),df=(st>>3)+((c&4)!=0?st:0)+((c&2)!=0?st>>1:0)+((c&1)!=0?st>>2:0); pr=Math.Min(32767,Math.Max(-32768,pr+(sg!=0?-df:df))); ix=Math.Min(88,Math.Max(0,ix+SX[c])); if((t&1)==0) hold=c|sg; else w.Write((byte)(hold|(c|sg)<<4)); } } return m.ToArray(); }
	static void Fade(float[] a,int n){ n=Math.Min(n,a.Length); for(int i=0;i<n;i++) a[a.Length-n+i]*=n>1?1-i/(float)(n-1):0; }
	public void Music(string n,string f,int sec){ const int r=24000; float[] a;
		if(f==null){ a=Birds(r,24); double m=Peak(a); for(int i=0;i<a.Length;i++) a[i]/=(float)m; string p=D.P("Sounds/d_chicken1.ogg"); if(File.Exists(p)){ var c=Dec(p,r,10); m=Peak(c); foreach(int t in new[]{6,17}) for(int i=0;i<c.Length&&t*r+i<a.Length;i++) a[t*r+i]+=(float)(c[i]/m*.16); } }
		else { string p=D.P("music/"+f+".ogg"); if(!File.Exists(p)){ Log.Say("missing music: "+f); a=new float[r]; } else a=Dec(p,r,sec); }
		double k=.8/Peak(a); for(int i=0;i<a.Length;i++) a[i]*=(float)k; Fade(a,r*2); File_("mus_"+n+".ima",Ima(a,r)); }
	/// all sounds in one file; a missing one is replaced by its neighbour, so that the numbers in the game stay right
	public void Sounds(){ const int r=22050; var L=Tables.SOUNDS.SelectMany(l=>l.Skip(1).Select(f=>new[]{l[0],f})).ToArray(); var o=new float[L.Length][];
		Parallel.For(0,L.Length,i=>{ string p=D.P("Sounds/"+L[i][1]); if(L[i][1]=="door"){ o[i]=Door(r); double q=.85/Peak(o[i]); for(int k=0;k<o[i].Length;k++) o[i][k]*=(float)q; return; } if(!File.Exists(p)){ Log.Say("missing sound: "+L[i][1]); return; } bool crowd=L[i][0]=="crowd"; var a=Dec(p,r,crowd?6:2); double m=Peak(a); int e=a.Length; while(e>1&&Math.Abs(a[e-1])<=m*.01) e--; Array.Resize(ref a,e); for(int k=0;k<e;k++) a[k]*=(float)(.85/m); if(!crowd) Fade(a,400); o[i]=a; });
		for(int i=0;i<o.Length;i++) if(o[i]==null) o[i]=i>0?o[i-1]:new float[32]; var b=new MemoryStream(); var w=new BinaryWriter(b); var h=new MemoryStream(); var hw=new BinaryWriter(h); hw.Write(o.Length); foreach(var a in o){ hw.Write((int)b.Length); hw.Write(a.Length); foreach(float v in a) w.Write((short)(v*32767)); while(b.Length%32!=0) w.Write((byte)0); } hw.Write(b.ToArray()); File_("sfx.bin",h.ToArray()); }
}
