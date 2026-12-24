/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
#pragma once
#include <3ds.h>
#include <citro2d.h>
#include <tex3ds.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include "clips.h"
#include "sfx.h"
#define PI 3.14159265f
typedef struct { float x,y,z; } V3;
typedef struct { float m[3][4]; } M34;
static inline V3 v3(float x,float y,float z){ V3 v={x,y,z}; return v; }
static inline float clampf(float v,float a,float b){ return v<a?a:v>b?b:v; }
static inline float wrapa(float a){ while(a>PI)a-=2*PI; while(a<-PI)a+=2*PI; return a; }
static inline float rnd(void){ return (rand()&0x7fff)/32767.0f; }
static inline float rndr(float a,float b){ return a+(b-a)*rnd(); }
M34 m34mul(const M34*a,const M34*b);
M34 m34pos(V3 p,float yaw);
static inline V3 m34pt(const M34*m,V3 p){ return v3(m->m[0][0]*p.x+m->m[0][1]*p.y+m->m[0][2]*p.z+m->m[0][3],m->m[1][0]*p.x+m->m[1][1]*p.y+m->m[1][2]*p.z+m->m[1][3],m->m[2][0]*p.x+m->m[2][1]*p.y+m->m[2][2]*p.z+m->m[2][3]); }

/* animation */
typedef struct { float q[28][4]; V3 root; } Pose;
void  anim_load(void);
float clip_len(int c); bool clip_loop(int c);
void  pose_sample(int clip,float t,Pose*o);                 /* t in seconds */
void  pose_mix(Pose*a,const Pose*b,float w,int from);       /* bones >= from */
void  pose_matrices(const Pose*p,int horse,const M34*world,M34*bones); /* world matrix of every bone */

/* models + textures */
typedef struct { char name[32]; C3D_Tex tex; bool ok; int map; } Tex;
typedef struct { char name[32]; int nlod; struct{ u32 nv,ni; u8*v; u16*i; } l[4]; } Mesh;
Tex*  tex_get(const char*name,int map); Tex*tex_pic(const char*name);
Mesh* mesh_get(const char*name);

/* world map */
typedef struct { u32 tex,vofs,iofs,n; float c[3],r; } Batch;
typedef struct { int n,gn,stride,nb,ntex,arena; float size,cs; float sp[2][2]; float fog[4]; float*h; u8*grid; Batch*b; Tex*tex[64]; Tex*sky; Mesh*skym; u8*v; u16*i; char name[16]; bool ok; } Map;
extern Map map;
bool  map_load(const char*name);
float map_h(float x,float y);
bool  map_block(float x,float y);
bool  map_los(float x0,float y0,float x1,float y1);

/* rendering */
typedef struct { V3 pos; float yaw,pitch; } Cam;
extern C3D_RenderTarget *rtTop,*rtTopR,*rtBot; extern Cam cam; extern int g_tris;
void gfx_init(void);
void gfx_begin_eye(int eye,float iod,Cam c);
bool gfx_visible(V3 c,float r,float*dist);
void gfx_sky(void);
void gfx_map(bool alpha);
void gfx_mesh(Mesh*m,Tex*t,int lod,const M34*bones,int nb,int horse,float flash); /* bones already world space; horse:0 man,1 horse,2 rigid */
typedef struct { float p[3],u[2]; u32 c; } TV; void gfx_tris(const TV*v,int n,Tex*t); void gfx_fog(bool on); void gfx_tint(float r,float g,float b); /* rooms: textured triangles with light in the colours, light of the figures */
void gfx_dyn_reset(void);
typedef struct { char name[16]; u32 nv,ni,nf; float stride; u8*v,*uv; u16*i; } Ani; Ani*ani_get(const char*name);
void gfx_ani(Ani*a,Tex*t,const M34*bone,float scale,float phase,float go); /* phase 0..1 of the step, go 0 standing 1 walking */
void gfx_icon(Mesh*m,Tex*t,const M34*bone,float scale); bool gfx_project(V3 p,float*sx,float*sy);
void gfx_quad(V3 a,V3 b,V3 c,V3 d,u32 rgba);
void gfx_dyn_draw(void);

/* 2d */
void ui_begin(C3D_RenderTarget*t);
float text(float x,float y,float s,u32 col,const char*utf8);     /* y = top of line, returns width */
float text_w(float s,const char*utf8);
float textr(float x,float y,float s,u32 col,const char*utf8);    /* the same without translation, for pieces of a text */
float text_wr(float s,const char*utf8);
void textc(float x,float y,float s,u32 col,const char*utf8);     /* centred */
void rect(float x,float y,float w,float h,u32 col);
void frame(float x,float y,float w,float h,u32 fill,u32 edge);
void image(Tex*t,float x,float y,float w,float h,float u0,float v0,float u1,float v1,u32 tint); /* uv in pixels/texsize, v from top */

/* sound */
void snd_init(void); void snd_exit(void); void snd_update(void);
void snd_play(int first,int count,float vol,float pan);
void snd_at(int first,int count,V3 p,float vol);
void music(const char*name,bool loop); extern int g_musicvol; extern bool g_sound;

/* languages: the texts in the source are German, see lang.c. From here on snprintf, strcpy and strcat translate, rawprintf does not (names that are saved). */
#include <stdarg.h>
#include <stdio.h>
#include <string.h>
extern int g_lang; /* 0 German, 1 English */
const char*tr(const char*de);
void tr_name(const char*key,const char*de,const char*en);
int tvsnprintf(char*b,size_t cap,const char*f,va_list a);
int tsnprintf(char*b,size_t cap,const char*f,...) __attribute__((format(printf,3,4)));
