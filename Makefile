# Relative paths only, so that the project can live in a folder with spaces. Needs devkitPro with libctru, citro3d and citro2d.
# The results have no game data. converter/build.bat puts them into Converter.exe, which adds the data and makes the finished files.
#   make        -> build/game.3dsx
#   make cia    -> build/game.cia (needs makerom from github.com/3DSGuy/Project_CTR: make cia MAKEROM=path/to/makerom)
DEVKITPRO ?= /opt/devkitpro
BIN   := $(DEVKITPRO)/devkitARM/bin/arm-none-eabi-
TOOLS := $(DEVKITPRO)/tools/bin
CTRU  := $(DEVKITPRO)/libctru
TITLE := WB3DS
ABOUT := Unofficial fan project, needs your own copy of the original
B     ?= build
OUT   ?= $(B)/game
SRC   ?= source
MAKEROM ?= makerom
ARCH  := -march=armv6k -mtune=mpcore -mfloat-abi=hard -mtp=soft
CFLAGS:= -g -Wall -Wno-unused-result -Wno-misleading-indentation -O2 -ffast-math -mword-relocations -ffunction-sections $(ARCH) -D__3DS__ -I$(CTRU)/include -I$(B) -I$(SRC) $(EXTRA)
OBJ   := $(B)/main.o $(B)/game.o $(B)/engine.o $(B)/audio.o $(B)/lang.o $(B)/world_shbin.o $(B)/skin_shbin.o $(B)/morph_shbin.o $(if $(findstring UBS,$(EXTRA)),$(B)/ubsan.o)
all: $(OUT).3dsx
$(B)/%.shbin: $(SRC)/%.v.pica
	@mkdir -p $(B)
	$(TOOLS)/picasso -o $@ $<
$(B)/%_shbin.s: $(B)/%.shbin
	cd $(B) && $(TOOLS)/bin2s -H $*_shbin.h $*.shbin > $*_shbin.s
$(B)/%_shbin.o: $(B)/%_shbin.s
	$(BIN)gcc $(ARCH) -c $< -o $@
$(B)/%.o: $(SRC)/%.c $(wildcard $(SRC)/*.h) $(B)/world_shbin.s $(B)/skin_shbin.s $(B)/morph_shbin.s
	$(BIN)gcc $(CFLAGS) -c $< -o $@
$(B)/game.elf: $(OBJ)
	$(BIN)gcc -specs=3dsx.specs -g $(ARCH) $(OBJ) -L$(CTRU)/lib -lcitro2d -lcitro3d -lctru -lm -o $@
$(B)/game.smdh: homemenu/icon.png
	$(TOOLS)/smdhtool --create "$(TITLE)" "$(ABOUT)" "Unofficial fan project" homemenu/icon.png $@
$(OUT).3dsx: $(B)/game.elf $(B)/game.smdh
	$(TOOLS)/3dsxtool $(B)/game.elf $@ --smdh=$(B)/game.smdh
cia: $(OUT).cia
$(OUT).cia: $(B)/game.elf $(B)/game.smdh homemenu/game.rsf homemenu/banner.bnr
	$(BIN)strip $(B)/game.elf -o $(B)/game_cia.elf
	"$(MAKEROM)" -f cia -o $@ -elf $(B)/game_cia.elf -rsf homemenu/game.rsf -icon $(B)/game.smdh -banner homemenu/banner.bnr -exefslogo -target t -ver 1040
clean:
	rm -f $(B)/*.o $(B)/*.s $(B)/*.h $(B)/*.shbin $(B)/*.elf $(B)/*.smdh
.PHONY: all cia clean
.SECONDARY:
