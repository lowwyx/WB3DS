// WB3DS converter, Copyright (C) 2026 WB3DS contributors
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Puts the converted data into the game: makes a complete .3dsx and a complete .cia from the empty ones inside of the converter.
using System; using System.Collections.Generic; using System.IO; using System.Security.Cryptography;

public static class Pack {
	const int BLOCK=0x1000;
	static int Al(int v,int a){ return (v+a-1)/a*a; }
	static long Al(long v,int a){ return (v+a-1)/a*a; }
	static void U32(byte[] b,int p,uint v){ BitConverter.GetBytes(v).CopyTo(b,p); }
	static void U64(byte[] b,int p,long v){ BitConverter.GetBytes(v).CopyTo(b,p); }
	static byte[] BE(long v){ var b=BitConverter.GetBytes(v); Array.Reverse(b); return b; }
	static byte[] Sha(byte[] b,int p,int n){ using(var h=SHA256.Create()) return h.ComputeHash(b,p,n); }

	/// .3dsx: the data is simply added at the end, the header says where
	public static void Dsx(byte[] game,string data,string outfile){
		if(game[0]!='3'||game[1]!='D'||BitConverter.ToUInt16(game,4)<0x2C) throw new Exception("game.3dsx"); int at=Al(game.Length,16); var head=new byte[at]; game.CopyTo(head,0); U32(head,0x28,(uint)at);
		using(var o=File.Create(outfile)) using(var i=File.OpenRead(data)){ o.Write(head,0,at); i.CopyTo(o); } }

	/// hashes of all blocks, the last one filled up with zeros
	static byte[] Hashes(Stream s,long size){ var r=new MemoryStream(); var b=new byte[BLOCK]; using(var h=SHA256.Create()) for(long p=0;p<size;p+=BLOCK){ Array.Clear(b,0,BLOCK); int n=(int)Math.Min(BLOCK,size-p),k=0; while(k<n){ int g=s.Read(b,k,n-k); if(g<=0) throw new EndOfStreamException(); k+=g; } r.Write(h.ComputeHash(b),0,32); } return r.ToArray(); }

	/// .cia: exchanges the data area (RomFS) of the only content and renews all sizes and hashes that belong to it
	public static void Cia(byte[] t,string data,string outfile){
		Func<int,int> u=p=>BitConverter.ToInt32(t,p); int cert=Al(u(0),64),tik=Al(cert+u(8),64),tmd=Al(tik+u(12),64),con=Al(tmd+u(16),64),metaSize=u(20); long oldsize=BitConverter.ToInt64(t,24); int meta=(int)Al(con+oldsize,64);
		if(t[con+0x100]!='N'||t[con+0x103]!='H'||u(con+0x1B0)==0) throw new Exception("game.cia"); int unit=0x200<<t[con+0x18E],rom=u(con+0x1B0)*unit;
		// hash tree over the data: level 3 is the data itself, level 2 and 1 are hashes of the level below, the master hash is in the header
		long size=new FileInfo(data).Length; byte[] l2,l1,l0; using(var i=File.OpenRead(data)) l2=Hashes(i,size); l1=Hashes(new MemoryStream(l2),l2.Length); l0=Hashes(new MemoryStream(l1),l1.Length);
		int body=Al(0x60+l0.Length,BLOCK); var h=new byte[body]; h[0]=(byte)'I'; h[1]=(byte)'V'; h[2]=(byte)'F'; h[3]=(byte)'C'; U32(h,4,0x10000); U32(h,8,(uint)l0.Length);
		long at=0; int q=12; foreach(long n in new long[]{l1.Length,l2.Length,size}){ U64(h,q,at); U64(h,q+8,n); U32(h,q+16,12); q+=24; at+=Al(n,BLOCK); } U32(h,q,0x5C); l0.CopyTo(h,0x60);
		long romsize=Al(body+Al(size,BLOCK)+Al(l1.Length,BLOCK)+Al(l2.Length,BLOCK),unit),total=rom+romsize; int region=Al(0x60+l0.Length,unit);
		// header of the content
		var top=new byte[rom]; Array.Copy(t,con,top,0,rom); U32(top,0x104,(uint)(total/unit)); U32(top,0x1B4,(uint)(romsize/unit)); U32(top,0x1B8,(uint)(region/unit)); Sha(h,0,region).CopyTo(top,0x1E0);
		using(var o=File.Create(outfile)) using(var sha=SHA256.Create()){
			var pre=new byte[con]; Array.Copy(t,pre,con); U64(pre,24,total); o.Write(pre,0,con);
			Action<byte[],int> w=(b,n)=>{ o.Write(b,0,n); sha.TransformBlock(b,0,n,null,0); }; Action<long> pad=n=>{ if(n>0) w(new byte[n],(int)n); };
			w(top,rom); w(h,body); var buf=new byte[1<<20]; using(var i=File.OpenRead(data)){ int n; while((n=i.Read(buf,0,buf.Length))>0) w(buf,n); } pad(Al(size,BLOCK)-size); foreach(var l in new[]{l1,l2}){ w(l,l.Length); pad(Al(l.Length,BLOCK)-l.Length); } pad(con+total-o.Position); sha.TransformFinalBlock(new byte[0],0,0);
			if(metaSize>0){ long m=Al(o.Position,64); o.Write(new byte[64],0,(int)(m-o.Position)); o.Write(t,meta,t.Length-meta); }
			// title information (big endian): size and hash of the content, then the hashes above it
			int sig=new Dictionary<int,int>{{0x10003,0x240},{0x10004,0x140},{0x10005,0x80}}[t[tmd]<<24|t[tmd+1]<<16|t[tmd+2]<<8|t[tmd+3]],info=tmd+sig+0xC4,chunk=info+64*0x24; BE(total).CopyTo(pre,chunk+8); sha.Hash.CopyTo(pre,chunk+16); Sha(pre,chunk,0x30).CopyTo(pre,info+4); Sha(pre,info,64*0x24).CopyTo(pre,tmd+sig+0xA4);
			o.Position=0; o.Write(pre,0,con); } }
}
