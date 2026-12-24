/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
#include "game.h"
#include <sys/stat.h>
#include <stdarg.h>
#define RGBA(r,g,b,a) ((u32)((u32)(a)<<24|(b)<<16|(g)<<8|(r)))
#define GOLD RGBA(255,214,120,255)
#define PARCH RGBA(240,226,190,255)
#define DARK RGBA(38,26,16,235)
#define BROWN RGBA(88,60,34,240)
#define EDGE RGBA(170,130,70,255)
enum { ST_TITLE, ST_SETUP, ST_CAMP, ST_SHOP, ST_HELP, ST_OPT, ST_GAME, ST_PAUSE, ST_RESULT, ST_NEWCAMP, ST_WORLD, ST_TOWN };
static int st=ST_TITLE,sel,back; static u32 kd,kh,ku; static touchPosition tp; static bool tdown; static Tex*tTitle,*tMenu,*tBan,*tWin,*tLose; static bool quit; static float tim; static bool newds;
static int q_fac=0,q_en=5,q_map=0,q_size=1,q_role=0,q_diff=1; static bool invy; static int campaign; /* 0 quick, 1 campaign, 2 arena */ static int wave,besta,reward; static bool resdone;
typedef struct { u32 magic; int fac,stage,gold,armor,wpn,wpn2,horse,shield,men,best,invy,vol,wins; } Save; static Save sv; static int loadmap=-1;
static const char*MAPS[6]={"plain","snow","desert","arena","stadt","burg"},*MAPN[6]={"Dorf im Grasland","Verschneites Dorf","Wüstendorf","Arena","Stadt","Burg"};
static const int SIZES[4]={10,20,30,50};
static void save(void){ mkdir("sdmc:/3ds",0777); mkdir(GAME_DIR,0777); FILE*f=fopen(GAME_DIR "/settings.sav","wb"); if(f){ sv.magic=0x57423344; sv.invy=invy|g_lang<<1; sv.vol=g_musicvol; sv.best=besta; fwrite(&sv,sizeof sv,1,f); fclose(f); } }
static void load(void){ memset(&sv,0,sizeof sv); sv.fac=-1; sv.vol=70; FILE*f=fopen(GAME_DIR "/settings.sav","rb"); if(f){ Save t; if(fread(&t,sizeof t,1,f)==1&&t.magic==0x57423344) sv=t; fclose(f); } else { sv.invy=1<<1; } /* first start: English */ invy=sv.invy&1; g_lang=sv.invy>>1&1; g_musicvol=sv.vol; besta=sv.best; }

/* ---------------------------------------------------------------- widgets on the touch screen */
static bool hit(float x,float y,float w,float h){ return tdown&&tp.px>=x&&tp.px<x+w&&tp.py>=y&&tp.py<y+h; }
static bool button(int id,float x,float y,float w,float h,const char*t,bool on){ bool s=sel==id; frame(x,y,w,h,s?RGBA(140,96,48,245):BROWN,s?GOLD:EDGE); float sc=.95f,tw=text_w(sc,t); if(tw>w-8) sc*=(w-8)/tw; textc(x+w/2,y+h/2-10*sc,sc,on?(s?GOLD:PARCH):RGBA(140,130,110,255),t); if(hit(x,y,w,h)){ sel=id; if(on) snd_play(S_CLICK,.8f,0); return on; } if(s&&(kd&KEY_A)&&on){ snd_play(S_CLICK,.8f,0); return true; } return false; }
static void nav(int n){ if(kd&KEY_DOWN) sel=(sel+1)%n; if(kd&KEY_UP) sel=(sel+n-1)%n; if(sel>=n) sel=0; }
static void go(int s){ st=s; sel=0; kd=0; tdown=false; }
static void banner(int f,float x,float y,float w,float h){ if(f<6) image(tBan,x,y,w,h,f*64/512.f,0,(f+1)*64/512.f,1,0xffffffff); else { rect(x,y,w,h,FACCOL[6]); textc(x+w/2,y+h/2-9,.9f,0xffffffff,"X"); } }
static void bg_top(const char*title){ image(tTitle,0,0,400,240,0,0,400/512.f,240/256.f,0xffffffff); if(title){ rect(0,0,400,34,RGBA(0,0,0,150)); textc(200,6,1.2f,GOLD,title); } }
static void bg_bot(void){ image(tMenu,0,0,320,240,0,0,320/512.f,240/256.f,0xffffffff); rect(0,0,320,240,RGBA(10,8,4,110)); }

/* ---------------------------------------------------------------- starting battles */
static Setup su; static int smap;
static void arenawave(int w){ memset(&su,0,sizeof su); su.arena=true; su.wave=w; su.fac[0]=0; su.fac[1]=rand()%6; su.reserve[0]=1; su.cap[0]=1; su.reserve[1]=1+w; su.cap[1]=w<3?w+1>2?2:w+1:w<7?3:4; su.total[0]=1; su.total[1]=su.reserve[1]; su.armor[1]=-8+w; su.skill[1]=clampf(.2f+w*.07f,0,.92f); su.skill[0]=1; Troop p=TROOP[0][INF]; p.wpn=1; p.wpn2=12; p.name="Gladiator"; p.shield=0; su.player=p; su.php=130; smap=3; }
static void quick(void){ memset(&su,0,sizeof su); int n=SIZES[q_size]; su.fac[0]=q_fac;su.fac[1]=q_en; su.reserve[0]=su.reserve[1]=su.total[0]=su.total[1]=n; su.cap[0]=su.cap[1]=n<11?n:11; static const float D[3]={.28f,.55f,.85f}; su.skill[1]=D[q_diff]; su.skill[0]=.5f; su.armor[1]=q_diff*4-4; Troop p=TROOP[q_fac][q_role]; if(p.wpn2<0) p.wpn2=15; if(q_role==INF&&WPN[p.wpn].type==W_1H) p.wpn2=15; if(p.shield<0) p.shield=2; su.player=p; su.php=120+(2-q_diff)*20; smap=q_map; }
static void launch(int kind){ campaign=kind; if(kind==0) quick(); else arenawave(wave); loadmap=smap; }
#include "campaign.h"
#include "cut.h"
#include "menus.h"
#include "life.h"
#include "inv.h"
static bool toworld;
#include "work.h"
#define tmode false
#define TROWS 7
#define TY(i) (6+(i)*33)
#define TH 31
static int nback,ntown; 
static void begin(void){ if(toworld){ toworld=false; map_load("world"); nav_init(); nearwalk(&w.x,&w.y); go(ST_WORLD); return; } map_load(MAPS[smap]); game_start(&su); if(campaign==5){ music(PLACE0[cp].kind==2?"travel1":"town",true); go(ST_GAME); say(PLACE0[cp].name); return; } if(campaign==2) for(int i=0;i<3;i++) snd_play(S_CROWD,.25f,i-1); static const char*M[3]={"battle1","battle2","battle3"}; music(campaign==2?"arena":campaign==3&&su.nohorse?"siege":M[rand()%3],true); resdone=false; go(ST_GAME); }

/* ---------------------------------------------------------------- in game overlays */
static void bar(float x,float y,float w,float h,float f,u32 c){ rect(x-1,y-1,w+2,h+2,RGBA(0,0,0,190)); rect(x,y,w,h,RGBA(60,45,35,200)); rect(x,y,w*clampf(f,0,1),h,c); }
static void hud_top(void){ Unit*u=&U[me]; char b[64]; bar(8,222,110,9,u->hp/u->maxhp,u->hp<u->maxhp*.3f?RGBA(230,40,30,255):RGBA(190,40,35,255)); if(u->horse>=0) bar(8,209,80,7,H[u->horse].hp/HRS[H[u->horse].kind].hp,RGBA(190,140,60,255)); if(u->tr.shield>=0&&u->shp>0) bar(124,222,60,9,u->shp/SHD[u->tr.shield].hp,RGBA(90,130,200,255));
	const Weapon*w=&WPN[u->weapon]; if(w->type==W_BOW) snprintf(b,64,"%s  %d",w->name,u->arrows); else snprintf(b,64,"%s",w->name); text(394-text_w(.8f,b),218,.8f,PARCH,b);
	if(!S.peace) for(int t=0;t<2;t++){ int n=team_alive(t)+S.reserve[t]; float x=t?336:4; rect(x,4,60,24,RGBA(0,0,0,130)); int f=S.arena&&t?6:S.fac[t]; banner(f,t?x+44:x+2,6,14,20); snprintf(b,64,"%d",n); text(t?x+38-text_w(1.1f,b):x+22,5,1.1f,0xffffffff,b); }
	if(S.peace){ if(g_msgt>0) textc(200,44,.95f,RGBA(255,236,180,(int)clampf(g_msgt*255,0,255)),g_msg); for(int i=0;i<MAXU;i++) if(U[i].on&&i!=me&&U[i].tid>=0){ float x,y; V3 p=U[i].pos; p.z+=2.2f; if(gfx_project(p,&x,&y)){ textc(x+1,y-13,.8f,0xff000000,U[i].tr.name); textc(x,y-14,.8f,GOLD,U[i].tr.name); } if(hypotf(p.x-u->pos.x,p.y-u->pos.y)<2.6f) textc(200,196,1,GOLD,"A: Ansprechen"); } return; }
	if(S.arena){ snprintf(b,64,"Runde %d",S.wave+1); textc(200,5,1,GOLD,b); }
	if(g_msgt>0){ u32 a=clampf(g_msgt*255,0,255); textc(201,45,.95f,RGBA(0,0,0,a),g_msg); textc(200,44,.95f,RGBA(255,236,180,a),g_msg); }
	if(w->type==W_BOW&&u->alive){ float r=u->act==ACT_DRAW?clampf(16-u->at*14,3,16):12; u32 c=RGBA(255,255,255,210); rect(200-r-5,119.5f,5,1.5f,c); rect(200+r,119.5f,5,1.5f,c); rect(199.5f,120-r-5,1.5f,5,c); rect(199.5f,120+r,1.5f,5,c); }
	if(u->flash>0) { u32 a=u->flash*260; rect(0,0,400,6,RGBA(200,0,0,a)); rect(0,234,400,6,RGBA(200,0,0,a)); rect(0,0,6,240,RGBA(200,0,0,a)); rect(394,0,6,240,RGBA(200,0,0,a)); }
	if(!u->alive&&!g_over) textc(200,100,1.2f,RGBA(255,90,70,255),S.arena?"Besiegt!":"Du bist gefallen ...");
	if(g_over){ textc(202,92,2,RGBA(0,0,0,255),g_over==1?"SIEG!":"NIEDERLAGE"); textc(200,90,2,g_over==1?GOLD:RGBA(255,80,60,255),g_over==1?"SIEG!":"NIEDERLAGE"); } }
static void hud_bot(void){ rect(0,0,320,240,RGBA(30,22,14,255)); char n[24]; snprintf(n,24,"mm_%s",MAPS[smap]); Tex*t=tex_get(n,1); frame(4,4,204,204,0xff000000,EDGE); image(t,6,6,200,200,0,0,1,1,0xffffffff); float k=200/map.size;
	for(int i=0;i<MAXH;i++) if(H[i].on&&H[i].alive&&H[i].rider<0) rect(6+H[i].pos.x*k-1.5f,206-H[i].pos.y*k-1.5f,3,3,RGBA(200,160,90,255));
	for(int i=0;i<MAXU;i++) if(U[i].on&&U[i].alive&&i!=me){ float s=U[i].horse>=0?2.5f:1.8f; rect(6+U[i].pos.x*k-s,206-U[i].pos.y*k-s,s*2,s*2,U[i].team?RGBA(255,60,40,255):RGBA(90,230,90,255)); }
	Unit*u=&U[me]; float x=6+u->pos.x*k,y=206-u->pos.y*k,a=cam.yaw; C2D_DrawTriangle(x-sinf(a)*8,y-cosf(a)*8,GOLD,x+cosf(a)*4,y-sinf(a)*4,GOLD,x-cosf(a)*4,y+sinf(a)*4,GOLD,.5f);
	if(S.peace){ textc(264,10,.9f,GOLD,PLACE0[cp].name); textc(264,184,.1f,0,""); frame(214,184,102,24,BROWN,EDGE); textc(265,187,.85f,PARCH,"Verlassen"); if(hit(214,184,102,24)) kd|=KEY_START; text(6,214,.72f,RGBA(200,185,150,255),"Pad laufen  C-Stick umsehen  A ansprechen  START gehen"); return; }
	if(!S.arena){ static const char*O[3]={"Folgen","Halten","Angriff"}; textc(264,6,.85f,GOLD,"Befehle"); for(int i=0;i<3;i++){ bool on=order_==i; frame(214,24+i*33,102,30,on?RGBA(130,40,30,255):BROWN,on?GOLD:EDGE); textc(265,29+i*33,.95f,on?GOLD:PARCH,O[i]); if(hit(214,24+i*33,102,30)) set_order(i); } static const char*F[4]={"Haufen","Linie","Schildwall","Keil"}; frame(214,126,102,30,BROWN,EDGE); textc(265,131,.9f,PARCH,F[form_]); if(hit(214,126,102,30)){ form_=(form_+1)&3; say(form_==0?"Formation auflösen!":form_==1?"Bildet eine Linie!":form_==2?"Schildwall!":"Bildet einen Keil!"); snd_play(S_YELL,.6f,0); } } else { char b[40]; textc(264,10,.9f,GOLD,"Rekord"); snprintf(b,40,"Runde %d",besta); textc(264,30,1,PARCH,b); }
	char b[40]; snprintf(b,40,"Besiegt: %d",g_kills); textc(264,164,.9f,PARCH,b); frame(214,184,102,24,BROWN,EDGE); textc(265,187,.85f,PARCH,"Pause"); if(hit(214,184,102,24)) kd|=KEY_START;
	text(6,214,.72f,RGBA(200,185,150,255),u->horse>=0?"R Schlag  L Block  X Waffe  A Absitzen  B Halt":"R Schlag  L Block  X Waffe  Y Tritt  B Sprung  A Pferd"); }

/* ---------------------------------------------------------------- screens */
static const u8 TI[6]={5,7,9,0,4,18}; /* start towns, one in each realm */
static void top2d(void){ char b[96];
	switch(st){
	case ST_TITLE: bg_top(NULL); rect(0,176,400,46,RGBA(0,0,0,140)); textc(201,179,1.9f,RGBA(0,0,0,255),GAME_NAME); textc(200,178,1.9f,GOLD,GAME_NAME); break;
	case ST_SETUP: bg_top("Schlacht"); rect(40,48,320,150,RGBA(0,0,0,150)); banner(q_fac,60,60,62,124); banner(q_en,278,60,62,124); textc(200,70,1,PARCH,FAC[q_fac]); textc(200,96,1.1f,GOLD,"gegen"); textc(200,124,1,PARCH,FAC[q_en]); snprintf(b,96,"%s",TROOP[q_fac][q_role].name); textc(200,160,.85f,PARCH,b); textc(200,206,.9f,GOLD,MAPN[q_map]); break;
	case ST_NEWCAMP: { bg_top("Neues Abenteuer"); rect(30,44,340,150,RGBA(0,0,0,170)); static const char*T[6]={"Verstoßener Adliger: nur der Name ist geblieben. Geschickt im Führen und Reiten.","Ruinierter Händler: alles verloren außer dem Gespür für Preise.","Entlassener Söldner: zäh und stark, doch das Schwert ist verpfändet.","Heimatloser Jäger: flink und wachsam, treffsicher mit dem Bogen.","Verstoßener Nomade: im Sattel geboren, aber ohne Pferd.","Entflohener Dieb: schnell, gerissen und gut im Plündern."}; textc(200,52,1,GOLD,w.name[0]?w.name:"Abenteurer"); wrapt(44,82,312,.9f,PARCH,T[nback]); char tw[96]; snprintf(tw,96,"%s im Reich %s",PLACE0[TI[ntown]].name,FAC[ntown]); snprintf(b,96,"Ihr habt Lumpen, eine Keule und ein paar Münzen. Ihr reist nach %s.",tw); wrapt(44,130,312,.9f,PARCH,b); break; }
	case ST_HELP: bg_top("Steuerung"); rect(8,38,384,198,RGBA(0,0,0,190)); { static const char*L[]={"Schiebepad: laufen / reiten","C-Stick (oder Stylus ziehen): umsehen","R oder ZR: ausholen, loslassen = zuschlagen","   Pad links/rechts/unten beim Drücken = Richtung","L oder ZL: Schild / Parade","X: Waffe wechseln     Y: Tritt     B: Springen","A: auf- und absitzen (Pferd in der Nähe)","Bogen: R halten zum Spannen, loslassen","Steuerkreuz: links Folgen, unten Halten, oben Angriff","Karte: Pad reiten, A betreten, X warten, R schneller"}; for(int i=0;i<10;i++) text(18,42+i*19,.86f,PARCH,L[i]); } break;
	case ST_OPT: bg_top("Einstellungen"); break;
	case ST_PAUSE: rect(0,0,400,240,RGBA(0,0,0,130)); textc(200,95,1.8f,GOLD,"Pause"); break;
	case ST_RESULT: rect(0,0,400,240,RGBA(20,14,8,255)); image(g_over==1?tWin:tLose,72,0,256,240,0,0,1,240/256.f,0xffffffff); rect(0,0,400,36,RGBA(0,0,0,170)); textc(200,6,1.3f,GOLD,g_over==1?"Sieg!":"Niederlage"); break; } }
static void cyc(int*v,int n,int d){ *v=(*v+n+d)%n; }
static void row(int id,float y,const char*l,const char*v,int*p,int n){ bool s=sel==id; frame(10,y,300,25,s?RGBA(140,96,48,245):BROWN,s?GOLD:EDGE); text(18,y+4,.85f,PARCH,l); textc(218,y+4,.85f,GOLD,v); textc(136,y+3,.95f,PARCH,"<"); textc(300,y+3,.95f,PARCH,">"); int d=0; if(hit(10,y,300,25)){ sel=id; d=tp.px<170?-1:1; } if(s&&(kd&KEY_LEFT)) d=-1; if(s&&(kd&KEY_RIGHT)) d=1; if(d){ cyc(p,n,d); snd_play(S_CLICK,.6f,0); } }
static void shopline(int id,float y,const char*what,int*lvl,int max,const int*price,const char*next){ char b[80]; bool can=*lvl<max-1; if(can) snprintf(b,80,"%s: %s (%d)",what,next,price[*lvl+1]); else snprintf(b,80,"%s: bestes gekauft",what); if(button(id,10,y,300,30,b,can&&sv.gold>=price[*lvl+1])){ (*lvl)++; sv.gold-=price[*lvl]; snd_play(S_COIN,1,0); save(); } }
static void bot2d(void){ char b[96];
	if(st==ST_GAME){ hud_bot(); return; } if(st==ST_WORLD){ if(cutt>=0) cut_bot(); else world_bot(); return; } if(st==ST_TOWN){ bg_bot(); return; }
	bg_bot();
	switch(st){
	case ST_TITLE: { nav(TROWS);
	 static int has=-1; static int lt; if(has<0||++lt>120){ has=world_has(); lt=0; } if(button(0,50,TY(0),220,TH,"Weiterspielen",has)){ if(world_load()){ has=-1; view=V_MAP; restt=0; cp=-1; grace=2; toworld=true; loadmap=0; } } else if(button(1,50,TY(1),220,TH,"Neues Abenteuer",true)) go(ST_NEWCAMP); else if(button(2,50,TY(2),220,TH,"Schnelle Schlacht",true)) { go(ST_SETUP); sel=6; } else if(button(3,50,TY(3),220,TH,"Arena",true)){ wave=0; arenaw=0; launch(2); } else if(button(4,50,TY(4),220,TH,"Steuerung",true)){ back=ST_TITLE; go(ST_HELP); } else if(button(5,50,TY(5),220,TH,"Einstellungen",true)) go(ST_OPT); else if(button(6,50,TY(6),220,TH,"Beenden",true)) quit=true;
	 if(sel==0&&!has) sel=1; break; }
	case ST_SETUP: { nav(8); static const char*R[3]={"Infanterie","Schütze","Reiter"},*D[3]={"Leicht","Normal","Schwer"}; row(0,6,"Dein Volk",FAC[q_fac],&q_fac,6); row(1,33,"Gegner",FAC[q_en],&q_en,7); row(2,60,"Karte",MAPN[q_map],&q_map,3); snprintf(b,96,"%d gegen %d",SIZES[q_size],SIZES[q_size]); row(3,87,"Armeegröße",b,&q_size,4); row(4,114,"Deine Rolle",R[q_role],&q_role,3); row(5,141,"Schwierigkeit",D[q_diff],&q_diff,3); if(button(6,10,172,196,58,"In die Schlacht!",true)) launch(0); else if(button(7,212,172,98,58,"Zurück",true)||(kd&KEY_B)) go(ST_TITLE); break; }
	case ST_NEWCAMP: { nav(5); static const char*B[6]={"Adliger","Händler","Kriegsveteran","Jäger","Steppennomade","Dieb"}; const char*TW[6]; for(int i=0;i<6;i++) TW[i]=PLACE0[TI[i]].name; if(button(0,10,10,300,32,"Namen eingeben",true)){ SwkbdState k; char nm[60]=""; swkbdInit(&k,SWKBD_TYPE_WESTERN,2,14); swkbdSetInitialText(&k,w.name); swkbdSetHintText(&k,tr("Euer Name")); swkbdSetValidation(&k,SWKBD_NOTEMPTY_NOTBLANK,0,0); if(swkbdInputText(&k,nm,sizeof nm)==SWKBD_BUTTON_CONFIRM){ snprintf(w.name,20,"%s",nm); for(char*c=w.name;*c;c++) if((u8)*c>=0xC4) *c='?'; u8trim(w.name); } } row(1,50,"Herkunft",B[nback],&nback,6); row(2,82,"Startstadt",TW[ntown],&ntown,6); static bool sure; if(button(3,10,124,300,52,sure?"Altes Spiel überschreiben: Ja":"Das Abenteuer beginnt!",true)&&(sure||!world_has()||!(sure=true))){ sure=false; map_load("world"); nav_init(); pbudget=99; srand(svcGetSystemTick()); world_new(nback,TI[ntown]); view=V_MAP; cp=-1; restt=0; grace=3; camy=0; w.tips=1; toworld=true; loadmap=0; } else if(button(4,70,188,180,40,"Zurück",true)||(kd&KEY_B)){ sure=false; go(ST_TITLE); } break; }
	case ST_HELP: nav(1); if(button(0,60,100,200,44,"Zurück",true)||(kd&KEY_B)) go(back); break;
	case ST_OPT: { nav(4); static const char*V[5]={"Aus","25 %","50 %","75 %","100 %"}; int v=(g_musicvol+12)/25; row(0,56,"Musik",V[v],&v,5); g_musicvol=v*25; int i=invy; row(1,88,"Kamera hoch/runter",i?"Umgekehrt":"Normal",&i,2); invy=i; static const char*LG[2]={"Deutsch","English"}; row(2,24,"Language",LG[g_lang],&g_lang,2); if(!g_sound) textc(160,126,.75f,PARCH,"Kein Ton: dspfirm.cdc fehlt auf der SD-Karte"); if(button(3,60,170,200,44,"Zurück",true)||(kd&KEY_B)){ save(); go(ST_TITLE); } break; }
	case ST_PAUSE: nav(3); if(button(0,60,40,200,44,"Weiter",true)||(kd&(KEY_B|KEY_START))) { st=ST_GAME; } else if(button(1,60,92,200,44,"Steuerung",true)){ back=ST_PAUSE; go(ST_HELP); } else if(button(2,60,144,200,44,campaign==3?"Rückzug":"Aufgeben",true)){ g_over=2; g_overt=9; S.fled=true; st=ST_GAME; } break;
	case ST_RESULT: { snprintf(b,96,"Besiegte Gegner: %d",g_kills); textc(160,20,1,PARCH,b); if(campaign==2) snprintf(b,96,"Runde %d erreicht (Rekord %d)",wave+1,besta); else snprintf(b,96,"Verluste: %d   Gegner: %d",S.lost[0],S.lost[1]); textc(160,46,.95f,PARCH,b); { nav(2); if(button(0,60,110,200,46,"Nochmal",true)){ wave=0; launch(campaign); } else if(button(1,60,164,200,46,"Hauptmenü",true)) go(ST_TITLE); } break; } } }
static void backtoworld(void){ toworld=true; loadmap=0; st=ST_TOWN; }
static void finish(void){ /* battle decided */
	if(campaign==3){ int r=g_over; wb_done(r,false); mopen(mn_result); backtoworld(); return; }
	if(campaign==2&&arenaw&&(g_over==2||(arenaw==2&&wave>=4))){ int n=wave+(g_over==1); if(n>besta&&!tmode){ besta=n; save(); } arena_end(n); campaign=0; backtoworld(); return; }
	if(campaign==2&&g_over==1){ wave++; if(wave>besta&&!tmode) besta=wave; save(); float hp=U[me].hp; arenawave(wave); su.php=130; begin(); U[me].hp=fminf(130,hp+60); say("Nächste Runde!"); return; }
	if(!resdone){ resdone=true; if(campaign==2) save(); music(g_over==1?"win":"lose",false); } go(ST_RESULT); }

/* everything that belongs to the original is made by the converter from the player's own copy and put into this program file */
static int data_open(void){ /* 0: fine, 1: missing (a game that did not go through the converter), 2: damaged */
	if(R_FAILED(romfsInit())) return 1; int v=0; FILE*f=fopen("romfs:/version.txt","rb"); if(!f) return 1; if(fscanf(f,"%d",&v)!=1) v=0; fclose(f); return v==DATA_VERSION&&world0_load()?0:2; }
#include "help.h"
int main(void){
	osSetSpeedupEnable(true); gfx_init(); int e=data_open(); if(e){ data_help(e); return 1; }
	APT_CheckNew3DS(&newds); irrstInit(); srand(svcGetSystemTick()); snd_init(); anim_load(); load(); troops_init(); tTitle=tex_get("ui_title",0);tMenu=tex_get("ui_menu",0);tBan=tex_get("ui_banners",0);tWin=tex_get("ui_win",0);tLose=tex_get("ui_lose",0);
	u64 last=svcGetSystemTick(); touchPosition old={0,0};
	while(aptMainLoop()&&!quit){
		u64 now=svcGetSystemTick(); float dt=(now-last)/(float)SYSCLOCK_ARM11; last=now; dt=clampf(dt,.001f,.05f); if(st==ST_WORLD){ float q=dt*60,n=roundf(q); if(n>=1&&fabsf(q-n)<.3f) dt=n/60; } /* even steps on the map */ tim+=dt;
		hidScanInput(); irrstScanInput(); kd=hidKeysDown(); kh=hidKeysHeld(); ku=hidKeysUp(); hidTouchRead(&tp); tdown=kd&KEY_TOUCH; circlePosition cpad,cs; hidCircleRead(&cpad); irrstCstickRead(&cs);
		In in={kd,kh,ku,0,0,0,0}; if(abs(cpad.dx)>18||abs(cpad.dy)>18){ in.cx=clampf(cpad.dx/145.f,-1,1); in.cy=clampf(cpad.dy/145.f,-1,1); } if(abs(cs.dx)>12||abs(cs.dy)>12){ in.rx=clampf(cs.dx/110.f,-1,1); in.ry=clampf(cs.dy/110.f,-1,1); } if((kh&KEY_TOUCH)&&!tdown&&st==ST_GAME&&tp.px<208){ in.rx+=(tp.px-old.px)*.14f; in.ry-=(tp.py-old.py)*.14f; } if(kh&KEY_TOUCH) old=tp; if(invy) in.ry=-in.ry;
		if(st==ST_WORLD) world_update(dt,&in); else if(st==ST_GAME&&S.peace){ if(kd&KEY_START){ campaign=0; mopen(mn_place); backtoworld(); } else { game_update(dt,&in); if(g_talk>=0){ int t=g_talk,k=PLACE0[cp].kind; g_talk=-1; campaign=0; mopen(k==2?mn_elder:t==0?mn_guild:t==2?mn_tavern:mn_place); if(k!=2&&t==1){ view=V_TRADE; sel=0; } backtoworld(); } } } else if(st==ST_GAME){ if((kd&KEY_START)&&!g_over){ go(ST_PAUSE); } else { game_update(dt,&in); if(g_over&&g_overt>(campaign==2&&g_over==1?2.f:4.f)) finish(); } } else if(st!=ST_PAUSE&&st!=ST_RESULT&&st!=ST_TOWN&&!(st==ST_HELP&&back==ST_PAUSE)&&loadmap<0) music("title",true);
		snd_update(); bool ing=st==ST_GAME||st==ST_PAUSE||(st==ST_HELP&&back==ST_PAUSE); float sl=(ing&&st==ST_GAME)||st==ST_WORLD?osGet3DSliderState():0;
		C3D_FrameBegin(C3D_FRAME_SYNCDRAW); g_tris=0;
		if(loadmap>=0){ C2D_Prepare(); C2D_TargetClear(rtTop,0xff000000); C2D_TargetClear(rtBot,0xff000000); ui_begin(rtTop); bg_top(NULL); rect(0,190,400,34,RGBA(0,0,0,170)); textc(200,196,1.1f,GOLD,toworld?"Die Reise geht weiter ...":campaign==2?"Die Arena wird vorbereitet ...":campaign==5?"Ihr geht hinein ...":"Die Armeen marschieren auf ..."); ui_begin(rtBot); bg_bot(); C3D_FrameEnd(0); music("",false); loadmap=-1; begin(); last=svcGetSystemTick(); continue; }
		gfxSet3D(sl>0);
		if(st==ST_WORLD){ world_prep(); world_draw(0,-sl*.12f); C2D_Flush(); } else if(ing){ game_prepare(); game_draw(0,-sl*.12f); C2D_Flush(); } else { C2D_Prepare(); C2D_TargetClear(rtTop,0xff000000); }
		ui_begin(rtTop); if(st==ST_WORLD){ world_top(); if(view>V_MENU) pagetop(); } else if(st==ST_GAME) hud_top(); else top2d(); C2D_Flush();
		if(sl>0){ if(st==ST_WORLD){ world_draw(1,sl*.12f); ui_begin(rtTopR); world_top(); if(view>V_MENU) pagetop(); } else { game_draw(1,sl*.12f); ui_begin(rtTopR); hud_top(); } C2D_Flush(); }
		C2D_TargetClear(rtBot,0xff000000); ui_begin(rtBot); bot2d(); C2D_Flush();
		C3D_FrameEnd(0);
	}
	save(); if(st==ST_WORLD) world_save(); snd_exit(); irrstExit(); C2D_Fini(); C3D_Fini(); gfxExit(); romfsExit(); return 0; }
