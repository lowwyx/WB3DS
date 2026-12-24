/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
/* Places, lords and map pictures. They are not part of this program: the converter reads them from the player's own copy
 * of the original and writes them to world.dat. */
#define NPLACE 180
typedef struct { char name[32]; float x,y,yaw; u8 kind,fac,icon,lord; u8 parent; u8 clim; u8 pad[2]; } Place0;
static Place0 PLACE0[NPLACE]; static char LORDN[6][21][28]; static float SPAWN[8][2];
enum {PI_PLAYER,PI_KNIGHT,PI_KHERGIT,PI_BANDIT,PI_PEASANT,PI_MULE,PI_COW,PI_FLAG,PI_TENT,PI_LAIR,PI_FOOT,NPIC};
static char ICONM[16][32],ICONT[16][32],PICT[NPIC][32]; static const char*PICM[NPIC]={"i_player","i_knight","i_khergit","i_bandit","i_peasant","i_mule","i_cow","i_flag","i_tent","i_lair","i_foot"};
static bool world0_load(void){
	FILE*f=fopen("romfs:/world.dat","rb"); if(!f) return false; char m[4]; int h[4]; bool ok=fread(m,4,1,f)==1&&!memcmp(m,"WDAT",4)&&fread(h,4,4,f)==4&&h[0]==1&&h[1]==NPLACE&&h[2]>0&&h[2]<=16&&h[3]==NPIC;
	ok=ok&&fread(ICONM,32,h[2],f)==(size_t)h[2]&&fread(ICONT,32,h[2],f)==(size_t)h[2]&&fread(PICT,32,NPIC,f)==NPIC&&fread(PLACE0,sizeof*PLACE0,NPLACE,f)==NPLACE&&fread(LORDN,28,126,f)==126&&fread(SPAWN,8,8,f)==8;
	int n=0; ok=ok&&fread(&n,4,1,f)==1&&n>=0&&n<2000; for(int i=0;ok&&i<n;i++){ char t[3][40]; ok=fread(t,40,3,f)==3; if(ok) for(int k=0;k<3;k++) t[k][39]=0; if(ok) tr_name(t[0],t[1],t[2]); }
	for(int i=0;ok&&i<NPLACE;i++){ Place0*p=&PLACE0[i]; p->name[31]=0; ok=p->kind<3&&p->fac<6&&p->icon<h[2]&&(p->kind<2||p->parent<NPLACE); }
	fclose(f); return ok; }
