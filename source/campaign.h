/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
/* The living map of the land: settlements, parties, lords, wars, time. Included by main.c */
#include "world0.h"
#define NT 74
#define T_HERO 64
#define T_LORD 72
#define T_LORD2 73
typedef struct { Troop t; u8 lvl; } TroopD; static TroopD TT[NT]; static char tnames[NT][40];
typedef struct { u8 id,n,w,pad; u16 xp; } Stack;
enum { PT_LORD, PT_CARAVAN, PT_FARMER, PT_BANDIT, PT_HERD, PT_QCARA };
#define MAXPT 150
#define NST 10
#define NPATH 28
typedef struct { u8 on,type,fac,ns,np,ip,quest,inside; s16 lord,home,tgt,foe,fight,follow; float x,y,yaw,wait,think,ft,seen; s16 path[NPATH][2]; Stack st[NST]; } Party;
typedef struct { u8 fac,vol,volt,prosp,infest,burnt,ns,merc,mercn,impr,tourn,build; s16 lord,siegef,rel; float qcd,siege,raid,buildt; int tax; Stack st[NST]; u8 price[20],stock[20]; } PlaceS;
typedef struct { s16 party,rel; u8 fac,captive; float back; } LordS; /* lord id = faction*21+n, n=0 is the king */
#define PLORD 126
#define NLORD 126
typedef struct { u8 on,type,ready,item; s16 giver,lord,place,party,n,have; float due; int gold; } Quest;
#define MAXQ 8
#define NG 20
enum { SK_IRON,SK_STRIKE,SK_BOW,SK_ATHL,SK_RIDE,SK_SHIELD,SK_TRAIN,SK_LOOT,SK_PATH,SK_SPOT,SK_WOUND,SK_SURG,SK_ENG,SK_TRADE,SK_LEAD,SK_PRIS,NSK };
static const char*SKN[NSK]={"Eisenschwarte","Schlagkraft","Bogenzugkraft","Athletik","Reiten","Schild","Ausbilder","Plündern","Wegfindung","Aufklärung","Wundbehandlung","Chirurgie","Konstrukteur","Handel","Anführerschaft","Gefangene"};
static const u8 SKA[NSK]={0,0,0,1,1,1,2,1,2,2,2,2,2,3,3,3};
static const char*SKD[NSK]={"Mehr Lebenspunkte","Mehr Schaden mit Nahkampfwaffen","Mehr Schaden mit dem Bogen","Schneller zu Fuß","Schneller zu Pferd","Der Schild hält mehr aus","Truppen lernen jeden Tag dazu","Mehr Beute nach Kämpfen","Schneller auf der Karte","Heere früher sehen","Verwundete heilen schneller","Mehr Soldaten überleben","Belagerungen schneller vorbereiten","Bessere Preise beim Händler","Mehr Soldaten, bessere Moral","Mehr Gefangene mitführen"};
static const char*const ATD[4]={"Mehr Lebenspunkte und mehr Schaden im Nahkampf.","Schneller zu Fuß.","Ihr lernt schneller: +3 % Erfahrung je Punkt über 5.","Mehr Soldaten. Hilft beim Werben, am Hof und bei Wachen."};
static const char*ATN[4]={"Stärke","Beweglichkeit","Intelligenz","Charisma"};
typedef struct { const char*name; u16 price; bool food; } Good;
static const Good GD[NG]={{"Korn",30,1},{"Brot",50,1},{"Dörrfleisch",85,1},{"Räucherfisch",65,1},{"Käse",75,1},{"Kohlköpfe",30,1},{"Honig",220,1},{"Met",120,0},{"Wein",220,0},{"Salz",255,0},{"Öl",450,0},{"Töpferwaren",100,0},{"Wolle",130,0},{"Leinen",250,0},{"Eisen",264,0},{"Werkzeuge",410,0},{"Felle",391,0},{"Samt",1025,0},{"Gewürze",880,0},{"Vieh",80,0}};
typedef struct { const char*name,*outfit; float arm; int price; } ArmorT;
#define NARM 12
static const ArmorT AR_[NARM]={{"Grober Kittel","bauer_a",3,15},{"Lederwams","guard",8,120},{"Nomadenkleidung","kher_low",10,220},{"Gambeson","swad_low",13,420},{"Steppenrüstung","kher_arch",15,650},{"Kettenhemd","nord_arch",19,1200},{"Haubergeon","swad_arch",21,1700},{"Söldnerrüstung","merc",24,2600},{"Lamellenrüstung","vaeg_inf",27,3900},{"Wappenrock mit Kette","swad_inf",30,5200},{"Plattenrock","swad_cav",35,8500},{"Königsharnisch","king",42,16000}};
static const int WPRC[19]={90,900,240,120,280,420,70,20,480,900,160,520,650,420,380,80,460,300,980},SPRC[8]={350,420,140,480,60,420,420,250},HPRC[7]={2400,1900,420,240,850,2100,1250};
typedef struct { u32 magic; float time,x,y,yaw,wait; char name[20]; int gold,xp,renown,honor; u8 lvl,ap,sp,attr[4],sk[NSK],pfac,merc,ns,np,home; s8 frel[7]; float hp,morale,food,mercend,captive; int wpn,wpn2,shield,armor,horse; Stack st[24],pr[16]; u8 good[NG]; u8 war[7][7]; float peace[7][7]; s16 ftgt[7]; float ftime[7]; Party pt[MAXPT]; PlaceS pl[NPLACE]; LordS ld[NLORD]; Quest q[MAXQ]; s16 heroat[8]; u8 herowith[8]; s16 plord[4]; int kills,wins; float lastwage; char log[8][72]; u8 tips; } World;
static World w; static bool wok;
#define NG_ NG
#include "lifedef.h"
 static u8 terr[400*400]; static float logt; static int gomenu; static float restt;
#define WMAGIC 0x57435732
#define FAC_BANDIT 7
#define FAC_NONE 6
static const char*FN[8]={"Westmark","Nordwald","Steppenreich","Fjordland","Bergbund","Wüstenreich","Euer Reich","Banditen"};
static const u32 FC[8]={RGBA(235,90,70,255),RGBA(225,230,225,255),RGBA(200,120,230,255),RGBA(110,165,250,255),RGBA(110,210,110,255),RGBA(245,195,80,255),RGBA(255,255,140,255),RGBA(170,150,140,255)};
static void u8trim(char*s){ int n=strlen(s),i=n; while(i>0&&((u8)s[i-1]&0xC0)==0x80) i--; if(i>0&&(u8)s[i-1]>=0xC0){ int c=(u8)s[i-1],need=c>=0xF0?4:c>=0xE0?3:2; if(n-i+1<need) s[i-1]=0; } } /* never leave half a letter at the end */
#define cutnote(n,cap,s) (void)(n)
static void wlog(const char*f,...){ va_list a; memmove(w.log[1],w.log[0],7*72); va_start(a,f); int n=vsnprintf(w.log[0],72,f,a); va_end(a); u8trim(w.log[0]); cutnote(n,72,w.log[0]); logt=6; }

/* ------------------------------------------------ troops */
static const int SLV[8]={4,9,14,25,14,24,21,28};
static const char*TN[8][8]={{"Westmark-Rekrut","Westmark-Miliz","Westmark-Fußsoldat","Westmark-Sergeant","Westmark-Armbrustschütze","Westmark-Scharfschütze","Westmark-Waffenknecht","Westmark-Ritter"},{"Nordwald-Rekrut","Nordwald-Fußsoldat","Nordwald-Veteran","Nordwald-Infanterie","Nordwald-Schütze","Nordwald-Scharfschütze","Nordwald-Reiter","Nordwald-Ritter"},{"Steppen-Stammeskrieger","Steppen-Scharmützler","Steppen-Reiter","Reiterveteran","Berittener Bogenschütze","Bogenschützenveteran","Steppen-Lanzer","Lanzenreiter"},{"Fjord-Rekrut","Fjord-Fußsoldat","Ausgebildeter Fjordmann","Fjord-Veteran","Fjord-Jäger","Fjord-Bogenschütze","Fjord-Krieger","Fjord-Huscarl"},{"Berg-Stammeskrieger","Berg-Speerträger","Berg-Speerkämpfer","Berg-Veteran","Berg-Armbrustschütze","Berg-Scharfschütze","Berghauptmann","Berg-Sergeant"},{"Wüsten-Rekrut","Wüsten-Fußsoldat","Fußsoldatenveteran","Wüsten-Infanterist","Wüsten-Bogner","Meisterbogenschütze","Wüsten-Reiter","Wüsten-Mameluke"},{"Plünderer","Bandit","Gebirgsbandit","Waldbandit","Seeräuber","Steppenbandit","Taigabandit","Wüstenräuber"},{"Bauer","Karawanenwache","Wachmann","Landsknecht","Landsknecht-Schütze","Landsknecht-Reiter","Deserteur","Elite-Schwertkämpfer"}};
static const char*HN[8]={"Rurik","Emmerich","Anselm","Sigrun","Wigbert","Konrad","Ottokar","Silvan"}; static const int HCOST[8]={0,0,0,500,200,400,300,300};
static const char*HT[8]={"Ich kenne jeden Pfad im Land. Nehmt mich mit, und Ihr verirrt Euch nie wieder.","Einst war ich Händler. Räuber nahmen mir alles, doch vom Feilschen verstehe ich noch immer etwas.","Ich bin Wundarzt. Wo gekämpft wird, da braucht man mich.","Ich bin am kalten Meer geboren, und meine Axt ist noch jedem Mann gewachsen.","Ich war Ausbilder bei den Armbrustschützen, bis ich einem Edelmann die Meinung sagte.","Gebt mir einen Haufen Bauern, und ich gebe Euch eine Armee zurück.","Belagerungsmaschinen sind meine Leidenschaft. Kein Tor hält meinen Berechnungen stand.","Dichter, Krieger, Liebling der Damen. Ihr habt sicher von mir gehört!"};
static const u8 HSK[8][3][2]={{{SK_PATH,4},{SK_SPOT,3},{SK_RIDE,2}},{{SK_TRADE,5},{SK_WOUND,1},{SK_LOOT,2}},{{SK_SURG,4},{SK_WOUND,5},{SK_TRADE,1}},{{SK_STRIKE,4},{SK_IRON,4},{SK_LOOT,3}},{{SK_TRAIN,3},{SK_SPOT,2},{SK_WOUND,2}},{{SK_TRAIN,5},{SK_LEAD,1},{SK_STRIKE,3}},{{SK_ENG,5},{SK_SURG,1},{SK_TRADE,2}},{{SK_LOOT,4},{SK_PATH,2},{SK_RIDE,4}}};
static void troops_init(void){
	static const char*LOW[6]={"swad_low","vaeg_low","kher_low","nord_low","rhod_low","sarr_low"};
	for(int f=0;f<6;f++) for(int s=0;s<8;s++){ TroopD*d=&TT[f*8+s]; const Troop*b=&TROOP[f][s==4||s==5?ARCH:s>5?CAV:INF]; d->t=*b; d->t.name=TN[f][s]; d->lvl=SLV[s];
		if(s==0){ d->t.outfit=f==5?"sarr_low":f==2?"kher_low":f&1?"bauer_b":"bauer_a"; d->t.armor=2; d->t.wpn=f==2?3:f==4?6:7; d->t.wpn2=-1; d->t.shield=-1; d->t.horse=-1; }
		if(s==1){ d->t.outfit=LOW[f]; d->t.armor=9; d->t.wpn=f==3?8:f==4?6:TROOP[f][INF].wpn; d->t.shield=f==2?-1:4; d->t.horse=f==2?2:-1; }
		if(s==2){ d->t.armor-=5; if(f==2) d->t.horse=2; } if(s==3){ d->t.armor+=4; if(f==2) d->t.horse=2; } if(s==4) d->t.armor-=2; if(s==5) d->t.armor+=5; if(s==6){ d->t.armor-=4; if(f==0) d->t.horse=4; } }
	static const Troop B[16]={{0,"looter",3,7,-1,-1,-1},{0,"looter",8,6,-1,4,-1},{0,"looter",9,8,-1,4,-1},{0,"guard",8,15,6,-1,-1},{0,"raider",15,9,-1,2,-1},{0,"kher_low",10,17,3,-1,2},{0,"vaeg_low",11,8,-1,4,-1},{0,"sarr_low",12,14,4,-1,2},
		{0,"bauer_b",2,7,-1,-1,-1},{0,"guard",14,0,-1,2,3},{0,"guard",10,10,-1,4,-1},{0,"merc",22,1,-1,0,-1},{0,"merc",19,18,0,-1,-1},{0,"merc",22,13,1,0,4},{0,"swad_low",12,0,-1,4,-1},{0,"merc",28,9,-1,3,-1}}; static const u8 BL[16]={4,10,11,11,16,12,14,14,2,14,9,20,19,20,12,25};
	for(int i=0;i<16;i++){ TT[48+i].t=B[i]; TT[48+i].t.name=TN[6+i/8][i&7]; TT[48+i].lvl=BL[i]; }
	static const Troop HR[8]={{0,"guard",12,6,-1,4,3},{0,"guard",12,0,-1,2,-1},{0,"bauer_b",8,10,-1,-1,-1},{0,"nord_cav",22,9,-1,3,-1},{0,"rhod_arch",18,18,6,-1,-1},{0,"merc",24,1,-1,0,-1},{0,"rhod_low",16,10,-1,4,-1},{0,"sarr_inf",20,14,4,7,4}}; for(int i=0;i<8;i++){ TT[T_HERO+i].t=HR[i]; TT[T_HERO+i].t.name=HN[i]; TT[T_HERO+i].lvl=16+i; }
	Troop k={"Fürst","king",38,1,-1,0,0}; TT[T_LORD].t=k; TT[T_LORD2].t=k; TT[T_LORD].lvl=TT[T_LORD2].lvl=34; }
static bool mountedt(int id){ return TT[id].t.horse>=0; }
static int up1(int id,int k){ int g=id/8,s=id&7; if(id>=T_HERO) return -1; if(g<6){ static const s8 U1[8][2]={{1,-1},{2,4},{3,6},{-1,-1},{5,-1},{-1,-1},{7,-1},{-1,-1}}; int r=U1[s][k]; return r<0?-1:g*8+r; } if(g==6){ return s==0&&!k?49:-1; } static const s8 U7[8][2]={{2,-1},{5,-1},{3,4},{7,-1},{-1,-1},{-1,-1},{3,-1},{-1,-1}}; int r=U7[s][k]; return r<0?-1:56+r; }
static int upneed(int id){ int l=TT[id].lvl; return 20+l*l*6/5; } static int upcost(int id){ int l=TT[id].lvl; return l*(mountedt(id)?7:4); }
static int xpof(int id){ int l=TT[id].lvl+10; return l*l/10; }
static float power1(int id){ float l=TT[id].lvl+5; return l*l*.01f*(mountedt(id)?1.2f:1); }
static float stpower(const Stack*s,int n){ float p=0; for(int i=0;i<n;i++) p+=power1(s[i].id)*(s[i].n-s[i].w); return p; }
static int stcount(const Stack*s,int n){ int c=0; for(int i=0;i<n;i++) c+=s[i].n; return c; } static int stready(const Stack*s,int n){ int c=0; for(int i=0;i<n;i++) c+=s[i].n-s[i].w; return c; }
static bool stadd(Stack*s,u8*ns,int max,int id,int n){ if(n<=0) return true; for(int i=0;i<*ns;i++) if(s[i].id==id){ if(s[i].n+n>250) n=250-s[i].n; s[i].n+=n; return true; } if(*ns>=max) return false; Stack a={id,n>250?250:n,0,0,0}; s[(*ns)++]=a; return true; }
static int stroom(const Stack*s,int ns,int max,int id){ for(int i=0;i<ns;i++) if(s[i].id==id) return 250-s[i].n; return ns<max?250:0; } /* how many more of this kind fit */
static void stdel(Stack*s,u8*ns,int i){ for(int k=i;k<*ns-1;k++) s[k]=s[k+1]; (*ns)--; }
static void sttake(Stack*s,u8*ns,int i,int n){ if(n>=s[i].n){ stdel(s,ns,i); return; } int o=s[i].n; s[i].xp=(int)s[i].xp*(o-n)/o; s[i].n-=n; if(s[i].w>s[i].n) s[i].w=s[i].n; }
static void stloss(Stack*s,u8*ns,float f){ for(int i=*ns-1;i>=0;i--){ if(s[i].id>=T_HERO&&s[i].id<T_LORD) continue; /* companions do not just vanish */ float x=s[i].n*f; int d=(int)x+(rnd()<x-(int)x); if(d>0) sttake(s,ns,i,d); } }

/* ------------------------------------------------ player values */
static int skill(int s){ int b=w.sk[s]; if(s>=SK_TRAIN&&s!=SK_LEAD&&s!=SK_PRIS) for(int h=0;h<8;h++) if(w.herowith[h]) for(int k=0;k<3;k++) if(HSK[h][k][0]==s&&HSK[h][k][1]>b){ bool ok=false; for(int i=0;i<w.ns;i++) if(w.st[i].id==T_HERO+h&&!w.st[i].w) ok=true; if(ok) b=HSK[h][k][1]; } return b+life_sk(s); }
static int pmax(void){ return 12+w.sk[SK_LEAD]*6+w.attr[3]+w.renown/15; } static int pcount(void){ return stcount(w.st,w.ns); }
static int clampi(int a,int b,int c);
/* own places of these kinds with improvement bit, three at most */
static int nbld(int kinds,int bit){ int n=0; for(int i=0;i<NPLACE&&n<3;i++) n+=(kinds>>PLACE0[i].kind&1)&&w.pl[i].lord==PLORD&&(w.pl[i].impr&bit); return n; }
static int prmax(void){ return 5+w.sk[SK_PRIS]*8+nbld(3,1)*10; } static int maxhp(void){ return 90+w.attr[0]*2+w.sk[SK_IRON]*6; }
static int wage1(int id){ if(id>=T_HERO) return id<T_LORD?18:0; int l=TT[id].lvl+3; float v=l*l/25.f; if(mountedt(id)) v*=1.5f; if(id>=56) v*=1.4f; return v<1?1:v; }
static int ownwages(void){ int s=0; for(int i=0;i<w.ns;i++) s+=wage1(w.st[i].id)*w.st[i].n; return s*(20-w.sk[SK_LEAD])/20; }
static int wages(void){ int s=ownwages(); for(int p=0;p<NPLACE;p++) if(w.pl[p].lord==PLORD) for(int i=0;i<w.pl[p].ns;i++) s+=wage1(w.pl[p].st[i].id)*w.pl[p].st[i].n/2; return s; }
static int foodkinds(void){ int n=0; for(int i=0;i<7;i++) n+=w.good[i]>0; return n; } static int cargo(void){ int n=0; for(int i=0;i<NG;i++) n+=w.good[i]; return n; }
static float foodd(void){ int u=0; for(int k=0;k<7;k++) u+=w.good[k]; return (w.food+u*40)/((pcount()+1)*.5f); } /* days until the food is gone */
static float moralet(void){ float m=48+w.sk[SK_LEAD]*6+foodkinds()*4-pcount()*.25f+fminf(12,w.renown*.02f)+clampf(w.honor*.15f,-8,8)+(w.good[8]?7:w.good[7]?4:0); if(!foodkinds()&&w.food<=0) m-=25; return clampf(m,0,99); }
static int xpfor(int l){ return 90*l*l+130*l; } /* total xp needed for level l+1 */
static void addxp(int x){ x=x*(100+clampi((w.attr[2]-5)*3,0,60))/100; w.xp+=x; while(w.lvl<60&&w.xp>=xpfor(w.lvl)){ w.lvl++; w.ap++; w.sp+=1+(w.lvl%3==0); wlog("Ihr habt Stufe %d erreicht!",w.lvl); snd_play(S_VICTORY,.7f,0); } }
static void addren(int r){ w.renown+=r; if(r>0) wlog("Ansehen +%d (%d)",r,w.renown); }
static int clampi(int v,int a,int b){ return v<a?a:v>b?b:v; }
static void frel(int f,int d){ if(f<6) w.frel[f]=clampi(w.frel[f]+d,-100,100); }
static void prel(int p,int d){ w.pl[p].rel=clampi(w.pl[p].rel+d,-100,100); wlog("Beziehung zu %s %+d",PLACE0[p].name,d); }
static void lrel(int l,int d){ w.ld[l].rel=clampi(w.ld[l].rel+d,-100,100); wlog("Beziehung zu %s %+d",lf.lnm[l],d); }
static const char*lname(int l){ return l==PLORD?w.name:l<0||l>=NLORD?"niemand":lf.lnm[l]; }
static bool phostile(int f){ if(f==FAC_BANDIT) return true; if(f>6) return false; if(f==w.pfac&&w.pfac!=FAC_NONE) return false; if(f==6) return false; if(w.pfac!=FAC_NONE&&w.war[w.pfac][f]) return true; if(w.pfac==FAC_NONE&&w.home&&w.war[6][f]) return true; return w.frel[f]<=-10; }
static bool fhostile(int a,int b){ if(a==b) return false; if(a==FAC_BANDIT||b==FAC_BANDIT) return true; return w.war[a][b]; }
static float pspeed(void){ int n=pcount(),m=0; for(int i=0;i<w.ns;i++) if(mountedt(w.st[i].id)) m+=w.st[i].n; float s=4.9f+(w.horse>=0?.5f:0)+(n?1.3f*m/n:1)-n*.012f-stcount(w.pr,w.np)*.012f-w.good[19]*.06f; s*=1+skill(SK_PATH)*.035f+nbld(3,2)*.06f; if(season()==3) s*=.92f; if(lf.tack&&w.horse>=0) s*=1.05f; return s<2.2f?2.2f:s; }

/* ------------------------------------------------ way finding on one unit cells */
#define WN 400
static u16*pg; static u8*pd; static u32*heap; static int hn,pbudget; static u8*pass;
static void hpush(u32 v){ if(hn>=60000) return; int i=hn++; while(i>0){ int p=(i-1)/2; if(heap[p]<=v) break; heap[i]=heap[p]; i=p; } heap[i]=v; }
static u32 hpop(void){ u32 r=heap[0],v=heap[--hn]; int i=0; for(;;){ int c=i*2+1; if(c>=hn) break; if(c+1<hn&&heap[c+1]<heap[c]) c++; if(heap[c]>=v) break; heap[i]=heap[c]; i=c; } heap[i]=v; return r; }
static void nav_init(void){ if(!pg){ pg=malloc(WN*WN*2); pd=malloc(WN*WN); heap=malloc(60000*4); pass=malloc(WN*WN); FILE*f=fopen("romfs:/terrain.bin","rb"); if(f){ fread(terr,1,sizeof terr,f); fclose(f); } }
	for(int y=0;y<WN;y++) for(int x=0;x<WN;x++){ int n=0; for(int k=0;k<4;k++) n+=!map_block(x+.25f+(k&1)*.5f,y+.25f+(k>>1)*.5f); int t=terr[y*WN+x]; pass[y*WN+x]=n<2?0:t==11||t==9||t==10||t==13?13:t==12?15:t==4?12:t==5?11:10; }
	/* cut off pockets (an islet, a hole in the rocks) can never be reached and made the search go over the whole map: close them */
	u32*q=heap; int best=0,bn=0,cn=0; memset(pd,0,WN*WN); for(int i=0;i<WN*WN&&cn<250;i++) if(pass[i]&&!pd[i]){ cn++; int a=0,n=0,cnt=0; q[n++]=i; pd[i]=cn; while(n!=a){ int c=q[a]; a=(a+1)%60000; cnt++; static const s16 E[4]={1,-1,WN,-WN}; for(int k=0;k<4;k++){ int m=c+E[k]; if(m<0||m>=WN*WN||(k<2&&m/WN!=c/WN)||!pass[m]||pd[m]) continue; pd[m]=cn; q[n]=m; n=(n+1)%60000; } } if(cnt>bn){ bn=cnt; best=cn; } } for(int i=0;i<WN*WN;i++) if(pd[i]!=best) pass[i]=0; }
static bool walk_ok(float x,float y){ int i=x,j=y; return i>0&&j>0&&i<WN-1&&j<WN-1&&pass[j*WN+i]; }
static bool nav_los(float x0,float y0,float x1,float y1){ float d=hypotf(x1-x0,y1-y0); int n=d*2.5f+1; for(int i=1;i<=n;i++){ float t=(float)i/n; if(!walk_ok(x0+(x1-x0)*t,y0+(y1-y0)*t)) return false; } return true; }
static bool nearwalk(float*x,float*y){ if(walk_ok(*x,*y)) return true; for(int r=1;r<14;r++) for(int k=0;k<16;k++){ float a=k*PI/8,X=*x+cosf(a)*r,Y=*y+sinf(a)*r; if(walk_ok(X,Y)){ *x=floorf(X)+.5f; *y=floorf(Y)+.5f; return true; } } return false; }
static int nav_path(float x0,float y0,float x1,float y1,s16(*out)[2]){ /* way points in 1/50 units */
	nearwalk(&x0,&y0); nearwalk(&x1,&y1); if(nav_los(x0,y0,x1,y1)){ out[0][0]=x1*50; out[0][1]=y1*50; return 1; }
	pbudget--; memset(pg,255,WN*WN*2); hn=0; int s=(int)y1*WN+(int)x1,g=(int)y0*WN+(int)x0,gx=x0,gy=y0; pg[s]=0; pd[s]=8; hpush(s); static const s8 D[8][2]={{1,0},{-1,0},{0,1},{0,-1},{1,1},{-1,1},{1,-1},{-1,-1}}; bool ok=false;
	while(hn){ u32 v=hpop(); int c=v&0x3ffff; if(c==g){ ok=true; break; } int x=c%WN,y=c/WN; if(pd[c]&16) continue; pd[c]|=16; int G=pg[c]; { int dx=abs(x-gx),dy=abs(y-gy),h=13*(dx+dy)-7*(dx<dy?dx:dy); if((int)(v>>18)>G+h) continue; }
		for(int k=0;k<8;k++){ int a=x+D[k][0],b=y+D[k][1]; if(a<1||b<1||a>=WN-1||b>=WN-1) continue; int m=b*WN+a; if(!pass[m]||(pg[m]!=0xffff&&(pd[m]&16))) continue; if(k>3&&(!pass[y*WN+a]||!pass[b*WN+x])) continue; int q=G+pass[m]*(k>3?14:10)/10; if(q<pg[m]){ pg[m]=q; pd[m]=k; int dx=abs(a-gx),dy=abs(b-gy); hpush((u32)(q+13*(dx+dy)-7*(dx<dy?dx:dy))<<18|m); } } }
	if(!ok) return 0; int c=g,n=0; float ax=x0,ay=y0,lx=x0,ly=y0; int guard=0; while(c!=s&&guard++<4000){ int k=pd[c]&7; c-=D[k][1]*WN+D[k][0]; float x=c%WN+.5f,y=c/WN+.5f; if(!nav_los(ax,ay,x,y)&&n<NPATH-1){ out[n][0]=lx*50; out[n][1]=ly*50; n++; ax=lx; ay=ly; } lx=x; ly=y; } out[n][0]=x1*50; out[n][1]=y1*50; return n+1; }
static float terrspeed(float x,float y){ int i=clampi(x,0,WN-1),j=clampi(y,0,WN-1); int p=pass[j*WN+i]; return p?10.f/p:.7f; }
static float hour(void){ return fmodf(w.time,24); } static int day(void){ return (int)(w.time/24)+1; } static bool night(void){ float h=hour(); return h<5||h>21; }

/* ------------------------------------------------ parties */
static int pnew(int type,int fac,float x,float y){ for(int i=0;i<MAXPT;i++) if(!w.pt[i].on){ Party*p=&w.pt[i]; memset(p,0,sizeof*p); p->on=1; p->type=type; p->fac=fac; p->x=x; p->y=y; p->lord=p->home=p->tgt=p->foe=p->fight=p->follow=-1; p->think=rnd()*2; return i; } return -1; }
static const char*pname(const Party*p){ static char b[64]; switch(p->type){ case PT_LORD: return lname(p->lord); case PT_CARAVAN: snprintf(b,64,"Karawane (%s)",FN[p->fac]); return b; case PT_QCARA: return "Händlerkarawane"; case PT_FARMER: snprintf(b,64,"Bauern aus %s",p->home>=0?PLACE0[p->home].name:"dem Dorf"); return b; case PT_HERD: return "Viehherde"; default: return p->ns?(p->st[0].id==48?"Plünderer":p->st[0].id==62?"Deserteure":p->st[0].id==50?"Gebirgsbanditen":p->st[0].id==51?"Waldbanditen":p->st[0].id==53?"Steppenbanditen":p->st[0].id==54?"Taigabanditen":TT[p->st[0].id].t.name):"Banditen"; } }
static int randid(int f){ float r=rnd(); return f*8+(r<.22f?0:r<.45f?1:r<.62f?2:r<.70f?3:r<.84f?4:r<.89f?5:r<.96f?6:7); }
static int nearplace(float x,float y,int kindmask,int fac,float*dd){ int b=-1; float bd=1e9f; for(int i=0;i<NPLACE;i++) if((kindmask>>PLACE0[i].kind&1)&&(fac<0||w.pl[i].fac==fac)){ float d=hypotf(PLACE0[i].x-x,PLACE0[i].y-y); if(d<bd){ bd=d; b=i; } } if(dd)*dd=bd; return b; }
static int randplace(int kindmask,int fac){ int n=0,b=-1; for(int i=0;i<NPLACE;i++) if((kindmask>>PLACE0[i].kind&1)&&(fac<0||w.pl[i].fac==fac)&&rand()%++n==0) b=i; return b; }
static int lordideal(int l){ return l%21==0?70:34+(l*7)%22; }
static void lordspawn(int l){ LordS*L=&w.ld[l]; int f=L->fac; int h=-1; for(int i=0;i<NPLACE;i++) if(PLACE0[i].kind<2&&w.pl[i].lord==l&&w.pl[i].fac==f){ h=i; break; } if(h<0) h=randplace(3,f); if(h<0){ L->back=w.time+72; return; } int i=pnew(PT_LORD,f,PLACE0[h].x,PLACE0[h].y); if(i<0){ L->back=w.time+12; return; } Party*p=&w.pt[i]; p->lord=l; p->home=h; p->inside=1; p->wait=rndr(1,20); L->party=i; nearwalk(&p->x,&p->y); int n=lordideal(l)*rndr(.55f,.9f); for(int k=0;k<n;k++) stadd(p->st,&p->ns,NST,randid(l/21),1); }
static void bandspawn(int s){ static const u8 K[8]={48,53,54,51,50,52,52,55}; float x,y; int g=s; if(s==0){ int v=rand()%NPLACE; x=PLACE0[v].x+rndr(-14,14); y=PLACE0[v].y+rndr(-14,14); if(day()>12&&rnd()<.2f) g=-1; } else { x=SPAWN[s][0]+rndr(-26,26); y=SPAWN[s][1]+rndr(-26,26); } x=clampf(x,5,395); y=clampf(y,5,395); if(!nearwalk(&x,&y)||hypotf(x-w.x,y-w.y)<14) return; int i=pnew(PT_BANDIT,FAC_BANDIT,x,y); if(i<0) return; Party*p=&w.pt[i]; int id=g<0?62:K[g]; p->home=s; float gr=1+fminf(1.6f,day()*.012f); int n=(s==0&&g==0?rndr(3,12):rndr(5,17))*gr; stadd(p->st,&p->ns,NST,id,n); }
static float partyspeed(const Party*p){ float s=p->type==PT_LORD?4.7f:p->type==PT_CARAVAN?4.4f:p->type==PT_FARMER?3.7f:p->type==PT_HERD?3.6f:p->type==PT_QCARA?4.1f:p->st[0].id==53||p->st[0].id==55?5.6f:4.9f; return s-stcount(p->st,p->ns)*.008f; }
static bool goal(Party*p,float x,float y){ if(pbudget<=0){ p->think=.15f; return false; } p->np=nav_path(p->x,p->y,x,y,p->path); p->ip=0; p->yaw=p->yaw; return p->np>0; }
static bool goplace(Party*p,int t){ if(t<0) return false; p->tgt=t; p->inside=0; if(p->type==PT_CARAVAN) life_next(-1-(int)(p-w.pt)); if(!goal(p,PLACE0[t].x,PLACE0[t].y)){ if(pbudget>0) p->tgt=-1; return false; } return true; }
static bool phidden(const Party*p){ return p->inside; }
static float ppower(const Party*p){ static const float T[6]={1.05f,1,1.18f,1.04f,1,.94f}; return stpower(p->st,p->ns)*(p->type==PT_LORD&&p->lord>=0?T[lf.ltrait[p->lord]%6]:1)+(p->type==PT_LORD?3:0)+.3f; }
static float mypower(void){ return stpower(w.st,w.ns)*(1+(lf.gear[0]+lf.gear[1])*.06f)+power1(T_LORD)*(.2f+.4f*fminf(1,(AR_[w.armor].arm+WPN[w.wpn].dmg*.5f)/50))+w.lvl*.15f; }
static bool phost(const Party*p){ return p->type==PT_HERD||p->type==PT_QCARA||(p->type==PT_BANDIT&&!p->quest&&lf.gang>=25)?false:phostile(p->fac); }
static void qfail(int q,const char*why);
static void lorddown(Party*p,int by){ int l=p->lord; if(l>=0){ w.ld[l].party=-1; w.ld[l].back=w.time+rndr(40,110); life_down(l); } for(int q=0;q<MAXQ;q++) if(w.q[q].on&&w.q[q].party==p-w.pt){ w.q[q].party=-1; if(p->type==PT_QCARA&&!w.q[q].ready) qfail(q,"Karawane überfallen"); } for(int i=0;i<MAXPT;i++) if(w.pt[i].on){ if(w.pt[i].fight==p-w.pt) w.pt[i].fight=-1; if(w.pt[i].foe==p-w.pt) w.pt[i].foe=-1; } (void)by; for(int k=0;k<3;k++) if(lf.car[k].on&&lf.car[k].party==p-w.pt) lf.car[k].party=-1; p->on=0; }
static void placetake(int p,int f,int lord){ PlaceS*c=&w.pl[p]; int old=c->fac; c->fac=f; c->lord=lord; c->siege=0; c->siegef=-1; c->qcd=0; if(PLACE0[p].kind<2){ for(int i=0;i<NPLACE;i++) if(PLACE0[i].parent==p){ if(w.pl[i].lord==PLORD&&f==w.pfac) continue; w.pl[i].fac=f; w.pl[i].lord=lord; } wlog("%s ist an %s gefallen!",PLACE0[p].name,FN[f]); } for(int i=0;i<7;i++) if(w.ftgt[i]==p) w.ftgt[i]=-1; int n=0; for(int i=0;i<NPLACE;i++) n+=PLACE0[i].kind<2&&w.pl[i].fac==old; if(!n&&old<6){ wlog("%s hat alle Burgen verloren und ist vernichtet!",FN[old]); for(int l=0;l<NLORD;l++) if(w.ld[l].fac==old){ int q=w.ld[l].party; if(q>=0&&w.pt[q].on) w.pt[q].on=0; w.ld[l].party=-1; w.ld[l].fac=f<6?f:l%6; w.ld[l].back=w.time+rndr(48,160); } }
	if(!n&&old==6&&w.home&&w.pfac==6){ /* the player's realm has lost its last walls */ int g=f<6?f:PLACE0[p].fac; w.home=0; for(int k=0;k<7;k++) w.war[6][k]=w.war[k][6]=lf.ally[6][k]=lf.ally[k][6]=0; w.ftgt[6]=-1; for(int i=0;i<NPLACE;i++) if(w.pl[i].fac==6) w.pl[i].fac=g; for(int l=0;l<NLORD;l++) if(w.ld[l].fac==6){ w.ld[l].fac=g; int q=w.ld[l].party; if(q>=0&&w.pt[q].on) w.pt[q].fac=g; } wlog("Euer Reich ist untergegangen. Fangt neu an!"); } }
static void setwar(int a,int b,bool on){ w.war[a][b]=w.war[b][a]=on; w.peace[a][b]=w.peace[b][a]=w.time; if(a<6&&b<6){ if(on) wlog("Krieg: %s gegen %s!",FN[a],FN[b]); else wlog("Frieden: %s und %s",FN[a],FN[b]); } else if(w.home&&w.pfac==6&&(a==6||b==6)){ wlog(on?"Krieg zwischen Euch und %s!":"Frieden zwischen Euch und %s",FN[a==6?b:a]); snd_play(S_YELL,.6f,0); } if(on){ lf.ally[a][b]=lf.ally[b][a]=0; life_war(a,b); } if(!on) for(int i=0;i<NPLACE;i++) if((w.pl[i].siegef==a&&w.pl[i].fac==b)||(w.pl[i].siegef==b&&w.pl[i].fac==a)){ w.pl[i].siege=0; w.pl[i].siegef=-1; } if(!on){ if(w.ftgt[a]>=0&&w.pl[w.ftgt[a]].fac==b) w.ftgt[a]=-1; if(w.ftgt[b]>=0&&w.pl[w.ftgt[b]].fac==a) w.ftgt[b]=-1; } }

static void think(int i,Party*p){
	p->think=rndr(.8f,1.7f); if(p->fight>=0||p->type==PT_HERD) return; float my=ppower(p);
	if(p->type==PT_QCARA) return;
	/* look around: chase the weak, run from the strong */
	int best=-1,fear=-1; float bd=p->type==PT_LORD?8:7,fd=6; if(!p->inside) for(int k=0;k<MAXPT;k++){ Party*o=&w.pt[k]; if(!o->on||k==i||o->inside||o->type==PT_HERD||!fhostile(p->fac,o->fac)) continue; float d=hypotf(o->x-p->x,o->y-p->y); if(d>8) continue; float q=ppower(o); if(q>my*1.5f){ if(d<fd){ fd=d; fear=k; } } else if(p->type!=PT_CARAVAN&&p->type!=PT_FARMER&&q<my*.85f&&o->fight<0&&d<bd&&!(p->type==PT_BANDIT&&p->quest)&&!(p->type==PT_LORD&&o->type==PT_BANDIT&&(o->quest||(i*7+k)%3))){ bd=d; best=k; } }
	float dp=hypotf(w.x-p->x,w.y-p->y); bool ph=phost(p)&&!restt&&w.captive<=0; if(ph&&!p->inside&&p->type!=PT_FARMER&&dp<(p->type==PT_BANDIT?6.5f:8)){ float q=mypower(); if(my>q*.8f&&p->type!=PT_CARAVAN){ if(dp<bd){ best=1000; bd=dp; } } else if(q>my*1.4f&&dp<fd){ fear=1000; fd=dp; } }
	if(fear>=0&&!p->inside){ float fx=fear==1000?w.x:w.pt[fear].x,fy=fear==1000?w.y:w.pt[fear].y,a=atan2f(p->y-fy,p->x-fx); for(int k=0;k<8;k++){ float b=a+((k&1)?-1:1)*((k+1)/2)*.5f,X=p->x+cosf(b)*7,Y=p->y+sinf(b)*7; if(walk_ok(X,Y)&&nav_los(p->x,p->y,X,Y)){ goal(p,X,Y); p->foe=-1; p->tgt=-1; return; } } }
	if(best>=0){ p->foe=best; float X=best==1000?w.x:w.pt[best].x,Y=best==1000?w.y:w.pt[best].y; goal(p,X,Y); p->tgt=-1; p->think=.5f; return; } p->foe=-1;
	if(p->np>p->ip) return; if(p->wait>0) return;
	switch(p->type){
	case PT_CARAVAN: int own=life_next(i); if(own>=0){ if(!p->inside||rnd()<.6f) goplace(p,own); break; } if(p->inside&&rnd()<.4f){ for(int k=0;k<8;k++){ int t=randplace(1,-1); if(t>=0&&t!=p->tgt&&!fhostile(p->fac,w.pl[t].fac)&&(w.pl[t].fac==p->fac||rnd()<.5f)){ goplace(p,t); break; } } } else if(!p->inside){ int t=nearplace(p->x,p->y,1,p->fac,NULL); if(t<0) p->on=0; else goplace(p,t); } break;
	case PT_FARMER: { int par=PLACE0[p->home].parent; int t=p->ft>0?p->home:nearplace(PLACE0[p->home].x,PLACE0[p->home].y,1,-1,NULL); (void)par; goplace(p,t); break; }
	case PT_BANDIT: { float x,y; for(int k=0;k<6;k++){ x=p->x+rndr(-13,13); y=p->y+rndr(-13,13); if(p->quest){ x=p->x+rndr(-5,5); y=p->y+rndr(-5,5); } if(walk_ok(x,y)&&nav_los(p->x,p->y,x,y)){ goal(p,x,y); break; } } p->wait=rndr(0,4); break; }
	case PT_LORD: { int l=p->lord,n=stcount(p->st,p->ns),id=lordideal(l),f=p->fac; if(p->follow>=0) p->follow=-1;
		if(n<id*.45f){ int t=nearplace(p->x,p->y,3,f,NULL); if(p->inside&&p->tgt>=0&&PLACE0[p->tgt].kind<2){ p->wait=6; break; } goplace(p,t); break; }
		if(w.ftgt[f]>=0&&n>id*.6f&&(l%21)%3!=1){ int t=w.ftgt[f]; if(hypotf(PLACE0[t].x-p->x,PLACE0[t].y-p->y)<3){ p->inside=0; p->wait=2; break; } goplace(p,t); break; }
		int en=0; for(int k=0;k<6;k++) en+=w.war[f][k]; if(en&&rnd()<(lf.ltrait[l]==3||lf.ltrait[l]==5?.32f:lf.ltrait[l]==4?.05f:.2f)&&n>id*.6f){ int bestv=-1; float b=70; for(int v=0;v<NPLACE;v++) if(PLACE0[v].kind==2&&fhostile(f,w.pl[v].fac)&&!w.pl[v].burnt){ float d=hypotf(PLACE0[v].x-p->x,PLACE0[v].y-p->y)+rnd()*30; if(d<b){ b=d; bestv=v; } } if(bestv>=0){ goplace(p,bestv); break; } }
		int t=-1; if(rnd()<.35f) for(int v=0;v<NPLACE;v++) if(w.pl[v].lord==l&&v!=p->tgt&&(t<0||rnd()<.4f)) t=v; if(t<0) for(int k=0;k<6;k++){ int v=randplace(7,f); if(v>=0&&(t<0||hypotf(PLACE0[v].x-p->x,PLACE0[v].y-p->y)<hypotf(PLACE0[t].x-p->x,PLACE0[t].y-p->y))) t=v; } goplace(p,t); break; }
	default: break; } }

static void arrive(int i,Party*p){ p->np=p->ip=0; int t=p->tgt; if(t<0) return; PlaceS*c=&w.pl[t]; int k=PLACE0[t].kind;
	if(p->type==PT_CARAVAN){ life_arrive(i,t); p->inside=1; p->wait=rndr(8,22); c->tax+=k==0?12:0; if(rnd()<.3f&&c->prosp<95) c->prosp++; for(int g=0;g<NG;g++) if(rnd()<.3f) c->stock[g]=clampi(c->stock[g]+1+rand()%3,0,40); }
	else if(p->type==PT_FARMER){ if(p->ft>0){ p->on=0; if(c->prosp<95) c->prosp++; } else { p->ft=1; p->inside=1; p->wait=rndr(5,9); c->tax+=6; } }
	else if(p->type==PT_LORD){ if(fhostile(p->fac,c->fac)){ if(k==2&&!c->burnt){ p->wait=9; c->raid=9; p->inside=0; p->follow=t; if(w.pl[t].lord==PLORD||c->fac==w.pfac) wlog("%s plündert %s!",lname(p->lord),PLACE0[t].name); } else p->wait=2; } else { p->inside=k<2; p->wait=rndr(6,24); p->home=t; } }
	else if(p->type==PT_QCARA){ for(int q=0;q<MAXQ;q++) if(w.q[q].on&&w.q[q].party==i){ w.q[q].ready=1; w.q[q].party=-1; wlog("Die Karawane ist sicher angekommen!"); } p->on=0; } }

static void fightstep(int i,Party*a){ Party*b=&w.pt[a->fight]; if(!b->on||b->fight!=i){ a->fight=-1; return; } if(a->fight<i) return; float pa=ppower(a),pb=ppower(b),r=pa/(pb+.01f); float k=.11f*rndr(.6f,1.5f); stloss(a->st,&a->ns,clampf(k/r,.01f,.6f)); stloss(b->st,&b->ns,clampf(k*r,.01f,.6f)); int na=stcount(a->st,a->ns),nb=stcount(b->st,b->ns); if(na<3||nb<3||ppower(a)<pb*.12f||ppower(b)<pa*.12f){ Party*W_=nb<3||ppower(b)<ppower(a)?a:b,*L=W_==a?b:a; bool near=hypotf(L->x-w.x,L->y-w.y)<30; if(L->type==PT_LORD) wlog("%s wurde von %s besiegt",lname(L->lord),W_->type==PT_LORD?lname(W_->lord):"Banditen"); else if(near&&L->type==PT_CARAVAN) wlog("Eine Karawane wurde ausgeraubt!"); W_->fight=-1; W_->think=0; W_->foe=-1; lorddown(L,0); } }

static void hourly(void){
	for(int i=0;i<MAXPT;i++) if(w.pt[i].on&&w.pt[i].fight>=0) fightstep(i,&w.pt[i]);
	/* sieges led by the kingdoms */
	for(int f=0;f<7;f++) if(w.ftgt[f]>=0){ int t=w.ftgt[f]; PlaceS*c=&w.pl[t]; if(!fhostile(f,c->fac)){ w.ftgt[f]=-1; continue; } float pw=0; int n=0; for(int i=0;i<MAXPT;i++) if(w.pt[i].on&&w.pt[i].type==PT_LORD&&w.pt[i].fac==f&&!w.pt[i].inside&&hypotf(w.pt[i].x-PLACE0[t].x,w.pt[i].y-PLACE0[t].y)<3.5f){ pw+=ppower(&w.pt[i]); n++; }
		float g=stpower(c->st,c->ns)*(1.5f+lf.pp[t].fort*.3f); if(n>=2&&pw>g*.7f){ if(c->siegef!=f){ c->siegef=f; c->siege=0; if(c->lord==PLORD||c->fac==w.pfac||w.pfac==f) wlog("%s belagert %s!",FN[f],PLACE0[t].name); } c->siege+=1; if(c->siege>30&&pw>g&&rnd()<.12f){ float r=pw/(g+.1f); for(int i=0;i<MAXPT;i++) if(w.pt[i].on&&w.pt[i].type==PT_LORD&&w.pt[i].fac==f&&hypotf(w.pt[i].x-PLACE0[t].x,w.pt[i].y-PLACE0[t].y)<3.5f) stloss(w.pt[i].st,&w.pt[i].ns,clampf(.4f/r,.05f,.6f)); if(rnd()<r*.55f){ int nl=newowner(f); c->ns=0; for(int k=0;k<22;k++) stadd(c->st,&c->ns,NST,randid(nl==PLORD?PLACE0[t].fac:nl/21),1); placetake(t,f,nl); } else { stloss(c->st,&c->ns,.3f); c->siege=0; } } }
		else if(c->siegef==f){ c->siege-=2; if(c->siege<=0) c->siegef=-1; } if(w.time>w.ftime[f]){ w.ftgt[f]=-1; if(c->siegef==f){ c->siegef=-1; c->siege=0; } } }
	for(int i=0;i<NPLACE;i++){ PlaceS*c=&w.pl[i]; if(c->raid>0){ c->raid-=1; if(c->raid<=0){ c->raid=0; bool any=false; for(int k=0;k<MAXPT;k++) if(w.pt[k].on&&w.pt[k].type==PT_LORD&&w.pt[k].follow==i&&hypotf(w.pt[k].x-PLACE0[i].x,w.pt[k].y-PLACE0[i].y)<2.5f) any=true; if(any&&(c->impr&4)&&rnd()<.6f){ if(c->lord==PLORD) wlog("Der Wachturm von %s hat die Plünderer vertrieben",PLACE0[i].name); } else if(any){ c->burnt=12; c->prosp=c->prosp*2/3; c->tax=0; c->vol=0; if(c->lord==PLORD||c->fac==w.pfac) wlog("%s wurde niedergebrannt!",PLACE0[i].name); } } } if(c->buildt>0&&w.time>=c->buildt){ c->impr|=c->build; c->buildt=0; c->build=0; wlog("Der Bau in %s ist fertig",PLACE0[i].name); } } }

static void stockday(int i){ PlaceS*c=&w.pl[i]; int k=PLACE0[i].kind,cl=PLACE0[i].clim; if(k==1) return; for(int g=0;g<NG;g++){ int h=(i*31+g*17)%23; int eq=k==0?70+h*4:60+h*2; if((g==16&&cl==1)||(g==18&&cl==2)||(g==9&&cl==2)||(g==14&&cl==0&&(i&1))||(g==12&&cl==3)||(g==3&&(i%3==0))) eq=eq*6/10; if((g==16&&cl==2)||(g==18&&cl==1)||(g==0&&cl==2)) eq=eq*14/10; eq*=life_price(i,g); if(!c->stock[g]) eq+=25; if(eq>230) eq=230; int d=eq-c->price[g]; c->price[g]+=d/6+(d>0)-(d<0); bool has=k==0||g==19||(GD[g].food&&(h&1||g==0))||(g>=7&&h<4); int mx=!has?0:k==0?(GD[g].food?14:GD[g].price>400?4:8):g==19?6:GD[g].food?6:3; if(c->burnt) mx=0; if(c->stock[g]<mx&&rnd()<.5f) c->stock[g]++; if(c->stock[g]>mx&&rnd()<.4f) c->stock[g]--; } }
static void heroes_move(void){ for(int h=0;h<8;h++) if(!w.herowith[h]) w.heroat[h]=randplace(1,-1); }
static int npt(int type){ int n=0; for(int i=0;i<MAXPT;i++) n+=w.pt[i].on&&w.pt[i].type==type; return n; }
static void qfail(int q,const char*why);
/* 1 to 5 volunteers wait in a village, friends of the village find more of them; an empty village is a rare exception */
static void volunteers(PlaceS*c){ int m=clampi(1+c->rel/20+((c->impr&2)?2:0),1,4); c->vol=rnd()<.03f?0:m+rand()%(6-m); c->volt=c->vol?2+rand()%3:1; }
/* pay day: once a week everything is settled in one bill, and nothing else takes money while travelling */
static struct { bool on; int men,own,garr,tax,merc,prop,sum,miss,mor; } bill; static void bill_show(void);
static int payin(void){ return day()%7?7-day()%7:7; } /* days until the next pay day */
static void payday(void){ int all=wages(),inc=bill.tax+bill.merc+bill.prop; bill.own=ownwages(); bill.garr=all-bill.own; bill.men=pcount(); bill.sum=inc-all; bill.miss=bill.mor=0; w.gold+=bill.sum; if(w.gold<0){ bill.miss=-w.gold; w.gold=0; bill.mor=all?5+15*(bill.miss<all?bill.miss:all)/all:0; w.morale=fmaxf(0,w.morale-bill.mor); } bill.on=all||inc; if(bill.on){ wlog("Zahltag: Sold %d, Einnahmen %d",all,inc); snd_play(S_COIN,.8f,0); bill_show(); } }
static void daily(void){
	int d=day(); for(int i=0;i<NPLACE;i++){ PlaceS*c=&w.pl[i]; int k=PLACE0[i].kind; stockday(i); if(c->burnt){ c->burnt--; continue; } if(k==2){ if(c->infest){ if(c->prosp>10&&rnd()<.3f) c->prosp--; if(rnd()<.03f) c->infest=0; } else if(rnd()<.0025f&&c->lord!=PLORD&&!(c->impr&4)&&day()>3) c->infest=10+rand()%10; if(c->volt) c->volt--; if(!c->volt) volunteers(c); c->tax+=c->prosp*(c->impr&1?12:10)/22; if(rnd()<.10f&&npt(PT_FARMER)<14&&!c->infest){ int p=pnew(PT_FARMER,c->fac,PLACE0[i].x,PLACE0[i].y); if(p>=0){ w.pt[p].home=i; nearwalk(&w.pt[p].x,&w.pt[p].y); stadd(w.pt[p].st,&w.pt[p].ns,NST,56,5+rand()%6); } } }
		else { int want=k==0?85:48; if(c->lord!=PLORD&&stcount(c->st,c->ns)<want&&c->siegef<0) for(int z=0;z<2;z++) stadd(c->st,&c->ns,NST,randid(c->fac<6?c->fac:PLACE0[i].fac),1); c->tax+=k==0?c->prosp*10/11+20:18; if(k==0&&d%5==i%5){ c->merc=59+rand()%3; c->mercn=rnd()<.7f?2+rand()%6:0; if(rnd()<.05f)c->merc=63; c->tourn=rnd()<.28f; } } if(k<2&&c->lord>=0&&c->lord<NLORD&&w.ld[c->lord].fac!=c->fac&&c->fac<7) c->lord=newowner(c->fac); }
	for(int i=0;i<MAXPT;i++) if(w.pt[i].on&&w.pt[i].type==PT_LORD){ Party*p=&w.pt[i]; int n=stcount(p->st,p->ns),id=lordideal(p->lord); if(n<id) for(int k=0;k<(p->inside?5:1);k++) stadd(p->st,&p->ns,NST,randid(p->lord/21),1); if(n>0&&rnd()<.4f){ int k=rand()%p->ns; int u=up1(p->st[k].id,rand()%2); if(u>=0){ int m=p->st[k].n>3?2:1; if(stadd(p->st,&p->ns,NST,u,m)) sttake(p->st,&p->ns,k,m); } } }
	for(int l=0;l<NLORD;l++) if(l%21<11&&w.ld[l].party<0&&!w.ld[l].captive&&w.time>w.ld[l].back) lordspawn(l);
	for(int k=0;k<7;k++) if(npt(PT_BANDIT)<36) bandspawn(rnd()<.45f?0:1+rand()%7);
	if(npt(PT_CARAVAN)<16){ int t=randplace(1,-1); int p=pnew(PT_CARAVAN,w.pl[t].fac<6?w.pl[t].fac:PLACE0[t].fac,PLACE0[t].x,PLACE0[t].y); if(p>=0){ nearwalk(&w.pt[p].x,&w.pt[p].y); w.pt[p].inside=1; w.pt[p].tgt=t; w.pt[p].wait=rndr(1,12); stadd(w.pt[p].st,&w.pt[p].ns,NST,57,10+rand()%16); } }
	/* politics */
	for(int a=0;a<6;a++) for(int b=a+1;b<6;b++){ int wars=0; for(int k=0;k<6;k++) wars+=w.war[a][k]+w.war[b][k]; float t=w.time-w.peace[a][b]; if(w.war[a][b]){ if(t>24*16&&rnd()<.035f*(wars>3?2:1)) setwar(a,b,false); } else if(t>24*14&&wars<4&&rnd()<(wars==0?.05f:.014f)) setwar(a,b,true); }
	for(int f=0;f<6;f++) if(w.ftgt[f]<0&&rnd()<.22f){ int en=0; for(int k=0;k<7;k++) en+=w.war[f][k]; if(en){ int b=-1; float bd=1e9f; for(int i=0;i<NPLACE;i++) if(PLACE0[i].kind<2&&fhostile(f,w.pl[i].fac)){ float x; nearplace(PLACE0[i].x,PLACE0[i].y,3,f,&x); x+=rnd()*25+stcount(w.pl[i].st,w.pl[i].ns)*.25f; if(x<bd){ bd=x; b=i; } } if(b>=0&&bd<110){ w.ftgt[f]=b; w.ftime[f]=w.time+24*7; if(w.pfac==f) wlog("Der Feldzug von %s zielt auf %s",FN[f],PLACE0[b].name); } } }
	/* the player's own party */
	int n=pcount()+1; w.food-=n*.5f; while(w.food<0){ int b=-1; for(int k=0;k<7;k++) if(w.good[k]&&(b<0||w.good[k]>w.good[b])) b=k; /* the biggest stock first, so that the table stays varied */ if(b<0){ w.food=0; wlog("Euer Trupp hungert!"); w.morale-=8; break; } w.good[b]--; w.food+=40; } if(n>1&&foodd()<4&&foodd()>=0){ int fd=(int)foodd(); if(fd>0) wlog("Das Essen reicht nur noch für %d %s",fd,fd==1?"Tag":"Tage"); else if(w.food>0) wlog("Das Essen geht heute zu Ende!"); }
	float mt=moralet(); w.morale+=clampf(mt-w.morale,-4,4); w.morale=clampf(w.morale,0,99); if(w.morale<28&&w.ns&&rnd()<.6f){ int k=rand()%w.ns; if(w.st[k].id<T_HERO){ wlog("%s ist desertiert",TT[w.st[k].id].t.name); sttake(w.st,&w.ns,k,1); } }
	float heal=.12f+skill(SK_WOUND)*.06f+(restt>0?.2f:0); for(int i=0;i<w.ns;i++) if(w.st[i].w){ int h=1+w.st[i].w*heal; w.st[i].w=h>=w.st[i].w?0:w.st[i].w-h; } w.hp=fminf(100,w.hp+18+skill(SK_WOUND)*5);
	int tr=skill(SK_TRAIN); if(tr) for(int i=0;i<w.ns;i++) if(w.st[i].id<T_HERO&&TT[w.st[i].id].lvl<w.lvl+8) w.st[i].xp=clampi(w.st[i].xp+w.st[i].n*(2+tr*3),0,60000);
	if(d%7==0){ memset(&bill,0,sizeof bill); heroes_move(); int inc=0; for(int i=0;i<NPLACE;i++) if(w.pl[i].lord==PLORD){ inc+=w.pl[i].tax; w.pl[i].tax=0; } else if(w.pl[i].tax>2000) w.pl[i].tax=2000; bill.tax=inc; bill.merc=w.merc?80+(int)(mypower()*3):0; } else if(d%7==6&&wages()>0){ if(wages()>w.gold) wlog("Morgen ist Zahltag: %d Denar Sold, Ihr habt nur %d!",wages(),w.gold); else wlog("Morgen ist Zahltag: %d Denar Sold",wages()); }
	if(w.merc&&w.time>w.mercend){ w.merc=0; w.pfac=FAC_NONE; wlog("Euer Söldnervertrag ist abgelaufen"); }
	if(d%3==0) for(int l=0;l<4;l++) if(w.plord[l]>=0&&rnd()<.3f){ gomenu=200+l; break; }
	if(w.renown>0&&d%4==0) w.renown-=w.renown>400; for(int q=0;q<MAXQ;q++) if(w.q[q].on&&w.time>w.q[q].due&&!w.q[q].ready) qfail(q,"Zeit abgelaufen"); life_daily(); if(d%7==0) payday(); }

/* advance the world; h in hours */
static float simt; /* up to this hour the world has been simulated */
static void simstep(float h){
	int h0=(int)w.time,d0=day(); w.time+=h; pbudget=1; static int rot; rot=(rot+1)%MAXPT;
	for(int z=0;z<MAXPT;z++){ int i=(z+rot)%MAXPT; Party*p=&w.pt[i]; if(!p->on) continue; if(!p->ns&&p->type!=PT_HERD){ lorddown(p,0); continue; } if(p->fight>=0) continue; if(p->wait>0) p->wait-=h; if(p->type==PT_LORD&&p->wait<=0&&p->follow>=0) p->follow=-1;
		if(p->type==PT_HERD){ float d=hypotf(w.x-p->x,w.y-p->y); if(d>1.1f&&d<9){ float s=partyspeed(p)*h*terrspeed(p->x,p->y); if(s>d-1) s=d-1; float X=p->x+(w.x-p->x)/d*s,Y=p->y+(w.y-p->y)/d*s; if(walk_ok(X,Y)){ p->x=X; p->y=Y; } else if(d<4){ p->x=w.x; p->y=w.y; } p->yaw=atan2f(-(w.x-p->x),w.y-p->y); } continue; }
		if(p->type==PT_QCARA){ if(hypotf(w.x-p->x,w.y-p->y)>7||p->np<=p->ip){ if(p->np<=p->ip&&p->tgt>=0) goplace(p,p->tgt); continue; } }
		p->think-=h; if(p->think<=0) think(i,p); if(!p->on||p->wait>0||p->ip>=p->np) continue;
		float s=partyspeed(p)*h*terrspeed(p->x,p->y)*(night()?.8f:1); while(s>0&&p->ip<p->np){ float X=p->path[p->ip][0]/50.f,Y=p->path[p->ip][1]/50.f,d=hypotf(X-p->x,Y-p->y); if(d>.02f) p->yaw=atan2f(-(X-p->x),Y-p->y); if(d<=s){ p->x=X; p->y=Y; s-=d; p->ip++; } else { p->x+=(X-p->x)/d*s; p->y+=(Y-p->y)/d*s; s=0; } } if(p->ip>=p->np) arrive(i,p);
		if(p->on&&p->foe>=0&&p->foe<1000){ Party*o=&w.pt[p->foe]; if(!o->on||o->inside||o->fight>=0) p->foe=-1; else if(hypotf(o->x-p->x,o->y-p->y)<.9f){ o->fight=i; p->fight=p->foe; p->foe=-1; p->np=o->np=0; } } }
	if((int)w.time!=h0) hourly(); if(day()!=d0) daily(); }
/* menus let hours pass by adding to the clock; the world catches up here, so that no pay day, meal or birthday is skipped */
static bool behind(void){ return w.time>simt+.02f&&w.time-simt<100; }
static void sim(float h){ if(behind()){ float T=w.time,t=simt; while(t<T-.01f){ float q=T-t; if(q>1) q=1; w.time=t; simstep(q); t=w.time; } } if(h>0) simstep(h); simt=w.time; }

/* ------------------------------------------------ new game, save */
static void world_new(int back,int town){
	char nm[20]; memcpy(nm,w.name,20); memset(&w,0,sizeof w); rawprintf(w.name,20,"%s",nm[0]?nm:"Abenteurer"); w.magic=WMAGIC; memset(&lf,0,sizeof lf); life_names(); w.time=8; w.pfac=FAC_NONE; w.lvl=1; w.gold=8+rand()%10; w.hp=100; w.morale=50; w.food=25; w.shield=-1; w.horse=-1; w.wpn2=-1; w.wpn=7; for(int i=0;i<4;i++){ w.attr[i]=5; w.plord[i]=-1; } w.ap=4; w.sp=2;
	/* nobody starts with more than rags and a club: the past only shapes attributes and skills */
	w.wpn=7; w.armor=0; switch(back){ case 0: w.attr[3]+=2; w.attr[0]++; w.sk[SK_LEAD]=1; w.sk[SK_RIDE]=1; w.renown=5; break; case 1: w.attr[2]+=2; w.attr[3]++; w.sk[SK_TRADE]=2; w.sk[SK_PATH]=1; w.gold+=20; break; case 2: w.attr[0]+=2; w.attr[1]++; w.sk[SK_IRON]=1; w.sk[SK_STRIKE]=1; w.sk[SK_TRAIN]=1; break; case 3: w.attr[1]+=2; w.attr[2]++; w.sk[SK_BOW]=1; w.sk[SK_ATHL]=1; w.sk[SK_SPOT]=1; break; case 4: w.attr[1]+=2; w.attr[0]++; w.sk[SK_RIDE]=2; w.sk[SK_BOW]=1; break; default: w.attr[1]+=2; w.attr[2]++; w.sk[SK_LOOT]=2; w.sk[SK_ATHL]=1; w.honor=-5; } w.ap=2; w.sp=1;
	w.good[1]=1; for(int i=0;i<7;i++) w.ftgt[i]=-1;
	for(int i=0;i<NPLACE;i++){ PlaceS*c=&w.pl[i]; const Place0*o=&PLACE0[i]; c->fac=o->fac; c->siegef=-1; c->lord=-1; c->prosp=30+(i*37)%45; c->merc=59+i%3; c->mercn=o->kind==0?rand()%7:0; c->tourn=o->kind==0&&rnd()<.3f; if(o->lord!=255) c->lord=o->fac*21+o->lord; if(o->kind==2) volunteers(c); else { int n=o->kind==0?85:48; for(int k=0;k<n;k++) stadd(c->st,&c->ns,NST,randid(o->fac),1); } for(int g=0;g<NG;g++) c->price[g]=100; for(int k=0;k<14;k++) stockday(i); }
	{ int nx[6]={0}; for(int i=0;i<NPLACE;i++) if(PLACE0[i].kind==1&&w.pl[i].lord<0){ int f=PLACE0[i].fac; w.pl[i].lord=f*21+1+(nx[f]++%10); } for(int i=0;i<NPLACE;i++) if(PLACE0[i].kind==2) w.pl[i].lord=rnd()<.5f?w.pl[PLACE0[i].parent].lord:PLACE0[i].fac*21+rand()%11; }
	static const u8 W0[3][2]={{0,3},{1,2},{4,5}}; for(int i=0;i<3;i++) w.war[W0[i][0]][W0[i][1]]=w.war[W0[i][1]][W0[i][0]]=1; for(int a=0;a<7;a++) for(int b=0;b<7;b++) w.peace[a][b]=-rnd()*200;
	for(int l=0;l<NLORD;l++){ w.ld[l].fac=l/21; w.ld[l].party=-1; if(l%21<11) lordspawn(l); }
	w.x=PLACE0[town].x; w.y=PLACE0[town].y-2.2f; nearwalk(&w.x,&w.y); for(int k=0;k<60&&npt(PT_BANDIT)<30;k++) bandspawn(k&1?0:1+rand()%7); heroes_move(); for(int k=0;k<14;k++){ int t=randplace(1,-1); int p=pnew(PT_CARAVAN,PLACE0[t].fac,PLACE0[t].x,PLACE0[t].y); if(p>=0){ nearwalk(&w.pt[p].x,&w.pt[p].y); w.pt[p].inside=1; w.pt[p].tgt=t; w.pt[p].wait=rndr(0,10); stadd(w.pt[p].st,&w.pt[p].ns,NST,57,10+rand()%16); } }
	/* one easy looter band next to the start */
	{ float x=w.x+7,y=w.y-5; nearwalk(&x,&y); int p=pnew(PT_BANDIT,FAC_BANDIT,x,y); if(p>=0) stadd(w.pt[p].st,&w.pt[p].ns,NST,48,3); } life_new(); wok=true; simt=w.time; }
static const char*WSAV=GAME_DIR "/world.sav",*WTMP=GAME_DIR "/world.tmp";
static bool world_save(void){ if(!wok) return false; mkdir("sdmc:/3ds",0777); mkdir(GAME_DIR,0777); FILE*f=fopen(WTMP,"wb"); if(!f) return false; bool ok=fwrite(&w,sizeof w,1,f)==1; ok&=fwrite(&lf,sizeof lf,1,f)==1; ok&=fclose(f)==0; if(ok){ remove(WSAV); ok=rename(WTMP,WSAV)==0; } return ok; }
static void heroes_fix(void){ for(int h=0;h<8;h++) if(w.herowith[h]){ bool ok=false; for(int i=0;i<w.ns;i++) ok|=w.st[i].id==T_HERO+h; if(!ok){ w.herowith[h]=0; w.heroat[h]=randplace(1,-1); } } }
static bool world_load(void){ FILE*f=fopen(WSAV,"rb"); if(!f) f=fopen(WTMP,"rb"); if(!f) return false; bool ok=fread(&w,sizeof w,1,f)==1&&w.magic==WMAGIC; if(ok){ memset(&lf,0,sizeof lf); size_t n=fread(&lf,1,sizeof lf,f); if(n!=sizeof lf||lf.magic!=LMAGIC){ memset(&lf,0,sizeof lf); life_names(); life_new(); } for(int i=0;i<6;i++) FN[i]=lf.fnm[i]; heroes_fix(); simt=w.time; bill.on=false; if(!lf.pad[255]){ lf.pad[255]=1; for(int i=0;i<NPLACE;i++) if(PLACE0[i].kind==2){ if(!w.pl[i].burnt&&(!w.pl[i].vol||w.pl[i].vol>5)) volunteers(&w.pl[i]); if(w.pl[i].volt>3) w.pl[i].volt=3; } } } fclose(f); wok=ok; return ok; }
static bool world_has(void){ FILE*f=fopen(WSAV,"rb"); if(!f) f=fopen(WTMP,"rb"); if(!f) return false; u32 m=0; fread(&m,4,1,f); fseek(f,0,SEEK_END); bool ok=m==WMAGIC&&ftell(f)>=(long)sizeof w; fclose(f); return ok; }
