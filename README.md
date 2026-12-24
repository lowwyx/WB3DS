# WB3DS

Hey! This is my attempt at getting a Warband-style game running on the **New 3DS**. You start with basically nothing, do odd jobs, get a few men together, trade, fight, and maybe end up with your own castle.

**It's a very early test build.** Stuff will be broken, unbalanced or just missing, and old saves might stop working in later versions. I'd really love to hear what you think: [bugs, ideas, what's boring, what to add](../../issues/new/choose), anything helps.

| | | |
|---|---|---|
| ![Battle](screenshots/battle.png) | ![Map](screenshots/map.png) | ![Harvest job](screenshots/work.png) |
| ![Night watch job](screenshots/nightwatch.png) | ![Inventory](screenshots/inventory.png) | ![Smith job](screenshots/smith.png) |

## You need

- a New 3DS / New 2DS XL with custom firmware (or the Azahar emulator). Old 3DS doesn't work.
- your own copy of Mount & Blade: Warband on a Windows PC, for example from Steam

## How to install

1. Download the zip from [Releases](../../releases) and unpack it.
2. Run `Converter.exe`, pick your Warband folder and where to save, press **Convert**.
3. You get two files and only need **one** of them:
   - `WB3DS.cia`: install it with FBI, then it's in your HOME Menu
   - `WB3DS.3dsx`: put it in the `3ds` folder on your SD card and start it from the Homebrew Launcher

![Converter](screenshots/converter.png)

Windows might warn you because the converter isn't signed. The code is all here if you want to check it. No sound on your 3DS? Then `dspfirm.cdc` is missing, run DSP1 once.

**Please don't share the finished files.** They contain data from your copy of Warband.

## Not in yet

The final war and a proper ending. Mods and other Warband versions aren't tested.

## Code

Everything is here, use it for whatever you like under the [GPL v3 or later](LICENSE). To build it: [devkitPro](https://devkitpro.org) with `3ds-dev` and [makerom](https://github.com/3DSGuy/Project_CTR), then `make`, `make cia` and `converter/build.bat`. Most texts in the code are German, the English ones are in `tools/lang/en.tsv`.

Uses [libctru](https://github.com/devkitPro/libctru), [citro3d](https://github.com/devkitPro/citro3d) and [citro2d](https://github.com/devkitPro/citro2d). The HOME Menu banner layout was learned from [pycgfx](https://github.com/skyfloogle/pycgfx).

---

*Unofficial fan project, not affiliated with TaleWorlds. No Warband files in here. The Warband art in the screenshots belongs to TaleWorlds Entertainment, and the GPL doesn't cover it.*
