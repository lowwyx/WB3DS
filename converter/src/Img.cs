// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Pictures: DDS decoding, scaling, and writing of .t3x textures (the format of tex3ds) for the 3DS.
using System; using System.Collections.Generic; using System.IO; using System.Threading.Tasks;

public class Img {
	public int w,h; public byte[] d; public Img(int W,int H){ w=W; h=H; d=new byte[W*H*4]; }
	public static Img Fill(int w,int h,byte r,byte g,byte b,byte a){ var o=new Img(w,h); for(int i=0;i<o.d.Length;i+=4){ o.d[i]=r; o.d[i+1]=g; o.d[i+2]=b; o.d[i+3]=a; } return o; }
	public Img Crop(int x,int y,int W,int H){ var o=new Img(W,H); for(int j=0;j<H;j++) Buffer.BlockCopy(d,((y+j)*w+x)*4,o.d,j*W*4,W*4); return o; }
	public void Put(Img s,int x,int y){ for(int j=0;j<s.h;j++) Buffer.BlockCopy(s.d,j*s.w*4,d,((y+j)*w+x)*4,s.w*4); }
	public Img Resize(int W,int H){
		var a=new float[d.Length]; for(int i=0;i<a.Length;i++) a[i]=d[i]; int cw=w,ch=h;
		while(cw>=2*W&&cw%2==0){ int nw=cw/2; var o=new float[nw*ch*4]; for(int y=0;y<ch;y++) for(int x=0;x<nw;x++) for(int c=0;c<4;c++) o[(y*nw+x)*4+c]=(a[(y*cw+2*x)*4+c]+a[(y*cw+2*x+1)*4+c])/2; a=o; cw=nw; }
		while(ch>=2*H&&ch%2==0){ int nh=ch/2; var o=new float[cw*nh*4]; for(int y=0;y<nh;y++) for(int x=0;x<cw*4;x++) o[y*cw*4+x]=(a[2*y*cw*4+x]+a[(2*y+1)*cw*4+x])/2; a=o; ch=nh; }
		var r=new Img(W,H);
		for(int y=0;y<H;y++){ double sy=Math.Min(Math.Max((y+.5)*ch/H-.5,0),ch-1); int y0=(int)sy,y1=Math.Min(y0+1,ch-1); double fy=sy-y0;
			for(int x=0;x<W;x++){ double sx=Math.Min(Math.Max((x+.5)*cw/W-.5,0),cw-1); int x0=(int)sx,x1=Math.Min(x0+1,cw-1); double fx=sx-x0;
				for(int c=0;c<4;c++){ double v=(a[(y0*cw+x0)*4+c]*(1-fx)+a[(y0*cw+x1)*4+c]*fx)*(1-fy)+(a[(y1*cw+x0)*4+c]*(1-fx)+a[(y1*cw+x1)*4+c]*fx)*fy; r.d[(y*W+x)*4+c]=(byte)Math.Min(Math.Max(v+.5,0),255); } } }
		return r; }
	/// the middle of a picture, cut to the shape w x h
	public Img Cover(int W,int H,double cx,double cy){ double s=Math.Max(W/(double)w,H/(double)h); int cw=(int)(W/s),ch=(int)(H/s); return Crop((int)((w-cw)*cx),(int)((h-ch)*cy),cw,ch).Resize(W,H); }
	public double[] Mean(){ var o=Resize(1,1); return new double[]{o.d[0],o.d[1],o.d[2]}; }
	public void SavePng(string p){ using(var b=new System.Drawing.Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){ var k=b.LockBits(new System.Drawing.Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.WriteOnly,b.PixelFormat); var t=new byte[d.Length]; for(int i=0;i<t.Length;i+=4){ t[i]=d[i+2]; t[i+1]=d[i+1]; t[i+2]=d[i]; t[i+3]=d[i+3]; } System.Runtime.InteropServices.Marshal.Copy(t,0,k.Scan0,t.Length); b.UnlockBits(k); b.Save(p); } }
	public static Img FromStream(Stream s){ using(var b=new System.Drawing.Bitmap(s)){ var o=new Img(b.Width,b.Height); var k=b.LockBits(new System.Drawing.Rectangle(0,0,o.w,o.h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb); System.Runtime.InteropServices.Marshal.Copy(k.Scan0,o.d,0,o.d.Length); b.UnlockBits(k); for(int i=0;i<o.d.Length;i+=4){ byte t=o.d[i]; o.d[i]=o.d[i+2]; o.d[i+2]=t; } return o; } }
}

public static class Dds {
	static void C565(int c,int[] o,int p){ int r=(c>>11)&31,g=(c>>5)&63,b=c&31; o[p]=r*255/31; o[p+1]=g*255/63; o[p+2]=b*255/31; o[p+3]=255; }
	/// decodes the smallest stored size that is still at least maxdim large
	public static Img Load(string path,int maxdim){
		var b=File.ReadAllBytes(path); int h=BitConverter.ToInt32(b,12),w=BitConverter.ToInt32(b,16),mips=Math.Max(1,BitConverter.ToInt32(b,28)),bpp=BitConverter.ToInt32(b,88),p=128;
		string cc=System.Text.Encoding.ASCII.GetString(b,84,4); int bs=cc=="DXT1"?8:cc=="DXT3"||cc=="DXT5"?16:0;
		while(mips>1&&Math.Max(w,h)/2>=maxdim){ p+=bs>0?Math.Max(1,(w+3)/4)*Math.Max(1,(h+3)/4)*bs:w*h*bpp/8; w=Math.Max(1,w/2); h=Math.Max(1,h/2); mips--; }
		var o=new Img(w,h);
		if(bs==0){ int n=bpp/8; for(int i=0;i<w*h;i++){ o.d[i*4]=b[p+i*n+2]; o.d[i*4+1]=b[p+i*n+1]; o.d[i*4+2]=b[p+i*n]; o.d[i*4+3]=n==4?b[p+i*n+3]:(byte)255; } return o; }
		int bw=(w+3)/4,bh=(h+3)/4; var pal=new int[16]; var al=new int[8]; var av=new int[16];
		for(int by=0;by<bh;by++) for(int bx=0;bx<bw;bx++){
			int q=p+(by*bw+bx)*bs,c=q+bs-8,c0=b[c]|b[c+1]<<8,c1=b[c+2]|b[c+3]<<8; C565(c0,pal,0); C565(c1,pal,4); bool four=c0>c1||bs==16; uint bits=BitConverter.ToUInt32(b,c+4);
			for(int k=0;k<3;k++){ pal[8+k]=four?(2*pal[k]+pal[4+k])/3:(pal[k]+pal[4+k])/2; pal[12+k]=four?(pal[k]+2*pal[4+k])/3:0; } pal[11]=255; pal[15]=four?255:0;
			if(cc=="DXT3") for(int i=0;i<8;i++){ av[2*i]=(b[q+i]&15)*17; av[2*i+1]=(b[q+i]>>4)*17; }
			if(cc=="DXT5"){ int a0=b[q],a1=b[q+1]; al[0]=a0; al[1]=a1; for(int i=1;i<7;i++) al[i+1]=a0>a1?((7-i)*a0+i*a1)/7:i<5?((5-i)*a0+i*a1)/5:i==5?0:255; ulong v=0; for(int i=0;i<6;i++) v|=(ulong)b[q+2+i]<<(8*i); for(int i=0;i<16;i++) av[i]=al[(int)(v>>(3*i))&7]; }
			for(int i=0;i<16;i++){ int x=bx*4+i%4,y=by*4+i/4; if(x>=w||y>=h) continue; int k=(int)(bits>>(2*i)&3)*4,z=(y*w+x)*4; o.d[z]=(byte)pal[k]; o.d[z+1]=(byte)pal[k+1]; o.d[z+2]=(byte)pal[k+2]; o.d[z+3]=(byte)(bs==16?av[i]:pal[k+3]); } }
		return o; }
}

public static class T3x {
	public const int RGB565=3,A8=8,ETC1=12,ETC1A4=13;
	static readonly int[,] MOD={{2,8},{5,17},{9,29},{13,42},{18,60},{24,80},{33,106},{47,183}};
	static int C(int v){ return v<0?0:v>255?255:v; }
	/// best table and pixel values for one half of a block with a fixed base colour
	static long Half(int[] px,bool flip,int half,int r,int g,int b,long stop,out int table,out uint idx){
		table=0; idx=0; long best=long.MaxValue;
		for(int t=0;t<8;t++){ long e=0; uint id=0; int s=MOD[t,0],l=MOD[t,1];
			for(int i=0;i<16&&e<best;i++){ int x=i&3,y=i>>2; if((flip?y>>1:x>>1)!=half) continue; int R=px[i*4],G=px[i*4+1],B=px[i*4+2]; long be=long.MaxValue; uint bi=0;
				for(uint k=0;k<4;k++){ int m=(k&1)!=0?l:s; if((k&2)!=0) m=-m; int dr=C(r+m)-R,dg=C(g+m)-G,db=C(b+m)-B; long q=3*dr*dr+6*dg*dg+db*db; if(q<be){ be=q; bi=k; } }
				e+=be; int n=x*4+y; id|=(bi&1)<<n|(bi>>1)<<(n+16); }
			if(e<best){ best=e; table=t; idx=id; if(best==0) break; } }
		return best; }
	static ulong Block(int[] px){
		long best=long.MaxValue; ulong res=0; var av=new double[2,3];
		for(int fl=0;fl<2;fl++){ bool flip=fl==1; for(int h=0;h<2;h++) for(int c=0;c<3;c++) av[h,c]=0;
			for(int i=0;i<16;i++){ int h=flip?(i>>2)>>1:(i&3)>>1; for(int c=0;c<3;c++) av[h,c]+=px[i*4+c]/8.0; }
			// two free colours with 4 bits each
			ulong hi=0; long err=0; uint ids=0; var tb=new int[2];
			for(int h=0;h<2;h++){ long be=long.MaxValue; int[] bc=null; int bt=0; uint bi=0; for(int o=-1;o<2;o++){ int r=C17(av[h,0]+o*9),g=C17(av[h,1]+o*9),b=C17(av[h,2]+o*9); int t; uint id; long e=Half(px,flip,h,r*17,g*17,b*17,be,out t,out id); if(e<be){ be=e; bc=new[]{r,g,b}; bt=t; bi=id; } } err+=be; tb[h]=bt; ids|=bi; for(int c=0;c<3;c++) hi|=(ulong)bc[c]<<(28-8*c-4*h); }
			if(err<best){ best=err; res=(hi|(ulong)tb[0]<<5|(ulong)tb[1]<<2|(ulong)fl)<<32|ids; }
			// one colour with 5 bits and a small difference to the second one
			var q=new int[2,3]; bool ok=true; for(int h=0;h<2;h++) for(int c=0;c<3;c++) q[h,c]=(int)Math.Round(av[h,c]*31/255); for(int c=0;c<3;c++){ int df=q[1,c]-q[0,c]; if(df<-4||df>3) ok=false; } if(!ok) continue;
			err=0; ids=0; hi=0; var sh=new int[2]; long[] b2={long.MaxValue,long.MaxValue}; uint[] i2=new uint[2]; int[] t2=new int[2];
			for(int h=0;h<2;h++) for(int o=0;o<1;o++){ int r=q[h,0]<<3|q[h,0]>>2,g=q[h,1]<<3|q[h,1]>>2,b=q[h,2]<<3|q[h,2]>>2; int t; uint id; long e=Half(px,flip,h,r,g,b,b2[h],out t,out id); b2[h]=e; i2[h]=id; t2[h]=t; }
			err=b2[0]+b2[1]; if(err<best){ best=err; for(int c=0;c<3;c++) hi|=(ulong)q[0,c]<<(27-8*c)|(ulong)((q[1,c]-q[0,c])&7)<<(24-8*c); res=(hi|(ulong)t2[0]<<5|(ulong)t2[1]<<2|2|(ulong)fl)<<32|i2[0]|i2[1]; } }
		return res; }
	static int C17(double v){ int k=(int)Math.Round(v/17); return k<0?0:k>15?15:k; }
	static readonly int[] MX={0,1,0,1,2,3,2,3,0,1,0,1,2,3,2,3},MY={0,0,1,1,0,0,1,1,2,2,3,3,2,2,3,3};
	static byte[] Level(Img a,int f){
		int w=a.w,h=a.h; if(f==ETC1||f==ETC1A4){
			int bs=f==ETC1?8:16,n=w*h/16; var o=new byte[n*bs]; int tw=w/8;
			Parallel.For(0,n,()=>new int[64],(i,st,px)=>{ int tile=i/4,q=i%4,bx=(tile%tw)*8+(q&1)*4,by=(tile/tw)*8+(q>>1)*4; for(int k=0;k<16;k++){ int z=((by+(k>>2))*w+bx+(k&3))*4; for(int c=0;c<4;c++) px[k*4+c]=a.d[z+c]; }
				int p=i*bs; if(bs==16){ ulong al=0; for(int k=0;k<16;k++) al|=(ulong)((px[k*4+3]*15+127)/255)<<(4*((k&3)*4+(k>>2))); BitConverter.GetBytes(al).CopyTo(o,p); p+=8;
					int s=0,cr=0,cg=0,cb=0; for(int k=0;k<16;k++) if(px[k*4+3]>8){ s++; cr+=px[k*4]; cg+=px[k*4+1]; cb+=px[k*4+2]; } if(s>0&&s<16) for(int k=0;k<16;k++) if(px[k*4+3]<=8){ px[k*4]=cr/s; px[k*4+1]=cg/s; px[k*4+2]=cb/s; } }
				BitConverter.GetBytes(Block(px)).CopyTo(o,p); return px; },px=>{});
			return o; }
		int by1=f==A8?1:2; var r=new byte[w*h*by1]; int pos=0;
		for(int ty=0;ty<h;ty+=8) for(int tx=0;tx<w;tx+=8) for(int m=0;m<64;m++){ int x=(m&1)|(m>>1&2)|(m>>2&4),y=(m>>1&1)|(m>>2&2)|(m>>3&4),z=((ty+y)*w+tx+x)*4; if(f==A8) r[pos++]=a.d[z+3]; else { int c=(a.d[z]*31+127)/255<<11|(a.d[z+1]*63+127)/255<<5|(a.d[z+2]*31+127)/255; r[pos++]=(byte)c; r[pos++]=(byte)(c>>8); } }
		return r; }
	static Img Half2(Img a){ var o=new Img(a.w/2,a.h/2); for(int y=0;y<o.h;y++) for(int x=0;x<o.w;x++){ int s=0,q=(y*o.w+x)*4; for(int k=0;k<4;k++) s+=a.d[((2*y+(k>>1))*a.w+2*x+(k&1))*4+3]; for(int c=0;c<3;c++){ int v=0; for(int k=0;k<4;k++){ int z=((2*y+(k>>1))*a.w+2*x+(k&1))*4; v+=a.d[z+c]*(s>0?a.d[z+3]:1); } o.d[q+c]=(byte)(v/(s>0?s:4)); } o.d[q+3]=(byte)((s+2)/4); } return o; }
	static int L2(int v){ int n=0; while(1<<n<v) n++; return n-3; }
	public static byte[] Make(Img a,int f,bool mip){
		if((a.w&a.w-1)!=0||(a.h&a.h-1)!=0) throw new Exception("size of a texture must be a power of two"); var L=new List<byte[]>(); int n=0; var c=a; L.Add(Level(c,f)); if(mip) while(Math.Min(c.w,c.h)>8){ c=Half2(c); L.Add(Level(c,f)); n++; }
		int size=0; foreach(var x in L) size+=x.Length; var o=new MemoryStream(); var w=new BinaryWriter(o); w.Write((ushort)1); w.Write((byte)(L2(a.w)|L2(a.h)<<3)); w.Write((byte)f); w.Write((byte)n);
		foreach(int v in new[]{a.w,a.h,0,1024,1024,0}) w.Write((ushort)v); w.Write((uint)size<<8); foreach(var x in L) w.Write(x); return o.ToArray(); }
}
