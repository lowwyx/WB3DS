/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
#include "engine.h"
bool g_sound; int g_musicvol=70; static s16*sfx; static struct{u32 o,n;}*si; static ndspWaveBuf wb[16]; static int nextc=1;
/* ---- streamed IMA ADPCM music ---- */
#define MB 6
#define BS 4096
static FILE*mf; static u32 mblocks,mrate,mpos; static bool mloop; static ndspWaveBuf mw[MB]; static s16*md; static char mname[16]; static u8 raw[516*4]; static u8 dummy[0x400] __attribute__((aligned(0x1000)));
static const s8 ix[8]={-1,-1,-1,-1,2,4,6,8};
static const u16 st[89]={7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,22385,24623,27086,29794,32767};
static void block(const u8*b,s16*o){ int p=(s16)(b[0]|b[1]<<8),i=b[2]; b+=4; for(int n=0;n<1024;n++){ int c=(b[n>>1]>>((n&1)*4))&15,s=st[i],d=s>>3; if(c&4)d+=s; if(c&2)d+=s>>1; if(c&1)d+=s>>2; p+=c&8?-d:d; if(p>32767)p=32767; if(p<-32768)p=-32768; i+=ix[c&7]; if(i<0)i=0; if(i>88)i=88; o[n]=p; } }
static bool have_dsp(void){ FILE*f=fopen("sdmc:/3ds/dspfirm.cdc","rb"); if(f){ fclose(f); return true; } return false; }
void snd_init(void){
	/* An emulator with high level audio does not need the DSP firmware dump, real consoles do. */
	s64 emu=0; Result r=svcGetSystemInfo(&emu,0x20000,0); if(!have_dsp()&&R_SUCCEEDED(r)&&emu) ndspUseComponent(dummy,sizeof dummy,0xFF,0xFF);
	if(R_FAILED(ndspInit())) return;
	ndspSetOutputMode(NDSP_OUTPUT_STEREO); FILE*f=fopen("romfs:/sfx.bin","rb"); if(!f) return; u32 n; fread(&n,4,1,f); si=malloc(8*n); fread(si,8,n,f); long a=ftell(f); fseek(f,0,SEEK_END); long s=ftell(f)-a; fseek(f,a,SEEK_SET); sfx=linearAlloc(s); if(!sfx){ fclose(f); return; } fread(sfx,1,s,f); fclose(f); DSP_FlushDataCache(sfx,s);
	md=linearAlloc(MB*BS*2); if(!md) return;
	for(int i=0;i<16;i++){ ndspChnReset(i); ndspChnSetInterp(i,NDSP_INTERP_LINEAR); ndspChnSetRate(i,i?22050:24000); ndspChnSetFormat(i,NDSP_FORMAT_MONO_PCM16); }
	g_sound=true; }
void snd_exit(void){ if(g_sound) ndspExit(); if(mf) fclose(mf); }
void snd_play(int f,int c,float v,float pan){ if(!g_sound||v<.02f) return; int ch=-1; for(int k=0;k<15;k++){ int q=1+(nextc-1+k)%15; if(wb[q].status==NDSP_WBUF_FREE||wb[q].status==NDSP_WBUF_DONE){ ch=q; break; } } if(ch<0) return; nextc=1+ch%15;
	int k=f+rand()%c; float mix[12]={0}; pan=clampf(pan,-1,1); mix[0]=v*clampf(1-pan,0,1); mix[1]=v*clampf(1+pan,0,1); ndspChnSetMix(ch,mix); ndspChnSetRate(ch,22050*rndr(.94f,1.06f)); memset(&wb[ch],0,sizeof wb[ch]); wb[ch].data_pcm16=sfx+si[k].o/2; wb[ch].nsamples=si[k].n; ndspChnWaveBufAdd(ch,&wb[ch]); }
void snd_at(int f,int c,V3 p,float v){ float x=p.x-cam.pos.x,y=p.y-cam.pos.y,d=sqrtf(x*x+y*y); if(d>60) return; v*=1/(1+d*d*.006f); snd_play(f,c,v,d<.5f?0:(x*cosf(cam.yaw)+y*sinf(cam.yaw))/d*.7f); }
static bool fill(int i){ s16*o=md+i*BS; for(int k=0;k<4;k++){ if(mpos>=mblocks){ if(!mloop){ if(!k) return false; memset(o+k*1024,0,(4-k)*2048); break; } mpos=0; fseek(mf,8,SEEK_SET); } if(fread(raw,1,516,mf)!=516) return false; block(raw,o+k*1024); mpos++; } DSP_FlushDataCache(o,BS*2); memset(&mw[i],0,sizeof mw[i]); mw[i].data_pcm16=o; mw[i].nsamples=BS; ndspChnWaveBufAdd(0,&mw[i]); return true; }
void music(const char*n,bool loop){ if(!g_sound||!strcmp(n,mname)) return; ndspChnWaveBufClear(0); if(mf) fclose(mf); mf=NULL; snprintf(mname,16,"%s",n); if(!*n) return; char p[48]; snprintf(p,48,"romfs:/mus_%s.ima",n); mf=fopen(p,"rb"); if(!mf) return; fread(&mblocks,4,1,mf); fread(&mrate,4,1,mf); mpos=0; mloop=loop; ndspChnSetRate(0,mrate); for(int i=0;i<MB;i++) if(!fill(i)) break; }
void snd_update(void){ if(!g_sound||!mf) return; float m[12]={0}; m[0]=m[1]=g_musicvol*.0065f; ndspChnSetMix(0,m); for(int i=0;i<MB;i++) if(mw[i].status==NDSP_WBUF_DONE&&!fill(i)) break; }
