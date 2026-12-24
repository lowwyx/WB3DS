/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
#include "engine.h"
#include "world_shbin.h"
#include "skin_shbin.h"
#include "morph_shbin.h"
#define DTF (GX_TRANSFER_FLIP_VERT(0)|GX_TRANSFER_OUT_TILED(0)|GX_TRANSFER_RAW_COPY(0)|GX_TRANSFER_IN_FORMAT(GX_TRANSFER_FMT_RGBA8)|GX_TRANSFER_OUT_FORMAT(GX_TRANSFER_FMT_RGB8)|GX_TRANSFER_SCALING(GX_TRANSFER_SCALE_NO))
C3D_RenderTarget *rtTop,*rtTopR,*rtBot; Cam cam; int g_tris; Map map;
static DVLB_s *dw,*ds,*dm; static shaderProgram_s pw,ps,pm; static int umVP,umB,umW,umL,umA,umD; static C3D_AttrInfo aiM; static int uwVP,usVP,usB,usL,usA,usD; static C3D_AttrInfo aiW,aiS; static C3D_Mtx VP; static C3D_FogLut fog;
static float cR[3],cU[3],cF[3]; static V3 eyep; static int cur=-1;
static const float FOVY=52*PI/180;

M34 m34mul(const M34*a,const M34*b){ M34 o; for(int i=0;i<3;i++) for(int j=0;j<4;j++) o.m[i][j]=a->m[i][0]*b->m[0][j]+a->m[i][1]*b->m[1][j]+a->m[i][2]*b->m[2][j]+(j==3?a->m[i][3]:0); return o; }
M34 m34pos(V3 p,float y){ float c=cosf(y),s=sinf(y); M34 o={{{c,-s,0,p.x},{s,c,0,p.y},{0,0,1,p.z}}}; return o; }

/* ---------------------------------------------------------------- files */
static void*slurp(const char*p,u32*n,bool linear){ FILE*f=fopen(p,"rb"); if(!f) return NULL; fseek(f,0,SEEK_END); long s=ftell(f); fseek(f,0,SEEK_SET); void*b=linear?linearAlloc(s):malloc(s); if(b&&fread(b,1,s,f)!=(size_t)s){ if(linear)linearFree(b); else free(b); b=NULL; } fclose(f); if(n)*n=s; return b; }
static float mapfar=170; static C3D_Tex*last2d;
#define MAXTEX 220
static Tex texs[MAXTEX]; static Mesh meshes[170]; static int nmesh;
Tex*tex_get(const char*name,int m){
	int fr=-1; for(int i=0;i<MAXTEX;i++){ if(texs[i].name[0]&&!strcmp(texs[i].name,name)) return &texs[i]; if(!texs[i].name[0]&&fr<0) fr=i; }
	if(fr<0) return &texs[0];
	Tex*t=&texs[fr]; char p[64]; snprintf(p,64,"romfs:/%s.t3x",name); u32 n; void*d=slurp(p,&n,false); strncpy(t->name,name,31); t->map=m; t->ok=false;
	if(d){ Tex3DS_Texture x=Tex3DS_TextureImport(d,n,&t->tex,NULL,false); if(x){ Tex3DS_TextureFree(x); t->ok=true; bool mip=t->tex.maxLevel>0; C3D_TexSetFilter(&t->tex,GPU_LINEAR,GPU_LINEAR); if(mip) C3D_TexSetFilterMipmap(&t->tex,GPU_LINEAR); GPU_TEXTURE_WRAP_PARAM w=(name[0]=='t'||name[0]=='w'||name[0]=='s')?GPU_REPEAT:GPU_CLAMP_TO_EDGE; C3D_TexSetWrap(&t->tex,w,w); } free(d); }
	return t; }
Tex*tex_pic(const char*name){ static Tex*s[2]; static int n; for(int i=0;i<2;i++) if(s[i]&&!strcmp(s[i]->name,name)) return s[i]; n^=1; if(s[n]){ if(s[n]->ok) C3D_TexDelete(&s[n]->tex); if(last2d==&s[n]->tex) last2d=NULL; s[n]->name[0]=0; s[n]->ok=false; } return s[n]=tex_get(name,0); } /* only the last two are kept */
Mesh*mesh_get(const char*name){
	for(int i=0;i<nmesh;i++) if(!strcmp(meshes[i].name,name)) return &meshes[i];
	if(nmesh>=170) return NULL;
	char p[64]; snprintf(p,64,"romfs:/%s.msh",name); u8*d=slurp(p,NULL,true); if(!d) return NULL;
	Mesh*m=&meshes[nmesh++]; memset(m,0,sizeof*m); strncpy(m->name,name,31); m->nlod=*(u32*)d; u32*h=(u32*)d+1; u8*q=d+4+8*m->nlod;
	/* vertex data must be 8-byte friendly: header is 4+8n bytes, positions are s16 so 4-byte alignment is enough */
	for(int i=0;i<m->nlod;i++){ m->l[i].nv=h[i*2]; m->l[i].ni=h[i*2+1]; m->l[i].v=q; q+=24*m->l[i].nv; m->l[i].i=(u16*)q; q+=(m->l[i].ni*2+3)&~3; }
	GSPGPU_FlushDataCache(d,q-d); return m; }

/* ---------------------------------------------------------------- animation */
typedef struct { char name[12]; u16 nb,nf; float dur; u32 loop,ofs; } Clip;
static u8*ad; static Clip*clips; typedef struct { int p; V3 t; M34 inv; } Bone; static Bone sk[2][28]; static int nsk[2];
void anim_load(void){ ad=slurp("romfs:/anims.bin",NULL,false); clips=(Clip*)(ad+16); u8*d=slurp("romfs:/skel.bin",NULL,false),*q=d; for(int s=0;s<2;s++){ memcpy(&nsk[s],q,4); q+=4; for(int i=0;i<nsk[s];i++){ memcpy(&sk[s][i],q,sizeof(Bone)); q+=sizeof(Bone); } } free(d); }
float clip_len(int c){ return clips[c].dur; } bool clip_loop(int c){ return clips[c].loop; }
void pose_sample(int c,float t,Pose*o){
	Clip*k=&clips[c]; float f=t/k->dur*(k->nf-1); if(k->loop){ f=fmodf(f,k->nf-1); if(f<0)f+=k->nf-1; } else f=clampf(f,0,k->nf-1.001f);
	int i=(int)f; if(i>k->nf-2)i=k->nf-2; float a=f-i,b=1-a; int st=4+4*k->nb; s16*p=(s16*)(ad+k->ofs)+i*st,*n=p+st; const float K=1/8192.f,Q=1/32767.f;
	o->root=v3((p[0]*b+n[0]*a)*K,(p[1]*b+n[1]*a)*K,(p[2]*b+n[2]*a)*K); p+=4;n+=4;
	for(int j=0;j<k->nb;j++,p+=4,n+=4) for(int e=0;e<4;e++) o->q[j][e]=(p[e]*b+n[e]*a)*Q; }
void pose_mix(Pose*a,const Pose*b,float w,int from){ if(w<=0)return; if(w>1)w=1; for(int i=from;i<28;i++){ const float*q=b->q[i]; float*p=a->q[i]; float d=p[0]*q[0]+p[1]*q[1]+p[2]*q[2]+p[3]*q[3],s=d<0?-w:w; for(int e=0;e<4;e++) p[e]=p[e]*(1-w)+q[e]*s; } if(!from){ a->root.x+=(b->root.x-a->root.x)*w; a->root.y+=(b->root.y-a->root.y)*w; a->root.z+=(b->root.z-a->root.z)*w; } }
void pose_matrices(const Pose*p,int h,const M34*W,M34*G){
	for(int i=0;i<nsk[h];i++){ const float*q=p->q[i]; float l=q[0]*q[0]+q[1]*q[1]+q[2]*q[2]+q[3]*q[3],s=l>0?2/l:0,x=q[0],y=q[1],z=q[2],w=q[3]; Bone*b=&sk[h][i];
		M34 m={{{1-s*(y*y+z*z),s*(x*y-w*z),s*(x*z+w*y),b->t.x},{s*(x*y+w*z),1-s*(x*x+z*z),s*(y*z-w*x),b->t.y},{s*(x*z-w*y),s*(y*z+w*x),1-s*(x*x+y*y),b->t.z}}};
		if(b->p<0){ m.m[0][3]+=p->root.x; m.m[1][3]+=p->root.y; m.m[2][3]+=p->root.z; G[i]=m34mul(W,&m); } else G[i]=m34mul(&G[b->p],&m); } }

/* ---------------------------------------------------------------- map */
typedef struct { char id[4]; u32 n,gn,nb,nv,ni,ntex,arena,z; float size,cs,z2; float sp[4]; float fog[4]; } MapHd;

bool map_load(const char*name){
	if(map.ok&&!strcmp(map.name,name)) return true;
	C3D_FrameSync();
	if(map.ok){ free(map.h);free(map.grid);free(map.b);linearFree(map.v);linearFree(map.i); for(int i=0;i<MAXTEX;i++) if(texs[i].map&&texs[i].name[0]){ if(texs[i].ok)C3D_TexDelete(&texs[i].tex); memset(&texs[i],0,sizeof(Tex)); } map.ok=false; }
	char p[64]; snprintf(p,64,"romfs:/map_%s.bin",name); FILE*f=fopen(p,"rb"); if(!f) return false; setvbuf(f,NULL,_IOFBF,32768);
	MapHd h; fread(&h,sizeof h,1,f); mapfar=!h.arena&&h.ni>300000?72:170; map.n=h.n;map.gn=h.gn;map.stride=(h.gn+7)/8;map.nb=h.nb;map.ntex=h.ntex;map.arena=h.arena;map.size=h.size;map.cs=h.cs; memcpy(map.sp,h.sp,16); memcpy(map.fog,h.fog,16);
	char tn[65][32]; fread(tn,32,h.ntex+1,f);
	map.h=malloc(4*h.n*h.n); fread(map.h,4,h.n*h.n,f); map.grid=malloc(map.stride*h.gn); fread(map.grid,1,map.stride*h.gn,f); map.b=malloc(sizeof(Batch)*h.nb); fread(map.b,sizeof(Batch),h.nb,f);
	map.v=linearAlloc(24*h.nv); map.i=linearAlloc(2*h.ni+4); if(!map.v||!map.i){ fclose(f); return false; }
	fread(map.v,24,h.nv,f); fread(map.i,2,h.ni,f); fclose(f); GSPGPU_FlushDataCache(map.v,24*h.nv); GSPGPU_FlushDataCache(map.i,2*h.ni);
	for(u32 i=0;i<h.ntex;i++) map.tex[i]=tex_get(tn[i],1);
	map.sky=tex_get(tn[h.ntex],1); map.skym=mesh_get(tn[h.ntex]); strncpy(map.name,name,15); map.ok=true; return true; }
float map_h(float x,float y){ if(!map.ok) return 0; float u=clampf(x/map.cs,0,map.n-1.01f),v=clampf(y/map.cs,0,map.n-1.01f); int i=u,j=v; float a=u-i,b=v-j,*h=map.h+j*map.n+i;
	/* same diagonal as the rendered terrain triangles */
	if(a>b) return h[0]+(h[1]-h[0])*a+(h[map.n+1]-h[1])*b; return h[0]+(h[map.n+1]-h[map.n])*a+(h[map.n]-h[0])*b; }
bool map_block(float x,float y){ int i=x*2,j=y*2; float e=map.arena?4:20; if(i<0||j<0||i>=map.gn||j>=map.gn) return true; if(x<e||y<e||x>map.size-e||y>map.size-e) return true; return map.grid[j*map.stride+(i>>3)]>>(i&7)&1; }
bool map_los(float x0,float y0,float x1,float y1){ float d=hypotf(x1-x0,y1-y0); int n=d/.5f+1; for(int i=1;i<n;i++){ float t=(float)i/n; if(map_block(x0+(x1-x0)*t,y0+(y1-y0)*t)) return false; } return true; }

/* ---------------------------------------------------------------- gpu */
static C3D_Tex white;
typedef struct { float p[3],u[2]; u32 c; } DV; static DV*dyn[2]; static int dynn,dynf;
#define MAXDYN 6000
void gfx_init(void){
	gfxInitDefault(); gfxSet3D(true); C3D_Init(C3D_DEFAULT_CMDBUF_SIZE*4); C2D_Init(2048); C2D_Prepare();
	rtTop=C3D_RenderTargetCreate(240,400,GPU_RB_RGBA8,GPU_RB_DEPTH24_STENCIL8); rtTopR=C3D_RenderTargetCreate(240,400,GPU_RB_RGBA8,GPU_RB_DEPTH24_STENCIL8); rtBot=C3D_RenderTargetCreate(240,320,GPU_RB_RGBA8,GPU_RB_DEPTH24_STENCIL8);
	C3D_RenderTargetSetOutput(rtTop,GFX_TOP,GFX_LEFT,DTF); C3D_RenderTargetSetOutput(rtTopR,GFX_TOP,GFX_RIGHT,DTF); C3D_RenderTargetSetOutput(rtBot,GFX_BOTTOM,GFX_LEFT,DTF);
	dw=DVLB_ParseFile((u32*)world_shbin,world_shbin_size); shaderProgramInit(&pw); shaderProgramSetVsh(&pw,&dw->DVLE[0]); uwVP=shaderInstanceGetUniformLocation(pw.vertexShader,"viewproj");
	ds=DVLB_ParseFile((u32*)skin_shbin,skin_shbin_size); shaderProgramInit(&ps); shaderProgramSetVsh(&ps,&ds->DVLE[0]);
	usVP=shaderInstanceGetUniformLocation(ps.vertexShader,"viewproj"); usB=shaderInstanceGetUniformLocation(ps.vertexShader,"bones"); usL=shaderInstanceGetUniformLocation(ps.vertexShader,"light"); usA=shaderInstanceGetUniformLocation(ps.vertexShader,"ambient"); usD=shaderInstanceGetUniformLocation(ps.vertexShader,"diffuse");
	dm=DVLB_ParseFile((u32*)morph_shbin,morph_shbin_size); shaderProgramInit(&pm); shaderProgramSetVsh(&pm,&dm->DVLE[0]);
	#define UM(n) shaderInstanceGetUniformLocation(pm.vertexShader,n)
	umVP=UM("viewproj"); umB=UM("bone"); umW=UM("wt"); umL=UM("light"); umA=UM("ambient"); umD=UM("diffuse");
	AttrInfo_Init(&aiM); for(int i=0;i<3;i++){ AttrInfo_AddLoader(&aiM,i*2,GPU_SHORT,4); AttrInfo_AddLoader(&aiM,i*2+1,GPU_BYTE,4); } AttrInfo_AddLoader(&aiM,6,GPU_SHORT,2);
	AttrInfo_Init(&aiW); AttrInfo_AddLoader(&aiW,0,GPU_FLOAT,3); AttrInfo_AddLoader(&aiW,1,GPU_FLOAT,2); AttrInfo_AddLoader(&aiW,2,GPU_UNSIGNED_BYTE,4);
	AttrInfo_Init(&aiS); AttrInfo_AddLoader(&aiS,0,GPU_SHORT,4); AttrInfo_AddLoader(&aiS,1,GPU_BYTE,4); AttrInfo_AddLoader(&aiS,2,GPU_SHORT,2); AttrInfo_AddLoader(&aiS,3,GPU_UNSIGNED_BYTE,4); AttrInfo_AddLoader(&aiS,4,GPU_UNSIGNED_BYTE,4);
	for(int i=0;i<2;i++) dyn[i]=linearAlloc(sizeof(DV)*MAXDYN);
	C3D_TexInit(&white,8,8,GPU_RGBA8); memset(white.data,0xff,white.size); C3D_TexFlush(&white);
}
static void setprog(int p){
	if(cur==p) return; cur=p; if(p==2){ C3D_BindProgram(&pm); C3D_SetAttrInfo(&aiM); C3D_FVUnifMtx4x4(GPU_VERTEX_SHADER,umVP,&VP); C3D_FVUnifSet(GPU_VERTEX_SHADER,umL,.45f,-.5f,.74f,0); return; }
	C3D_BindProgram(p?&ps:&pw); C3D_SetAttrInfo(p?&aiS:&aiW); C3D_FVUnifMtx4x4(GPU_VERTEX_SHADER,p?usVP:uwVP,&VP);
	if(p){ C3D_FVUnifSet(GPU_VERTEX_SHADER,usL,.45f,-.5f,.74f,0); } }
static float tR=1,tG=1,tB=1; void gfx_tint(float r,float g,float b){ tR=r; tG=g; tB=b; }
static void light(float a,float d,float flash){ C3D_FVUnifSet(GPU_VERTEX_SHADER,usA,a*tR+flash,a*tG,a*tB,1); C3D_FVUnifSet(GPU_VERTEX_SHADER,usD,d*tR,d*.97f*tG,d*.9f*tB,0); }
static u32 fogcol(void){ u32 r=clampf(map.fog[0],0,1)*255,g=clampf(map.fog[1],0,1)*255,b=clampf(map.fog[2],0,1)*255; return r|g<<8|b<<16; }
void gfx_begin_eye(int eye,float iod,Cam c){
	C3D_RenderTarget*t=eye?rtTopR:rtTop; u32 f=fogcol(); C3D_RenderTargetClear(t,C3D_CLEAR_ALL,(f&255)<<24|((f>>8)&255)<<16|((f>>16)&255)<<8|255,0); C3D_FrameDrawOn(t);
	float cy=cosf(c.yaw),sy=sinf(c.yaw),cp=cosf(c.pitch),sp=sinf(c.pitch); float F[3]={-sy*cp,cy*cp,sp},R[3]={cy,sy,0},U[3]={sy*sp,-cy*sp,cp}; memcpy(cF,F,12);memcpy(cR,R,12);memcpy(cU,U,12); eyep=c.pos;
	C3D_Mtx P,V; if(iod!=0) Mtx_PerspStereoTilt(&P,FOVY,400.f/240,.2f,260,iod,map.arena==2?16.f:4.f,false); else Mtx_PerspTilt(&P,FOVY,400.f/240,.2f,260,false);
	Mtx_Identity(&V); for(int i=0;i<3;i++){ float*a=i==0?R:i==1?U:F; float s=i==2?-1:1; V.r[i]=FVec4_New(a[0]*s,a[1]*s,a[2]*s,-s*(a[0]*c.pos.x+a[1]*c.pos.y+a[2]*c.pos.z)); }
	Mtx_Multiply(&VP,&P,&V); cur=-1;
	C3D_CullFace(GPU_CULL_NONE); C3D_DepthTest(true,GPU_GREATER,GPU_WRITE_ALL); C3D_AlphaTest(false,GPU_GREATER,0); C3D_AlphaBlend(GPU_BLEND_ADD,GPU_BLEND_ADD,GPU_SRC_ALPHA,GPU_ONE_MINUS_SRC_ALPHA,GPU_SRC_ALPHA,GPU_ONE_MINUS_SRC_ALPHA);
	C3D_TexEnv*e=C3D_GetTexEnv(0); C3D_TexEnvInit(e); C3D_TexEnvSrc(e,C3D_Both,GPU_TEXTURE0,GPU_PRIMARY_COLOR,0); C3D_TexEnvFunc(e,C3D_Both,GPU_MODULATE); for(int i=1;i<6;i++) C3D_TexEnvInit(C3D_GetTexEnv(i));
	static float fd=-1; float den=mapfar<100?.010f:map.arena==2?.0042f:map.arena?.0035f:.0048f; if(fd!=den){ FogLut_Exp(&fog,den,1.6f,.2f,260); fd=den; } }
static void fogon(bool on){ C3D_FogGasMode(on?GPU_FOG:GPU_NO_FOG,GPU_PLAIN_DENSITY,false); if(on){ C3D_FogColor(fogcol()); C3D_FogLutBind(&fog); } }
bool gfx_visible(V3 c,float r,float*dist){ float x=c.x-eyep.x,y=c.y-eyep.y,z=c.z-eyep.z,d=x*cF[0]+y*cF[1]+z*cF[2]; if(dist)*dist=sqrtf(x*x+y*y+z*z); if(d<-r) return false; float a=fabsf(x*cR[0]+y*cR[1]+z*cR[2]),b=fabsf(x*cU[0]+y*cU[1]+z*cU[2]); if(d<0)d=0; return a<d*.86f+r*1.35f&&b<d*.51f+r*1.2f; }
static void bone1(const M34*m){ C3D_FVec*u=C3D_FVUnifWritePtr(GPU_VERTEX_SHADER,usB,3); for(int i=0;i<3;i++) u[i]=FVec4_New(m->m[i][0],m->m[i][1],m->m[i][2],m->m[i][3]); }
static void drawm(Mesh*m,int l){ if(l>=m->nlod)l=m->nlod-1; C3D_BufInfo*b=C3D_GetBufInfo(); BufInfo_Init(b); BufInfo_Add(b,m->l[l].v,24,5,0x43210); C3D_DrawElements(GPU_TRIANGLES,m->l[l].ni,C3D_UNSIGNED_SHORT,m->l[l].i); g_tris+=m->l[l].ni/3; }
void gfx_sky(void){ if(!map.skym||!map.sky->ok) return; fogon(false); setprog(1); light(1,0,0); C3D_DepthTest(false,GPU_ALWAYS,GPU_WRITE_COLOR); M34 m={{{30,0,0,eyep.x},{0,30,0,eyep.y},{0,0,30,eyep.z}}}; bone1(&m); C3D_TexBind(0,&map.sky->tex); drawm(map.skym,0); C3D_DepthTest(true,GPU_GREATER,GPU_WRITE_ALL); fogon(true); }
void gfx_map(bool alpha){
	setprog(0); fogon(true); if(alpha) C3D_AlphaTest(true,GPU_GREATER,110); int last=-1;
	for(int i=0;i<map.nb;i++){ Batch*b=&map.b[i]; if(!!(b->tex&256)!=alpha||(b->tex&1024)) continue; float d; if(!gfx_visible(v3(b->c[0],b->c[1],b->c[2]),b->r,&d)) continue; if(d-b->r>((b->tex&512)?(map.arena==2?75:38):mapfar)) continue;
		int t=b->tex&255; if(t!=last){ last=t; if(map.tex[t]->ok) C3D_TexBind(0,&map.tex[t]->tex); }
		C3D_BufInfo*q=C3D_GetBufInfo(); BufInfo_Init(q); BufInfo_Add(q,map.v+24*b->vofs,24,3,0x210); C3D_DrawElements(GPU_TRIANGLES,b->n,C3D_UNSIGNED_SHORT,map.i+b->iofs); g_tris+=b->n/3; }
	if(!alpha&&map.arena==2){ /* soft borders between grass, sand, snow and rock */ C3D_DepthTest(true,GPU_GEQUAL,GPU_WRITE_COLOR); last=-1; for(int i=0;i<map.nb;i++){ Batch*b=&map.b[i]; if(!(b->tex&1024)) continue; float d; if(!gfx_visible(v3(b->c[0],b->c[1],b->c[2]),b->r,&d)||d-b->r>120) continue; int t=b->tex&255; if(t!=last){ last=t; if(map.tex[t]->ok) C3D_TexBind(0,&map.tex[t]->tex); } C3D_BufInfo*q=C3D_GetBufInfo(); BufInfo_Init(q); BufInfo_Add(q,map.v+24*b->vofs,24,3,0x210); C3D_DrawElements(GPU_TRIANGLES,b->n,C3D_UNSIGNED_SHORT,map.i+b->iofs); g_tris+=b->n/3; } C3D_DepthTest(true,GPU_GREATER,GPU_WRITE_ALL); }
	C3D_AlphaTest(false,GPU_GREATER,0); }
/* the original has no standing pose for the man on foot, only one with the arms spread out: above the hips take the step in which the arms hang closest to their middle position */
static void standpose(Ani*a){ int n=a->nv; float bd=1e18f; int bk=0; typedef struct { s16 p[4]; s8 n[4]; } AV; AV*v=(AV*)a->v,*r=v+n*a->nf;
	for(int k=0;k<a->nf;k++){ float d=0; for(int i=0;i<n;i++) if(r[i].p[2]>8600) for(int c=0;c<3;c++){ float m=0; for(int j=0;j<a->nf;j++) m+=v[n*j+i].p[c]; m=(v[n*k+i].p[c]-m/a->nf)/8192; d+=m*m; } if(d<bd){ bd=d; bk=k; } }
	for(int i=0;i<n;i++){ AV*q=&v[n*bk+i]; float t=clampf((r[i].p[2]/8192.f-.75f)/.3f,0,1); for(int c=0;c<3;c++){ r[i].p[c]+=(int)((q->p[c]-r[i].p[c])*t); r[i].n[c]+=(int)((q->n[c]-r[i].n[c])*t); } } }
Ani*ani_get(const char*name){ static Ani an[12]; static int n; for(int i=0;i<n;i++) if(!strcmp(an[i].name,name)) return &an[i]; if(n>=12) return NULL;
	char p[48]; snprintf(p,48,"romfs:/a_%s.ani",name); u8*d=slurp(p,NULL,true); if(!d) return NULL; Ani*a=&an[n++]; memset(a,0,sizeof*a); strncpy(a->name,name,15); memcpy(&a->nv,d,16); a->v=d+16; a->uv=a->v+12*a->nv*(a->nf+1); a->i=(u16*)(a->uv+4*a->nv); if(!strcmp(name,"foot")) standpose(a); GSPGPU_FlushDataCache(d,(u8*)(a->i+a->ni)-d); return a; }
void gfx_ani(Ani*a,Tex*t,const M34*B,float sc,float ph,float go){ if(!a||!t||!t->ok) return; setprog(2); C3D_TexBind(0,&t->tex); float dl=.62f/sc; C3D_FVUnifSet(GPU_VERTEX_SHADER,umA,.55f,.55f,.55f,1); C3D_FVUnifSet(GPU_VERTEX_SHADER,umD,dl,dl*.97f,dl*.9f,0);
	C3D_FVec*u=C3D_FVUnifWritePtr(GPU_VERTEX_SHADER,umB,3); for(int i=0;i<3;i++) u[i]=FVec4_New(B->m[i][0],B->m[i][1],B->m[i][2],B->m[i][3]);
	ph=(ph-floorf(ph))*a->nf; int k=(int)ph; float f=ph-k; k%=a->nf; int k2=(k+1)%a->nf; go=clampf(go,0,1); C3D_FVUnifSet(GPU_VERTEX_SHADER,umW,(1-f)*go,f*go,1-go,0);
	C3D_BufInfo*b=C3D_GetBufInfo(); BufInfo_Init(b); u32 s=12*a->nv; BufInfo_Add(b,a->v+s*k,12,2,0x10); BufInfo_Add(b,a->v+s*k2,12,2,0x32); BufInfo_Add(b,a->v+s*a->nf,12,2,0x54); BufInfo_Add(b,a->uv,4,1,0x6); C3D_DrawElements(GPU_TRIANGLES,a->ni,C3D_UNSIGNED_SHORT,a->i); g_tris+=a->ni/3; }
void gfx_icon(Mesh*m,Tex*t,const M34*B,float sc){ if(!m||!t||!t->ok) return; setprog(1); light(.55f,.62f/sc,0); C3D_TexBind(0,&t->tex); bone1(B); drawm(m,0); }
bool gfx_project(V3 p,float*sx,float*sy){ float x=p.x-eyep.x,y=p.y-eyep.y,z=p.z-eyep.z,d=x*cF[0]+y*cF[1]+z*cF[2]; if(d<.5f) return false; float k=120/tanf(FOVY/2)/d; *sx=200+(x*cR[0]+y*cR[1]+z*cR[2])*k; *sy=120-(x*cU[0]+y*cU[1]+z*cU[2])*k; return *sx>-60&&*sx<460&&*sy>-30&&*sy<270; }
void gfx_mesh(Mesh*m,Tex*t,int lod,const M34*B,int nb,int h,float flash){
	if(!m||!t||!t->ok) return; setprog(1); light(.62f,.68f,flash); C3D_TexBind(0,&t->tex);
	if(h==2) bone1(B); else { C3D_FVec*u=C3D_FVUnifWritePtr(GPU_VERTEX_SHADER,usB,nb*3); for(int i=0;i<nb;i++){ M34 k=m34mul(&B[i],&sk[h][i].inv); for(int r=0;r<3;r++) u[i*3+r]=FVec4_New(k.m[r][0],k.m[r][1],k.m[r][2],k.m[r][3]); } }
	drawm(m,lod); }
void gfx_dyn_reset(void){ dynf^=1; dynn=0; }
void gfx_quad(V3 a,V3 b,V3 c,V3 d,u32 col){ if(dynn+6>MAXDYN) return; V3 v[6]={a,b,c,a,c,d}; for(int i=0;i<6;i++){ DV*o=&dyn[dynf][dynn++]; o->p[0]=v[i].x;o->p[1]=v[i].y;o->p[2]=v[i].z;o->u[0]=o->u[1]=.5f;o->c=col; } }
static bool nofog; void gfx_fog(bool on){ nofog=!on; fogon(on); }
void gfx_tris(const TV*v,int n,Tex*t){ if(!t||!t->ok||n<3) return; setprog(0); C3D_TexBind(0,&t->tex); C3D_BufInfo*q=C3D_GetBufInfo(); BufInfo_Init(q); BufInfo_Add(q,v,24,3,0x210); C3D_DrawArrays(GPU_TRIANGLES,0,n); g_tris+=n/3; }
void gfx_dyn_draw(void){ if(!dynn) return; GSPGPU_FlushDataCache(dyn[dynf],sizeof(DV)*dynn); setprog(0); fogon(!nofog); C3D_TexBind(0,&white); C3D_DepthTest(true,GPU_GEQUAL,GPU_WRITE_COLOR); C3D_BufInfo*q=C3D_GetBufInfo(); BufInfo_Init(q); BufInfo_Add(q,dyn[dynf],24,3,0x210); C3D_DrawArrays(GPU_TRIANGLES,0,dynn); C3D_DepthTest(true,GPU_GREATER,GPU_WRITE_ALL); }

/* ---------------------------------------------------------------- 2d */
typedef struct { s16 x,y,w,h; float ox,oy,adv; } Glyph; static Glyph*gl; static Tex*ft;
int g_scrw=400; bool g_dry; /* test: measure texts only, draw nothing */
/* citro2d remembers its last texture, 3d drawing replaces it behind its back */
void ui_begin(C3D_RenderTarget*t){ C3D_FogGasMode(GPU_NO_FOG,GPU_PLAIN_DENSITY,false); C2D_Prepare(); C2D_SceneBegin(t); cur=-1; g_scrw=t==rtBot?320:400; if(last2d) C3D_TexBind(0,last2d); }
static int dec(const char**s){ u8 c=*(*s)++; if(c>=0xC2&&c<=0xC3){ u8 d=*(*s)++; return ((c&3)<<6)|(d&63); } return c; }
static void fontinit(void){ if(!gl){ gl=slurp("romfs:/font.bin",NULL,false); ft=tex_get("ui_font",0); } }
float text_w(float s,const char*t){ return text_wr(s,tr(t)); }
float text(float x,float y,float s,u32 col,const char*t){ return textr(x,y,s,col,tr(t)); }
float text_wr(float s,const char*t){ fontinit(); float w=0; while(*t){ w+=gl[dec(&t)].adv*s; } return w; }
float textr(float x,float y,float s,u32 col,const char*t){ fontinit(); float x0=x; const char*t0=t; (void)t0; C2D_ImageTint tn; C2D_PlainImageTint(&tn,col,1);
	while(*t){ Glyph*g=&gl[dec(&t)]; if(g->w){ Tex3DS_SubTexture st={g->w,g->h,g->x/512.f,1-g->y/256.f,(g->x+g->w)/512.f,1-(g->y+g->h)/256.f}; last2d=&ft->tex; C2D_Image im={&ft->tex,&st}; if(!g_dry) C2D_DrawImageAt(im,x+g->ox*s,y+(15+g->oy)*s,.5f,&tn,s,s); } x+=g->adv*s; }
	return x-x0; }
void textc(float x,float y,float s,u32 col,const char*t){ text(x-text_w(s,t)/2,y,s,col,t); }
void rect(float x,float y,float w,float h,u32 c){ if(g_dry) return; C2D_DrawRectSolid(x,y,.5f,w,h,c); }
void frame(float x,float y,float w,float h,u32 f,u32 e){ rect(x,y,w,h,e); rect(x+1.5f,y+1.5f,w-3,h-3,f); }
void image(Tex*t,float x,float y,float w,float h,float u0,float v0,float u1,float v1,u32 tint){ if(g_dry||!t||!t->ok) return; int tw=t->tex.width,th=t->tex.height; Tex3DS_SubTexture st={(u16)((u1-u0)*tw+.5f),(u16)((v1-v0)*th+.5f),u0,1-v0,u1,1-v1}; last2d=&t->tex; C2D_Image im={&t->tex,&st}; C2D_ImageTint tn; C2D_PlainImageTint(&tn,tint,0); if((tint>>24)!=255) C2D_AlphaImageTint(&tn,(tint>>24)/255.f); C2D_DrawImageAt(im,x,y,.5f,&tn,w/st.width,h/st.height); }
