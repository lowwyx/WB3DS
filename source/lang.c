/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
/* German is the language of the source code, English comes from tools/lang/en.tsv (-> lang_en.h, made by tools/lang/gen.py).
 * tr() looks a text up by its content, so every text and every %s argument can be passed through it at any time. */
#include <stdarg.h>
#include <stdio.h>
#include <string.h>
#include "engine.h"
typedef struct { const char*de,*en; } Pair;
static const Pair PAIR[]={
#include "lang_en.h"
};
#define NPAIR ((int)(sizeof PAIR/sizeof*PAIR))
#define NSLOT 8192
int g_lang; static unsigned short slot[NSLOT]; static bool ready;
static unsigned hash(const char*s){ unsigned h=2166136261u; while(*s) h=(h^(unsigned char)*s++)*16777619u; return h^h>>15; }
static void init(void){ ready=true; for(int i=0;i<NPAIR;i++){ unsigned h=hash(PAIR[i].de)%NSLOT; while(slot[h]) h=(h+1)%NSLOT; slot[h]=i+1; } }
/* names of the original, read from the data file; they replace the names of this game on screen */
#define NNAME 600
#define NHASH 2048
static struct { char key[40],de[40],en[40]; } nm[NNAME]; static int nnm; static unsigned short nslot[NHASH];
void tr_name(const char*key,const char*de,const char*en){ if(nnm>=NNAME||!*key) return; unsigned h=hash(key)%NHASH; for(;nslot[h];h=(h+1)%NHASH) if(!strcmp(nm[nslot[h]-1].key,key)) return; strncpy(nm[nnm].key,key,39); strncpy(nm[nnm].de,de,39); strncpy(nm[nnm].en,en,39); nslot[h]=++nnm; }
const char*tr(const char*s){
	if(!s||!*s) return s; if(nnm) for(unsigned h=hash(s)%NHASH;nslot[h];h=(h+1)%NHASH) if(!strcmp(nm[nslot[h]-1].key,s)) return g_lang?nm[nslot[h]-1].en:nm[nslot[h]-1].de;
	if(!g_lang) return s; if(!ready) init();
	for(unsigned h=hash(s)%NSLOT;slot[h];h=(h+1)%NSLOT) if(!strcmp(PAIR[slot[h]-1].de,s)) return PAIR[slot[h]-1].en;
	static char ring[16][64]; static int rn; static const char*const PRE[4][2]={{"Graf ","Count "},{"König ","King "},{"Haus ","House "},{"Burg ",NULL}}; /* names are put together in the game */
	for(int i=0;i<4;i++){ size_t n=strlen(PRE[i][0]); if(strncmp(s,PRE[i][0],n)||strlen(s)>34) continue; char*b=ring[rn=(rn+1)&15]; if(PRE[i][1]) snprintf(b,64,"%s%s",PRE[i][1],s+n); else snprintf(b,64,"%s Castle",s+n); return b; }
	return s; }
typedef struct { char mini[16]; int pos,len; char conv; } Spec;
/* one conversion after a %; a translation may put the arguments in another order with %2$s */
static bool spec(const char*f,Spec*o,int*seq){ const char*p=f+1; int v=0; const char*q=p; while(*q>='0'&&*q<='9') v=v*10+*q++-'0'; if(*q=='$'&&v){ o->pos=v-1; p=q+1; } else o->pos=-1; int n=0; o->mini[n++]='%'; while(*p&&strchr("0123456789.+-l#",*p)&&n<13) o->mini[n++]=*p++; if(!*p) return false; o->conv=*p; o->mini[n++]=*p++; o->mini[n]=0; o->len=p-f; if(o->conv!='%'&&o->pos<0) o->pos=(*seq)++; return true; }
int tvsnprintf(char*b,size_t cap,const char*f,va_list a){
	if(!g_lang&&!nnm) return vsnprintf(b,cap,f,a);
	char ty[14]={0}; union { int i; double d; const char*s; } v[14]; int na=0,seq=0; Spec s;
	for(const char*p=f;*p;) if(*p=='%'&&spec(p,&s,&seq)){ if(s.conv!='%'&&s.pos<14){ ty[s.pos]=s.conv; if(s.pos>=na) na=s.pos+1; } p+=s.len; } else p++;
	for(int i=0;i<na;i++) if(ty[i]=='s') v[i].s=va_arg(a,const char*); else if(ty[i]=='f') v[i].d=va_arg(a,double); else v[i].i=va_arg(a,int);
	const char*e=tr(f); size_t n=0; seq=0;
	/* arguments may lie in the target buffer, so the result is built elsewhere */
	static char out[2048]; 
	for(const char*p=e;*p&&n<sizeof out-1;){ if(*p=='%'&&spec(p,&s,&seq)){ int k=0; size_t r=sizeof out-n; if(s.conv=='%') out[n]='%',k=1; else if(s.pos<na){ if(s.conv=='s'&&ty[s.pos]=='s') k=snprintf(out+n,r,s.mini,tr(v[s.pos].s)); else if(s.conv=='f'&&ty[s.pos]=='f') k=snprintf(out+n,r,s.mini,v[s.pos].d); else if(s.conv!='s'&&s.conv!='f'&&ty[s.pos]!='s'&&ty[s.pos]!='f') k=snprintf(out+n,r,s.mini,v[s.pos].i); } n+=k; p+=s.len; } else out[n++]=*p++; }
	if(n>=sizeof out) n=sizeof out-1; out[n]=0; if(cap){ size_t m=n<cap?n:cap-1; memcpy(b,out,m); b[m]=0; } return n; }
int tsnprintf(char*b,size_t cap,const char*f,...){ va_list a; va_start(a,f); int n=tvsnprintf(b,cap,f,a); va_end(a); return n; }
