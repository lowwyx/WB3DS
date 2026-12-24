/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
/* Data of the living world: people, families, property, items, crime. Saved behind World, so older saves still load */
#define NPS 72
#define YD 28 /* days in a year, four seasons of seven days */
typedef struct { char nm[18]; u8 fac,fem,pref,trait,stage,place,known,acts; s8 rel; s16 lord,mate; int day; float born; } Pers; /* mate: -1 none, PLORD player, else lord */
typedef struct { char nm[18]; u8 on,fem,edu,gov,wed,told; float born; } Kid;
typedef struct { u8 house,shop,shopl,master,keep,store,farm,farml,fort,plague,tax,gov; s16 inc; } Prop;
typedef struct { u8 k,rar; } Item;
typedef struct { u8 on,a,b; s16 party; int profit,cap; } MyCar;
typedef struct { u8 t; s16 a; } Ev;
#define NINV 40
#define NKID 6
typedef struct { u32 magic; char lnm[126][28]; float lborn[126]; u8 ltrait[126],lwed[126],lkids[126],loy[126]; char fnm[6][24]; u8 ally[7][7]; Pers ps[NPS]; Kid kid[NKID]; s16 spouse; float born,lasthome,lastpray,lastnight,preg; s16 pregp; Prop pp[NPLACE]; Item inv[NINV]; u8 ninv,eq[5],jw[2],jr[2],cloth,clothr,tack; u8 mat[4],stolen[NG_],smug,smugfrom,wanted[7]; u8 gang,gmode,org,orgf; float orgt; int ggold; s16 bounty; float bountt; u8 gear[3],craftl,gen; int craftx; MyCar car[3]; u8 cg[MAXPT]; int piety; Ev ev[8]; u8 nev; u32 ach; int earned,trained; float tx,ty,spy,lastroad; u8 pad[256]; } Life;
#define LMAGIC 0x4c494632
static Life lf; static float fadet; static void cut_start(void); static int tact; /* fade to black; battle tactics */
static const char*LTR[6]={"stürmisch","vorsichtig","ein Meister der Taktik","grausam","ritterlich","habgierig"};
static void life_new(void); static void life_names(void); static void life_daily(void); static void life_arrive(int i,int t); static int life_next(int i); static float life_price(int p,int g); static int life_sk(int s); static void life_down(int l); static int newowner(int f); static void life_war(int a,int b); static void evpush(int t,int a);
static void life_opts(int where); static bool life_do(int a,int v); static void life_win(int party); static void life_loot(int kills,float val); static bool life_gate(int p);
static float pyear(float born){ return (w.time-born)/(24.f*YD); }
static int season(void){ return ((int)(w.time/24)/7)%4; } /* spring, summer, autumn, winter */
static const char*SEAS[4]={"Frühling","Sommer","Herbst","Winter"};
static int year(void){ return 1257+(int)(w.time/24)/YD; }
