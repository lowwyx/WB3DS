/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
#pragma once
#include "engine.h"
#include "name.h"
enum { INF, ARCH, CAV };
enum { W_1H, W_LANCE, W_BOW };
typedef struct { const char*name,*mesh,*tex; int type; float len,dmg; int price; } Weapon;
typedef struct { const char*name,*mesh,*tex; float hp; } Shield;
typedef struct { const char*name,*mesh; float hp,speed; int price; } HorseT;
typedef struct { const char*name; const char*outfit; float armor; int wpn,wpn2,shield,horse; } Troop;
extern const Weapon WPN[]; extern const Shield SHD[]; extern const HorseT HRS[]; extern const Troop TROOP[7][3]; extern const char*FAC[7]; extern const u32 FACCOL[7];
typedef struct { bool on,alive; int kind; V3 pos; float yaw,speed,hp,anim,t; int rider,clip; float dead; } Horse;
enum { ACT_NONE, ACT_READY, ACT_REL, ACT_BLOCK, ACT_HIT, ACT_KICK, ACT_DRAW, ACT_SHOT, ACT_CHEER, ACT_DEAD, ACT_STUN };
typedef struct {
	bool on,alive; int team; Troop tr; V3 pos; float yaw,vx,vy,vz; bool ground; float hp,maxhp,armor,shp; int weapon; /* index in WPN */ int arrows; int horse;
	int act,dir; float at,alen; int clip; bool hitdone; float cd,blockt; int loco,ploco; float lt,plt,lb; float flash,dead; int target; float think,strafe,skill,wander; bool charge; float cx,cy; float foot; int kills; int lod; float couch;
	Pose snap; float sb; int lastfrom; s16 tid; u8 src;
} Unit;
#define MAXU 32
#define MAXH 24
typedef struct { bool on; V3 p,v; int from; float t,dmg; bool stuck; } Arrow;
#define MAXA 48
typedef struct { u32 kd,kh,ku; float cx,cy,rx,ry; } In;
typedef struct { float pq2; /* player's second blade against the first */ int fac[2],reserve[2],total[2],cap[2],lost[2]; float armor[2],skill[2]; bool arena; int wave; Troop player; float php; int role; /* campaign battles: exact armies */ bool roster,peace,nohorse; u8 cnt[3][74],died[3][74],ko[3][74]; const Troop*(*troop)(int id,int*lvl); float pdmg,pbow,pspd,phorse,pshield; float gw; int ga; int xp; bool fell,fled; const char*npc[4]; } Setup;
extern Unit U[MAXU]; extern Horse H[MAXH]; extern Arrow A[MAXA]; extern Setup S; extern int me,order_,g_over,g_kills,g_deaths; extern float g_overt,g_msgt; extern char g_msg[96];
void game_start(const Setup*s);
void game_update(float dt,const In*in);
void game_draw(int eye,float iod);
void game_prepare(void);     /* bone matrices + dynamic geometry, once per frame */
int  team_alive(int t);
void set_order(int o);
void say(const char*s); extern int g_talk,form_;
bool reachable(float x,float y); extern float camyaw;
#define rawprintf(...) (snprintf)(__VA_ARGS__)
#define snprintf(...) tsnprintf(__VA_ARGS__)
#define vsnprintf(...) tvsnprintf(__VA_ARGS__)
#define strcpy(a,b) (strcpy)(a,tr(b))
#define strcat(a,b) (strcat)(a,tr(b))
