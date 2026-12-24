// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Pictures for the menus: every place, 192 portraits and all things that can be carried, drawn from the original models
// with a small software renderer (sun, shadow, sky light) and then turned into ink drawings.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;

public class Obj3 { public double[] V,U,N; public int[] F; public Img tex; public bool cut; }

public class Scene3 {
	public List<Obj3> L=new List<Obj3>(); public double[] eye,X,Y,Z,sun; public double k,sunE,amb; public bool ortho; static readonly double[] SKY={.86,.9,.95};
	static readonly double[] LIN=Enumerable.Range(0,256).Select(i=>{ double v=i/255.0; return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4); }).ToArray();
	static byte Srgb(double v){ v=v<=.0031308?v*12.92:1.055*Math.Pow(Math.Min(v,1),1/2.4)-.055; return (byte)Math.Min(255,Math.Max(0,v*255+.5)); }
	static double[] Unit(double[] a){ double l=Math.Sqrt(a[0]*a[0]+a[1]*a[1]+a[2]*a[2])+1e-12; return new[]{a[0]/l,a[1]/l,a[2]/l}; }
	static double[] Cross(double[] a,double[] b){ return new[]{a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]}; }
	static double Dot(double[] a,double x,double y,double z){ return a[0]*x+a[1]*y+a[2]*z; }
	/// X right, Y up, Z into the picture; fov in radians, or the visible width for ortho
	public void Camera(double[] pos,double[] at,double fov,bool ort){ eye=pos; Z=Unit(new[]{at[0]-pos[0],at[1]-pos[1],at[2]-pos[2]}); X=Unit(Cross(Z,new double[]{0,0,1})); Y=Cross(X,Z); ortho=ort; k=ort?2/fov:1/Math.Tan(fov/2); }
	public void Sun(double az,double el,double e,double ambient){ sun=new[]{Math.Cos(az)*Math.Cos(el),Math.Sin(az)*Math.Cos(el),Math.Sin(el)}; sunE=e; amb=ambient; }
	public void Smooth(Obj3 o){ // one normal for all corners at the same spot
		var d=new Dictionary<long,double[]>(); var key=new long[o.V.Length/3]; for(int i=0;i<key.Length;i++) key[i]=((long)Math.Round(o.V[i*3]*5000)+(1<<20))<<42^((long)Math.Round(o.V[i*3+1]*5000)+(1<<20))<<21^((long)Math.Round(o.V[i*3+2]*5000)+(1<<20));
		foreach(long q in key) d[q]=new double[3]; for(int f=0;f<o.F.Length;f+=3){ var n=Face(o,f); for(int c=0;c<3;c++){ var s=d[key[o.F[f+c]]]; for(int j=0;j<3;j++) s[j]+=n[j]; } } o.N=new double[o.V.Length]; for(int i=0;i<key.Length;i++) Unit(d[key[i]]).CopyTo(o.N,i*3); }
	static double[] Face(Obj3 o,int f){ int a=o.F[f]*3,b=o.F[f+1]*3,c=o.F[f+2]*3; var V=o.V; return Cross(new[]{V[b]-V[a],V[b+1]-V[a+1],V[b+2]-V[a+2]},new[]{V[c]-V[a],V[c+1]-V[a+1],V[c+2]-V[a+2]}); }
	static void Texel(Img t,double u,double v,double[] o){ // smooth reading of the picture; colours are linear light
		double x=(u-Math.Floor(u))*t.w-.5,y=(1-(v-Math.Floor(v)))*t.h-.5; int x0=(int)Math.Floor(x),y0=(int)Math.Floor(y); double fx=x-x0,fy=y-y0; o[0]=o[1]=o[2]=o[3]=0; for(int q=0;q<4;q++){ int a=((x0+(q&1))%t.w+t.w)%t.w,b=((y0+(q>>1))%t.h+t.h)%t.h,z=(b*t.w+a)*4; double w=((q&1)!=0?fx:1-fx)*((q>>1)!=0?fy:1-fy); for(int c=0;c<3;c++) o[c]+=w*LIN[t.d[z+c]]; o[3]+=w*t.d[z+3]/255; } }
	// shadows: depth seen from the sun
	const int SM=1536; float[] sm; double[] sx,sy,sc; double sr;
	void Shadow(double[] ctr,double R){
		sc=ctr; sr=R; sx=Unit(Cross(sun,Math.Abs(sun[2])>.99?new double[]{1,0,0}:new double[]{0,0,1})); sy=Cross(sun,sx); sm=new float[SM*SM]; for(int i=0;i<sm.Length;i++) sm[i]=-1e9f; var t=new double[4];
		foreach(var o in L){ int n=o.V.Length/3; var P=new double[n*3]; for(int i=0;i<n;i++){ double x=o.V[i*3]-ctr[0],y=o.V[i*3+1]-ctr[1],z=o.V[i*3+2]-ctr[2]; P[i*3]=(Dot(sx,x,y,z)/R+1)*SM/2; P[i*3+1]=(Dot(sy,x,y,z)/R+1)*SM/2; P[i*3+2]=Dot(sun,x,y,z); }
			for(int f=0;f<o.F.Length;f+=3){ int a=o.F[f]*3,b=o.F[f+1]*3,c=o.F[f+2]*3; double x0=P[a],y0=P[a+1],x1=P[b],y1=P[b+1],x2=P[c],y2=P[c+1],D=(y1-y2)*(x0-x2)+(x2-x1)*(y0-y2); if(Math.Abs(D)<1e-9) continue; int lx=(int)Math.Max(0,Math.Min(x0,Math.Min(x1,x2))),hx=(int)Math.Min(SM-1,Math.Max(x0,Math.Max(x1,x2))+1),ly=(int)Math.Max(0,Math.Min(y0,Math.Min(y1,y2))),hy=(int)Math.Min(SM-1,Math.Max(y0,Math.Max(y1,y2))+1);
				for(int y=ly;y<=hy;y++) for(int x=lx;x<=hx;x++){ double px=x+.5,py=y+.5,u=((y1-y2)*(px-x2)+(x2-x1)*(py-y2))/D,v=((y2-y0)*(px-x2)+(x0-x2)*(py-y2))/D,w=1-u-v; if(u<0||v<0||w<0) continue; float d=(float)(u*P[a+2]+v*P[b+2]+w*P[c+2]); if(d<=sm[y*SM+x]) continue; if(o.cut){ int q=o.F[f]*2,r=o.F[f+1]*2,s=o.F[f+2]*2; Texel(o.tex,u*o.U[q]+v*o.U[r]+w*o.U[s],u*o.U[q+1]+v*o.U[r+1]+w*o.U[s+1],t); if(t[3]<=.4) continue; } sm[y*SM+x]=d; } } } }
	double Lit(double x,double y,double z,double bias){ x-=sc[0]; y-=sc[1]; z-=sc[2]; double u=(Dot(sx,x,y,z)/sr+1)*SM/2-.5,v=(Dot(sy,x,y,z)/sr+1)*SM/2-.5,d=Dot(sun,x,y,z)+bias; int a=(int)Math.Floor(u),b=(int)Math.Floor(v); double s=0,fu=u-a,fv=v-b; for(int q=0;q<4;q++){ int i=a+(q&1),j=b+(q>>1); double w=((q&1)!=0?fu:1-fu)*((q>>1)!=0?fv:1-fv); if(i<0||j<0||i>=SM||j>=SM||sm[j*SM+i]<=d) s+=w; } return s; }
	/// draws everything; without a background the empty parts stay see-through
	public Img Draw(int S,bool sky,double[] ctr,double R){
		Shadow(ctr,R); double bias=R/SM*4; var o=new Img(S,S); var zb=new double[S*S]; for(int i=0;i<zb.Length;i++) zb[i]=1e18; if(sky) for(int i=0;i<S*S;i++){ for(int c=0;c<3;c++) o.d[i*4+c]=Srgb(SKY[c]*amb); o.d[i*4+3]=255; }
		var t=new double[4]; var poly=new double[7][]; var pol2=new double[7][];
		foreach(var m in L) for(int f=0;f<m.F.Length;f+=3){
			int n=0; var fn=Unit(Face(m,f)); for(int c=0;c<3;c++){ int i=m.F[f+c]; double x=m.V[i*3],y=m.V[i*3+1],z=m.V[i*3+2],a=x-eye[0],b=y-eye[1],e=z-eye[2]; poly[n++]=new[]{Dot(X,a,b,e),Dot(Y,a,b,e),Dot(Z,a,b,e),x,y,z,m.U[i*2],m.U[i*2+1],m.N==null?fn[0]:m.N[i*3],m.N==null?fn[1]:m.N[i*3+1],m.N==null?fn[2]:m.N[i*3+2]}; }
			const double NEAR=.05; if(poly[0][2]<NEAR||poly[1][2]<NEAR||poly[2][2]<NEAR){ int q=0; for(int i=0;i<n;i++){ var a=poly[i]; var b=poly[(i+1)%n]; if(a[2]>=NEAR) pol2[q++]=a; if((a[2]>=NEAR)!=(b[2]>=NEAR)){ double h=(NEAR-a[2])/(b[2]-a[2]); var p=new double[11]; for(int j=0;j<11;j++) p[j]=a[j]+(b[j]-a[j])*h; pol2[q++]=p; } } n=q; if(n<3) continue; Array.Copy(pol2,poly,n); }
			for(int k3=1;k3+1<n;k3++){ var A=poly[0]; var B=poly[k3]; var C=poly[k3+1]; double wa=ortho?1:1/A[2],wb=ortho?1:1/B[2],wc=ortho?1:1/C[2],x0=(A[0]*k*wa+1)*S/2,y0=(1-A[1]*k*wa)*S/2,x1=(B[0]*k*wb+1)*S/2,y1=(1-B[1]*k*wb)*S/2,x2=(C[0]*k*wc+1)*S/2,y2=(1-C[1]*k*wc)*S/2,D=(y1-y2)*(x0-x2)+(x2-x1)*(y0-y2); if(Math.Abs(D)<1e-9) continue;
				int lx=(int)Math.Max(0,Math.Min(x0,Math.Min(x1,x2))-.5),hx=(int)Math.Min(S-1,Math.Max(x0,Math.Max(x1,x2))+.5),ly=(int)Math.Max(0,Math.Min(y0,Math.Min(y1,y2))-.5),hy=(int)Math.Min(S-1,Math.Max(y0,Math.Max(y1,y2))+.5);
				for(int y=ly;y<=hy;y++) for(int x=lx;x<=hx;x++){ double px=x+.5,py=y+.5,u=((y1-y2)*(px-x2)+(x2-x1)*(py-y2))/D,v=((y2-y0)*(px-x2)+(x0-x2)*(py-y2))/D,w=1-u-v; if(u<0||v<0||w<0) continue; double iw=u*wa+v*wb+w*wc,a=u*wa/iw,b=v*wb/iw,c=w*wc/iw,z=a*A[2]+b*B[2]+c*C[2]; int i=y*S+x; if(z>=zb[i]) continue;
					Texel(m.tex,a*A[6]+b*B[6]+c*C[6],a*A[7]+b*B[7]+c*C[7],t); if(m.cut&&t[3]<=.4) continue; zb[i]=z; double nx=a*A[8]+b*B[8]+c*C[8],ny=a*A[9]+b*B[9]+c*C[9],nz=a*A[10]+b*B[10]+c*C[10],l=Math.Sqrt(nx*nx+ny*ny+nz*nz)+1e-12,wx=a*A[3]+b*B[3]+c*C[3],wy=a*A[4]+b*B[4]+c*C[4],wz=a*A[5]+b*B[5]+c*C[5]; nx/=l;ny/=l;nz/=l;
					double vx=ortho?Z[0]:wx-eye[0],vy=ortho?Z[1]:wy-eye[1],vz=ortho?Z[2]:wz-eye[2]; if(fn[0]*vx+fn[1]*vy+fn[2]*vz>0&&(m.N==null||nx*vx+ny*vy+nz*vz>0)){ nx=-nx;ny=-ny;nz=-nz; } double cs=Math.Max(0,Dot(sun,nx,ny,nz)); if(cs>0) cs*=Lit(wx,wy,wz,bias); for(int j=0;j<3;j++) o.d[i*4+j]=Srgb(t[j]*(sunE/Math.PI*cs+amb*SKY[j]*(.8+.2*nz))+.008); o.d[i*4+3]=255; } } }
		return o; }
	/// is anything in the way between a and b (only the first part, up to "part" of the way)?
	public static bool Blocked(double[] T,double[] a,double[] b,double part){
		double dx=b[0]-a[0],dy=b[1]-a[1],dz=b[2]-a[2]; for(int i=0;i<T.Length;i+=9){ double ex=T[i+3],ey=T[i+4],ez=T[i+5],fx=T[i+6],fy=T[i+7],fz=T[i+8],px=dy*fz-dz*fy,py=dz*fx-dx*fz,pz=dx*fy-dy*fx,det=ex*px+ey*py+ez*pz; if(det>-1e-12&&det<1e-12) continue; double q=1/det,sx=a[0]-T[i],sy=a[1]-T[i+1],sz=a[2]-T[i+2],u=(sx*px+sy*py+sz*pz)*q; if(u<0||u>1) continue; double rx=sy*ez-sz*ey,ry=sz*ex-sx*ez,rz=sx*ey-sy*ex,v=(dx*rx+dy*ry+dz*rz)*q; if(v<0||u+v>1) continue; double t=(fx*rx+fy*ry+fz*rz)*q; if(t>1e-6&&t<part) return true; }
		return false; }
}

public static class Ink {
	class G { public int w,h; public double[] v; public G(int W,int H){ w=W; h=H; v=new double[W*H]; } }
	static G Blur(G a,double s){ int r=(int)Math.Ceiling(s*3); var k=new double[2*r+1]; double t=0; for(int i=-r;i<=r;i++) t+=k[i+r]=Math.Exp(-i*i/(2*s*s)); var b=new G(a.w,a.h); var c=new G(a.w,a.h); for(int y=0;y<a.h;y++) for(int x=0;x<a.w;x++){ double z=0; for(int i=-r;i<=r;i++) z+=k[i+r]*a.v[y*a.w+Math.Min(a.w-1,Math.Max(0,x+i))]; b.v[y*a.w+x]=z/t; } for(int y=0;y<a.h;y++) for(int x=0;x<a.w;x++){ double z=0; for(int i=-r;i<=r;i++) z+=k[i+r]*b.v[Math.Min(a.h-1,Math.Max(0,y+i))*a.w+x]; c.v[y*a.w+x]=z/t; } return c; }
	static double Lz(double x){ x=Math.Abs(x); if(x<1e-9) return 1; if(x>=3) return 0; double p=Math.PI*x; return 3*Math.Sin(p)*Math.Sin(p/3)/(p*p); }
	/// scaling with a Lanczos filter, colours weighted by how solid they are
	public static Img Scale(Img a,int W,int H){
		Func<int,int,double[][]> wt=(n,m)=>{ var o=new double[m][]; double s=n/(double)m,f=Math.Max(1,s); for(int i=0;i<m;i++){ double c=(i+.5)*s; int lo=(int)Math.Max(0,Math.Floor(c-3*f)),hi=(int)Math.Min(n-1,Math.Ceiling(c+3*f)); var r=new double[hi-lo+2]; r[0]=lo; double t=0; for(int k=lo;k<=hi;k++) t+=r[k-lo+1]=Lz((k+.5-c)/f); for(int k=1;k<r.Length;k++) r[k]/=t; o[i]=r; } return o; };
		var wx=wt(a.w,W); var wy=wt(a.h,H); var b=new double[W*a.h*4]; for(int y=0;y<a.h;y++) for(int x=0;x<W;x++){ var k=wx[x]; for(int i=1;i<k.Length;i++){ int z=(y*a.w+(int)k[0]+i-1)*4; double al=a.d[z+3]/255.0*k[i]; for(int c=0;c<3;c++) b[(y*W+x)*4+c]+=a.d[z+c]*al; b[(y*W+x)*4+3]+=al; } }
		var o2=new Img(W,H); for(int y=0;y<H;y++) for(int x=0;x<W;x++){ var k=wy[y]; var q=new double[4]; for(int i=1;i<k.Length;i++) for(int c=0;c<4;c++) q[c]+=b[(((int)k[0]+i-1)*W+x)*4+c]*k[i]; int z=(y*W+x)*4; if(q[3]>.002) for(int c=0;c<3;c++) o2.d[z+c]=(byte)Math.Min(255,Math.Max(0,q[c]/q[3]+.5)); o2.d[z+3]=(byte)Math.Min(255,Math.Max(0,q[3]*255+.5)); } return o2; }
	public static Img Draw(Img im,bool place){
		int n=im.w,N=n*n; double s=n/512.0; double[] bg={244,240,228},pa={247,243,232}; var C=new[]{new G(n,n),new G(n,n),new G(n,n)}; var g=new G(n,n); for(int i=0;i<N;i++){ double a=im.d[i*4+3]/255.0; for(int c=0;c<3;c++) C[c].v[i]=im.d[i*4+c]*a+bg[c]*(1-a); g.v[i]=Math.Round(C[0].v[i]*.299+C[1].v[i]*.587+C[2].v[i]*.114); }
		var h=new int[256]; foreach(double v in g.v) h[(int)v]++; int lo=0,hi=255; double cut=N*.01; while(cut>0&&lo<255){ if(cut>h[lo]) cut-=h[lo++]; else cut=0; } cut=N*.02; while(cut>0&&hi>0){ if(cut>h[hi]) cut-=h[hi--]; else cut=0; } if(hi>lo) for(int i=0;i<N;i++) g.v[i]=Math.Min(255,Math.Max(0,(g.v[i]-lo)*255/(hi-lo)));
		var inv=new G(n,n); for(int i=0;i<N;i++) inv.v[i]=255-g.v[i]; inv=Blur(inv,(place?7:9)*s); var e=Blur(g,.8*s); int m=(int)(4*s)+1; for(int c=0;c<3;c++) C[c]=Blur(C[c],3*s); var o=Img.Fill(n,n,0,0,0,255);
		G mk=null; if(place){ mk=new G(n,n); int q=(int)(n*.06); for(int y=q;y<n-q;y++) for(int x=q;x<n-q;x++) mk.v[y*n+x]=1; mk=Blur(mk,n*.035); }
		for(int y=0;y<n;y++) for(int x=0;x<n;x++){ int i=y*n+x; double sk=70+185*Math.Min(255,g.v[i]*255/(256-Math.Min(255,inv.v[i])))/255,ed=255; if(x>=m&&y>=m&&x<n-m&&y<n-m){ double q=9*e.v[i]; for(int b=-1;b<2;b++) for(int a=-1;a<2;a++) q-=e.v[i+b*n+a]; ed=255-Math.Min(255,Math.Max(0,q)*1.7); }
			double k=sk*ed/255*(165+90*Math.Pow(g.v[i]/255,.7))/255; for(int c=0;c<3;c++){ double v=pa[c]*.38+Math.Min(255,C[c].v[i]*1.25)*.62; v=v*k/255; if(place) v=pa[c]+(v-pa[c])*mk.v[i]; o.d[i*4+c]=(byte)Math.Min(255,Math.Max(0,v+.5)); } }
		var r=Scale(o,128,128); var u=Img.Fill(128,128,0,0,0,255); for(int c=0;c<3;c++){ var q=new G(128,128); for(int i=0;i<q.v.Length;i++) q.v[i]=r.d[i*4+c]; var b=Blur(q,1); for(int i=0;i<q.v.Length;i++){ double d=q.v[i]-b.v[i]; u.d[i*4+c]=(byte)Math.Min(255,Math.Max(0,q.v[i]+(Math.Abs(d)>2?d*.6:0)+.5)); } } return u; }
}

public partial class Conv {
	static readonly string[] SKIPN={"barrier","ramp","light","torch_a","smoke","sound","fire","fan","ladder_move","gatehouse_door","limiter","collision","invisible"}; static readonly double[] SWING={0,.35,-.35,.7,-.7,1.1,-1.1,1.6,-1.6,2.2,-2.2,3.1};
	static double Pct(IEnumerable<double> e,double p){ var a=e.ToArray(); Array.Sort(a); double k=(a.Length-1)*p/100; int i=(int)k; return i+1<a.Length?a[i]+(a[i+1]-a[i])*(k-i):a[i]; }
	Dictionary<string,Img> tcache=new Dictionary<string,Img>(); Img Cached(string t,int s,int to,bool opaque){ string k=t+"|"+s+"|"+to+"|"+opaque; lock(tcache){ Img r; if(tcache.TryGetValue(k,out r)) return r; } var a=D.Pic(t,s,opaque); if(to>0) a=a.Resize(to,to); lock(tcache) tcache[k]=a; return a; }
	/// picture of town, castle or village number i
	public Img PlacePic(int i,int clim){
		string scn=null; foreach(var c in i<22?new[]{"scn_town_"+(i+1)+"_walls","scn_town_"+(i+1)+"_center"}:i<70?new[]{"scn_castle_"+(i-21)+"_exterior"}:new[]{"scn_village_"+(i-69)}){ scn=c; if(File.Exists(D.P("Modules/Native/SceneObj/"+c+".sco"))) break; }
		var O=D.Scene(scn); var pr=new List<Tuple<string,SObj,bool>>(); var ent=new Dictionary<int,double[]>(); var eo=new List<int>();
		foreach(var o in O){ if(o.type==1){ if(!ent.ContainsKey(o.e)) eo.Add(o.e); ent[o.e]=o.p; } if(o.type==0){ string ms; if(D.props.TryGetValue(o.name,out ms)&&ms!="0"&&!SKIPN.Any(s=>o.name.Contains(s)||ms.Contains(s))) pr.Add(Tuple.Create(ms,o,false)); } else if(o.type==4&&D.flora.ContainsKey(o.name)&&(o.name.Contains("tree")||o.name.Contains("pine")||TREES1.Contains(o.name))){ var k=D.flora[o.name]; pr.Add(Tuple.Create(k[((o.e%k.Count)+k.Count)%k.Count],o,true)); } }
		var S3=new Scene3(); var big=new List<double[]>();
		foreach(var z in pr){ var q=D.Parts(z.Item1); if(q.Count==0) continue; if(q.Sum(m=>m.nf)>1500){ var p=D.Parts(z.Item1,1); if(p.Count>0) q=p; }
			foreach(var m in q){ var mt=D.MatOf(m.mat); string t=Data.TexKey(mt); if(D.TexPath(t)==null) continue; bool al=(mt.flags&0xF000)!=0||z.Item3; var a=FlatOf(m); if(a.n==0) continue; Place(a,z.Item2); S3.L.Add(new Obj3{V=a.P,U=a.U,F=a.F,cut=al,tex=Cached(t,256,128,!al)});
				if(!z.Item3){ var b=new double[6]; double mx=0; for(int c=0;c<3;c++){ double lo=1e9,hi=-1e9,s=0; for(int j=c;j<a.P.Length;j+=3){ lo=Math.Min(lo,a.P[j]); hi=Math.Max(hi,a.P[j]); s+=a.P[j]; } b[c]=s/a.n; b[3+c]=hi-lo; mx=Math.Max(mx,hi-lo); } if(mx>3) big.Add(b); } } }
		var w=big.Select(b=>Math.Pow(Math.Max(b[3],.5)*Math.Max(b[4],.5)*Math.Max(b[5],.5),1/3.0)).ToArray(); var ct=new double[3]; double ws=w.Sum(); for(int c=0;c<3;c++) for(int j=0;j<w.Length;j++) ct[c]+=big[j][c]*w[j]/ws;
		Func<double[]> dist=()=>big.Select(b=>Math.Sqrt((b[0]-ct[0])*(b[0]-ct[0])+(b[1]-ct[1])*(b[1]-ct[1]))).ToArray(); var d=dist(); double p85=Pct(d,85)+1; var c2=new double[3]; ws=0; for(int j=0;j<w.Length;j++) if(d[j]<p85){ ws+=w[j]; for(int c=0;c<3;c++) c2[c]+=big[j][c]*w[j]; } for(int c=0;c<3;c++) ct[c]=c2[c]/ws; double R=Math.Max(18,Pct(dist(),i>=70?80:88));
		// ground through the feet of all things, hills far away
		const int n=70; double S=R*9; var pts=eo.Select(e=>ent[e]).ToList(); pts.AddRange(new Rnd(1).Perm(pr.Count).Take(260).Select(j=>pr[j].Item2.p)); var rng=new Rnd((uint)(i*7+3)); double r1=rng.D()*6,r2=rng.D()*6; var g=new Obj3{V=new double[n*n*3],U=new double[n*n*2],F=new int[(n-1)*(n-1)*6]};
		for(int y=0;y<n;y++) for(int x=0;x<n;x++){ double X=ct[0]-S+2*S*x/(n-1),Y=ct[1]-S+2*S*y/(n-1),a=0,b=0; foreach(var p in pts){ double q=1/((X-p[0])*(X-p[0])+(Y-p[1])*(Y-p[1])+30); a+=q*p[2]; b+=q; } double far=Math.Sqrt((X-ct[0])*(X-ct[0])+(Y-ct[1])*(Y-ct[1]))/R; int k=y*n+x; g.V[k*3]=X; g.V[k*3+1]=Y; g.V[k*3+2]=a/b-.35+Math.Max(0,far-3)*R*.16*(.6+.4*Math.Sin(X/R*1.3+r1)*Math.Cos(Y/R*1.1+r2)); g.U[k*2]=X/6; g.U[k*2+1]=Y/6; }
		for(int y=0,f=0;y<n-1;y++) for(int x=0;x<n-1;x++){ int a=y*n+x; foreach(int v in new[]{a,a+1,a+n+1,a,a+n+1,a+n}) g.F[f++]=v; } var gc=clim==1?new double[]{238,240,244}:clim==2?new double[]{226,204,156}:new double[]{186,184,146}; g.tex=Img.Fill(64,64,0,0,0,255); for(int k=0;k<4096;k++){ double q=rng.Gauss()*5; for(int c=0;c<3;c++) g.tex.d[k*4+c]=(byte)Clip(gc[c]+q,0,255); } S3.L.Insert(0,g);
		double az=double.NaN; for(int k=0;k<4;k++) if(ent.ContainsKey(k)){ double x=ent[k][0]-ct[0],y=ent[k][1]-ct[1]; if(Math.Sqrt(x*x+y*y)>R*.55){ az=Math.Atan2(y,x); break; } } if(double.IsNaN(az)) az=rng.D()*6.283;
		// the side with the best view: few things in the way
		double di=R*(i>=22?1.75:1.65),top=Pct(big.Select(b=>b[2]+b[5]/2),95),best=1e9,bA=0; double[] bp=null; var T=new double[S3.L.Sum(o=>o.F.Length)*3]; int tn=0; foreach(var o in S3.L) for(int f=0;f<o.F.Length;f+=3){ for(int c=0;c<3;c++){ double a=o.V[o.F[f]*3+c]; T[tn+c]=a; T[tn+3+c]=o.V[o.F[f+1]*3+c]-a; T[tn+6+c]=o.V[o.F[f+2]*3+c]-a; } tn+=9; }
		var at=new[]{ct[0],ct[1],ct[2]+(top-ct[2])*.25}; foreach(double da in SWING) foreach(double el in i<70?new[]{.2,.3}:new[]{.24,.36,.5}){ double s=Math.Abs(da)*.05+el*.1; if(s>=best) continue; double A=az+da; var pos=new[]{ct[0]+Math.Cos(A)*di,ct[1]+Math.Sin(A)*di,ct[2]+Math.Tan(el)*di}; int hit=0; for(int u=0;u<7;u++) foreach(double v in new[]{0,.5,1}){ double k=(u/3.0-1)*R*.8; if(Scene3.Blocked(T,pos,new[]{ct[0]-Math.Sin(A)*k,ct[1]+Math.Cos(A)*k,ct[2]+v*(top-ct[2])},.5)) hit++; } s+=hit/21.0; if(s<best){ best=s; bA=A; bp=pos; } }
		S3.Camera(bp,at,38*Math.PI/180,false); S3.Sun(i%2==1?bA+1:bA-1,.75,3.2,.8); return S3.Draw(512,true,ct,R*2.2); }

	// ---------------------------------------------------------------- portraits: 6 peoples with 32 grown, dressed women each
	static readonly double[][] HC={new double[]{196,158,96},new double[]{158,112,62},new double[]{104,66,38},new double[]{66,42,28},new double[]{150,66,32},new double[]{36,30,30}}; // blond, honey, brown, dark, red, black
	static readonly string[][] FACE={new[]{"womanface_young","womanface_a","womanface_b"},new[]{"womanface_young","womanface_b","womanface_a"},new[]{"womanface_brown","womanface_brown","womanface_b"},new[]{"womanface_young","womanface_a","womanface_b"},new[]{"womanface_a","womanface_young","womanface_b"},new[]{"womanface_brown","womanface_african","womanface_brown"}};
	static readonly int[][] HAIRC={new[]{0,1,2,4,3},new[]{0,0,1,2,3},new[]{5,5,3},new[]{0,1,4,4,2},new[]{2,3,1,4},new[]{5,5,3}};
	static readonly string[][] DRESS={new[]{"lady_dress_r","red_dress","court_dress","green_dress"},new[]{"lady_dress_b","blue_dress_new","court_dress","lady_dress_g"},new[]{"khergit_lady_dress","khergit_lady_dress_b"},new[]{"blue_dress_new","woolen_dress","brown_dress","lady_dress_b"},new[]{"lady_dress_g","green_dress","brown_dress","peasant_dress_b_new"},new[]{"sarranid_lady_dress","sarranid_lady_dress_b","sarranid_common_dress"}};
	static readonly string[][] HAT={new[]{"turret_hat_r","wimple_a_new",null,null,null},new[]{"turret_hat_b","ladys_hood_new",null,null,null},new[]{"khergit_lady_hat","khergit_lady_hat_b",null,null},new[]{"wimple_b_new",null,null,null,null},new[]{"turret_hat_g","wimple_a_new",null,null,null},new[]{"head_wrapping",null,null,null}};
	static readonly string[] HAIR={"a","b","c","n","o","p","q","r","s","t","g"};
	static double[] Rot(double x,double y,double z,double a){ double c=Math.Cos(a),s=Math.Sin(a),t=1-c; return new[]{c+t*x*x,t*x*y-s*z,t*x*z+s*y,0,t*x*y+s*z,c+t*y*y,t*y*z-s*x,0,t*x*z-s*y,t*y*z+s*x,c+t*z*z,0}; }
	Obj3 Obj(Flat a,Img t,bool cut,double[] M){ if(M!=null) for(int i=0;i<a.n;i++) At(M,a.P,i*3,true); return new Obj3{V=a.P,U=a.U,F=a.F,tex=t,cut=cut}; }
	public Img WomanPic(int i){
		int f=i/32,n=i%32; var rng=new Rnd((uint)(1000+i*17)); var sc=new Scene3(); var T=new double[SK.Length][]; double[] one={1,0,0,0,0,1,0,0,0,0,1,0}; for(int b=0;b<T.Length;b++) T[b]=one;
		foreach(int h in new[]{13,18}){ int up=SK[SK[h].parent].parent; var o=RH[up]; double x=o[3],y=o[7],z=o[11]; var R=Rot(0,1,0,(x>0?1:-1)*1.25); R[3]=x-(R[0]*x+R[1]*y+R[2]*z); R[7]=y-(R[4]*x+R[5]*y+R[6]*z); R[11]=z-(R[8]*x+R[9]*y+R[10]*z); for(int b=0;b<T.Length;b++){ int q=b; while(q>=0&&q!=up) q=SK[q].parent; if(q==up) T[b]=R; } }
		foreach(var m in Need(DRESS[f][n%DRESS[f].Length],0)){ var a=FlatOf(m); int[] B; double[] W; Weights(m,out B,out W); for(int v=0;v<a.n;v++){ double x=a.P[v*3],y=a.P[v*3+1],z=a.P[v*3+2]; for(int r=0;r<3;r++){ double s=0; for(int k=0;k<3;k++){ var M=T[B[v*3+k]]; s+=W[v*3+k]*(M[r*4]*x+M[r*4+1]*y+M[r*4+2]*z+M[r*4+3]); } a.P[v*3+r]=s; } } sc.L.Add(Obj(a,Cached(D.MatOf(m.mat).tex,256,0,true),false,null)); }
		// every face is a different mix of the shapes that the original offers for faces
		var hd=D.mesh["female_head"]; int c3=hd.frames[0].p.Length,K=hd.frames.Count; var ba=new double[c3]; for(int c=0;c<c3;c++) ba[c]=Median(hd.frames.Select(q=>(double)q.p[c])); var pos=(double[])ba.Clone(); foreach(int k in rng.Perm(K-1).Take(9)){ double u=rng.Uni(-.35,.75); for(int c=0;c<c3;c++) pos[c]+=(hd.frames[k+1].p[c]-ba[c])*u; }
		var fp=pos.Select(v=>(float)v).ToArray(); var fi=D.Pic(FACE[f][(n/3+n)%FACE[f].Length],512); double br=rng.Uni(.93,1.05); for(int c=0;c<fi.d.Length;c++) if(c%4!=3) fi.d[c]=(byte)Math.Min(255,fi.d[c]*br); double hb=rng.Uni(.88,1.12); var hc=HC[HAIRC[f][(n*7+n/5)%HAIRC[f].Length]].Select(v=>v*hb).ToArray();
		foreach(bool mi in new[]{false,true}){ var a=FlatOf(hd,fp); if(mi) Mirror(a); sc.L.Add(Obj(a,fi,false,RH[9])); }
		string hat=HAT[f][(n*3+n/4)%HAT[f].Length]; if(hat==null||hat.StartsWith("turret")||hat.StartsWith("khergit")) foreach(var m in Need("woman_hair_"+HAIR[(n*4+f*3+n/11)%11],0)) sc.L.Add(Obj(FlatOf(m),Tint(Cached(D.MatOf(m.mat).tex,256,0,false),hc),true,RH[9]));
		if(hat!=null) foreach(var m in Need(hat,0)){ bool cut=(D.MatOf(m.mat).flags&0x20)!=0; sc.L.Add(Obj(FlatOf(m),Cached(D.MatOf(m.mat).tex,256,0,!cut),cut,RH[9])); }
		foreach(var o in sc.L) sc.Smooth(o); var c0=new[]{0,.06,0}; At(RH[9],c0,0,true); double fwd=RH[9][6]>0?1:-1,yaw=rng.Uni(.2,.5)*(n%2==1?1:-1); var at=new[]{c0[0],c0[1],c0[2]-.07}; sc.Camera(new[]{at[0]+Math.Sin(yaw)*1.75,at[1]+fwd*Math.Cos(yaw)*1.75,at[2]+.05},at,17*Math.PI/180,false); double A=Math.Atan2(fwd*Math.Cos(yaw),Math.Sin(yaw)); sc.Sun(A+(n%2==1?.7:-.7),.55,3,.75); return sc.Draw(512,false,at,.9); }

	// ---------------------------------------------------------------- small pictures of all things that can be carried
	static readonly string[] ICON=@"sword_medieval_a sword_medieval_d_long sword_viking_a khergit_sword_a scimitar_b arabian_sword_c falchion_new club one_handed_war_axe_b one_handed_battle_axe_c mace_b military_cleaver_c spear_f_2-9m spear_d_2-8m khergit_pike_a hunting_bow long_bow khergit_bow war_bow
		shield_heater_c shield_kite_i shield_round_a shield_round_e shield_round_b shield_kite_g norman_shield_1 shield_round_d coarse_tunic_a ragged_leather_jerkin leather_vest_a arena_armorR_new tribal_warrior_outfit_a_new byrnie_a_new haubergeon_c hauberk_a_new lamellar_armor_b mail_long_surcoat_new coat_of_plates_red full_plate_armor
		charger_new warhorse_steppe steppe_horse saddle_horse hunting_horse warhorse_sarranid courser sack bread_a sausages fish_roasted_a cheese_b cabbage honey_pot jug winery_middle_barrel mill_flour_sack butter_pot jug wool_cloth cloth_b smithy_anvil iron_hammer fur_coat cloth_a dyes icon_cow".Split(new[]{' ','\n','\r','\t'},StringSplitOptions.RemoveEmptyEntries);
	Img ItemPic(int i){
		var q=Need(ICON[i],0); if(q.Count==0) return new Img(256,256); var L=q.Select(m=>FlatOf(m)).ToList(); Func<double[]> box=()=>{ double[] b={1e9,1e9,1e9,-1e9,-1e9,-1e9}; foreach(var a in L) for(int k=0;k<a.P.Length;k++){ if(i>=27&&i<39&&Math.Abs(a.P[k-k%3])>=.55&&b[0]<-9e8) continue; b[k%3]=Math.Min(b[k%3],a.P[k]); b[3+k%3]=Math.Max(b[3+k%3],a.P[k]); } return b; };
		double[] lo={1e9,1e9,1e9},hi={-1e9,-1e9,-1e9}; foreach(var a in L) for(int k=0;k<a.P.Length;k++){ lo[k%3]=Math.Min(lo[k%3],a.P[k]); hi[k%3]=Math.Max(hi[k%3],a.P[k]); } var o=new[]{0,1,2}.OrderBy(k=>hi[k]-lo[k]).ToArray(); double[] B;
		if(i<27){ B=new double[12]; B[8+o[2]]=1; B[o[1]]=1; B[4+o[0]]=1; if(i<19) B=Mul(new[]{Math.Cos(38*Math.PI/180),0,Math.Sin(38*Math.PI/180),0,0,1,0,0,-Math.Sin(38*Math.PI/180),0,Math.Cos(38*Math.PI/180),0},B); double det=B[0]*(B[5]*B[10]-B[6]*B[9])-B[1]*(B[4]*B[10]-B[6]*B[8])+B[2]*(B[4]*B[9]-B[5]*B[8]); if(det<0) for(int k=4;k<8;k++) B[k]*=-1; if(i==19||i==20||i==21||i==23||i==25) for(int k=0;k<8;k++) B[k]*=-1; }
		else B=Rot(0,0,1,i<39?(i%2==1?.35:-.35):i<46||i==65?1.15:.5);
		var S=new Scene3(); for(int j=0;j<L.Count;j++){ var a=L[j]; for(int k=0;k<a.P.Length;k++) a.P[k]-=(lo[k%3]+hi[k%3])/2; for(int k=0;k<a.n;k++) At(B,a.P,k*3,false); var mt=D.MatOf(q[j].mat); string t=Data.TexKey(mt); if(D.TexPath(t)==null) continue; bool al=(mt.flags&0xF000)!=0; var ob=new Obj3{V=a.P,U=a.U,F=a.F,cut=al,tex=Cached(t,256,0,!al)}; S.Smooth(ob); S.L.Add(ob); }
		lo=new[]{1e9,1e9,1e9}; hi=new[]{-1e9,-1e9,-1e9}; foreach(var a in L) for(int k=0;k<a.P.Length;k++){ if(i>=27&&i<39&&Math.Abs(a.P[k-k%3])>=.55) continue; lo[k%3]=Math.Min(lo[k%3],a.P[k]); hi[k%3]=Math.Max(hi[k%3],a.P[k]); }
		var c=new[]{(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,(lo[2]+hi[2])/2}; double s=Math.Max(hi[0]-lo[0],hi[2]-lo[2])*1.06,el=i<46?.1:.45,d=10*s; int side=i<27||i>=46?-1:1; S.Camera(new[]{c[0],c[1]+side*d*Math.Cos(el),c[2]+d*Math.Sin(el)},c,s*(i<46?1:1.15),true); S.Sun((90*side+35)*Math.PI/180,.8,3.6,1.2); return S.Draw(512,false,c,s*1.4); }
	/// thin blades and bows: thicker and brighter, so that they can be told apart in the small cells
	static Img Bold(Img a,int r){
		int x0=a.w,y0=a.h,x1=0,y1=0; for(int y=0;y<a.h;y++) for(int x=0;x<a.w;x++) if(a.d[(y*a.w+x)*4+3]>0){ x0=Math.Min(x0,x); x1=Math.Max(x1,x+1); y0=Math.Min(y0,y); y1=Math.Max(y1,y+1); } if(x1<=x0) return a; int q=Math.Max(x1-x0,y1-y0); var c=new Img(q,q); c.Put(a.Crop(x0,y0,x1-x0,y1-y0),(q-x1+x0)/2,(q-y1+y0)/2); c=Ink.Scale(c,256,256);
		var o=new Img(256,256); for(int y=0;y<256;y++) for(int x=0;x<256;x++){ var m=new int[4]; for(int v=Math.Max(0,y-r);v<=Math.Min(255,y+r);v++) for(int u=Math.Max(0,x-r);u<=Math.Min(255,x+r);u++){ int z=(v*256+u)*4,al=c.d[z+3]; for(int k=0;k<3;k++) m[k]=Math.Max(m[k],c.d[z+k]*al/255); m[3]=Math.Max(m[3],al); } int w=(y*256+x)*4; for(int k=0;k<3;k++) o.d[w+k]=m[3]==0?(byte)0:(byte)Math.Min(255,Math.Min(255,m[k]*255/m[3])*1.55+22); o.d[w+3]=(byte)m[3]; } return o; }
	/// all small pictures on one sheet; the drawn ones (gems, books, jewelry ...) are part of this program
	public void Items(Img own){ var A=own; Parallel.For(0,66,i=>{ var p=ItemPic(i); if(i<19) p=Bold(p,i>=12?4:2); p=Ink.Scale(p,60,60); lock(A) A.Put(p,i%8*64+2,i/8*64+2); }); Tex("ui_items",A,T3x.ETC1A4,false); }
	public void Small(string n,Img a){ Tex(n,a,T3x.ETC1,false); }
}
