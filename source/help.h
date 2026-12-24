/* WB3DS, Copyright (C) 2026 WB3DS contributors
   SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE) */
/* what the player sees when the game data is missing (the console font has no umlauts) */
static void data_help(int e){
	static const char*const E[3]={"","The game data is missing.","The game data is damaged."},*const D[3]={"","Die Spieldaten fehlen.","Die Spieldaten sind beschaedigt."};
	PrintConsole a,b; consoleInit(GFX_TOP,&a); consoleInit(GFX_BOTTOM,&b);
	consoleSelect(&a); printf("\n " GAME_NAME "\n\n %s\n\n 1. Run Converter.exe on your PC. It needs your\n    own copy of Mount & Blade: Warband.\n 2. Use the finished WB3DS.cia or WB3DS.3dsx\n    that it makes. Your saves stay.\n\n\n Press START to leave.",E[e]);
	consoleSelect(&b); printf("\n %s\n\n 1. Starte Converter.exe am PC. Du\n    brauchst eine eigene Kopie von\n    Mount & Blade: Warband.\n 2. Nimm die fertige WB3DS.cia oder\n    WB3DS.3dsx, die er macht. Deine\n    Spielstaende bleiben.\n\n\n START: beenden",D[e]);
	while(aptMainLoop()){ hidScanInput(); if(hidKeysDown()&KEY_START) break; gfxFlushBuffers(); gfxSwapBuffers(); gspWaitForVBlank(); } gfxExit(); }
