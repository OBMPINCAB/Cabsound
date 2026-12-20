# VPX 10.9 migration plan (2026-12-01, waiting for the owner's OK)

## Goal
All tables run from `C:\VPinball 10.9` in the 10.9 one-folder-per-table layout, with their backglass, PuP pack, ROM,
AltSound, AltColor, NVRAM, scores, script and settings. DOF, Equalizer APO, CabSound and Popper work with it.

- **Copy, never move.** 10.8 stays complete and playable until the owner says it can go.
- Not a goal: upgrading table versions, changing sounds/levels, saving tables in 10.9 (10.8 may not open those).
- Failure even if it "works": lost scores, lost sidecar scripts, wrong SSF channels, LED strips dead.

## Approaches
| | What | Trade-off |
|---|---|---|
| A | Point 10.9 at the old folders | Fast, but not the new layout; 10.9 keeps writing into the 10.8 NVRAM |
| **B (recommended)** | **Copy into one folder per table, 10.9 plugins do the work** | ~66 GB (600 GB free); 10.8 untouched; per-table rollback |
| C | Move everything | No extra disk, no fallback |

## Facts (read from the install, the logs and the 10.9 source, rev 42ab9223b)
- Program: `C:\VPinball 10.9\VPinballX_BGFX64.exe`, 10.9.0.7132, BGFX editor build, all 18 plugins. Right build.
- Settings: `%APPDATA%\VPinballX\10.9` (used automatically). Backup: Desktop `VPX Backup 20261201-0829`.
- 104 tables: 92 in Popper, 12 not. 101 have .ini, 100 have a .vbs (some .vbs/.ini/.directb2s belong to no table).
- Found by script: ROM/NVRAM/AltSound/AltColor/PuP per table for 100 tables. Four have no .vbs (Tales of the Arabian
  Nights Williams, Elasticity_Test, Nudge Test, Screen Size): read the script inside the .vpx.
- **Real PuP packs: 20 tables.** The other matching folders in PUPVideos are empty stubs (phase 1 report); not copied.
- **Popper would fail:** its script passes `-EnableTrueFullScreen` / `-DisableTrueFullScreen`; 10.9 does not know them,
  shows "Invalid Parameter" and exits. `-play` is fine. `-minimized` still works (turns the pause menu off).
- **NVRAM shared today:** with no `pinmame\roms` next to the table, 10.9 uses the 10.8 VPinMAME folders, for writing too.
- **DOF:** 10.9 found no GlobalConfig, auto-configured the PinOne and never loaded the WEMOS strips. It reads
  `%APPDATA%\VPinballX\10.9\directoutputconfig\GlobalConfig_B2SServer.xml`. The plugin is off now. libdof lists the
  WEMOS strip controller as supported; not tested here. Its directoutputconfig30.ini differs from C:\DirectOutput\Config.
- **SSF off:** 10.9 has `Sound3D = 0`; mode 5 is still SSF. Sound device opens shared WASAPI, 8 ch, 48 kHz.
- AltSound plugin outputs to the backglass channels: may cure the AltSound spread on all channels.
- 10.9 reads an old `VPReg.stg` in the table's `user` folder when `VPReg.ini` has no value.
- CabSound table keys use only the file name, and it matches `VPinballX*`: levels carry over if file names stay.
- CabSound reads menu keys from the 10.8 `[Player]` keys; 10.9 uses `Mapping.*` with SDL key numbers.
- PuP plugin replaces `PinUpPlayer.PinDisplay`. It does not replace `PUPDMDControl.DMD`.

## Target layout
Folder name = table file name, so .ini, .vbs, backglass and CabSound keys keep matching.
```
C:\VPinball 10.9\Tables\
  Monster Bash (Williams 1998) LW\
    Monster Bash (Williams 1998) LW.vpx / .vbs / .ini / .directb2s
    pinmame\roms\mb_106b.zip        pinmame\nvram\mb_106b.nv
    pinmame\cfg\mb_106b.cfg         pinmame\altcolor\mb_106b\   (Serum and VNI both look here)
    pinmame\altsound\mb_106b\       pupvideos\mb_106b\
    music\   user\VPReg.stg, *.txt  <name>.UltraDMD / FlexDMD folders
```
| From 10.8 | To | Note |
|---|---|---|
| `VPinMAME\roms` | `pinmame\roms` | ROM + parent/clone zips; may be a folder instead of a zip |
| `VPMAlias.txt` | `pinmame\alias.txt` | e.g. Mass Effect = afm_113b, StarCraft = startrp2; check format in the pilot |
| `nvram`, `cfg` | `pinmame\nvram`, `cfg` | NVRAM again right before each table's final switch |
| `altsound`, `altcolor` | `pinmame\...\<rom>` | same folder names |
| `PUPVideos\<pack>` | `pupvideos\<pack>` | only packs in use |
| `User\VPReg.stg`, options .txt | `user\` | scores of original tables; also the newer `Tables\user` files |
| `Music\<folder>` | `music\` | keep subfolder names |
| DMD asset folders | next to the .vpx | matched to scripts by name |
| `Tables\*.bak`, caches, logs, B2SServer, VPinMAME dlls | not copied | 10.8 only; B2S/PinMAME are plugins in 10.9 |
| 10.8 `scripts` | not copied | 10.9 has its own. Compare first: `VPMKeys.vbs` was edited 2026-11-22; `beav_butt.vbs` exists only in 10.8 |

## Phases (stop for the owner after each)
**0. Safety.** Desktop backup exists. Before phase 5 back up Popper's database again.

**1. Migration tool (TDD), changes nothing. DONE 2026-12-01** (757 tests; report: `docs/vpx-109-migration-report.md`; run `vpx-migrate.bat`). `tools\CabSound.VpxMigrate`, logic unit-tested, commands `plan | copy | verify`.
- `plan` writes one row per table: ROM, parents, alias, NVRAM, AltSound, AltColor, PuP, DMD folders, music, user files,
  size. Flags: not found, several candidates (Twilight Zone has 3 ROMs), backglass with no table, fixed paths in the
  script (Mass Effect), path too long for Windows, `PUPDMDControl`.
- `copy` refuses while VPX/Popper run, never writes outside `C:\VPinball 10.9\Tables`, never overwrites a newer file.
- `verify` compares hashes.
- Owner reviews the flagged rows.

**2. Global 10.9 settings** DONE 2026-12-01, not yet seen running (backup `App\backups\VPinballX-10.9.ini.*.bak`; VPX closed, `VPinballX.ini` backed up, byte-safe).
- `Sound3D = 5`; `TableFolders = C:\VPinball 10.9\Tables`; clear `SerumPath` (it points at the 10.8 altcolor).
- DOF: copy `C:\DirectOutput\Config\GlobalConfig_B2SServer.xml` into the 10.9 `directoutputconfig`. It already points at
  `C:\DirectOutput\Config`, so 10.8, Popper and 10.9 share one Cabinet.xml and one ini. Set `[Plugin.DOF] Enable = 1`.
- `HelloScript` (a sample plugin) off. Owner checks nudge and buttons in 10.9.

**3. Pilot: 6 tables** COPIED + verified 2026-12-01 (3448 files, 10.8 unchanged), not played yet, started directly in 10.9.
| Table | Proves |
|---|---|
| Monster Bash | ROM, NVRAM, AltSound, AltColor, backglass |
| Attack from Mars | plain ROM table, CabSound level carried over |
| Avengers | ROM + AltColor + a real PuP pack |
| America's Most Haunted | UltraDMD, music, VPReg scores |
| Batman 66 | original with a PuP pack and `PUPDMDControl` |
| Mass Effect | ROM alias, fixed path in script |

Check each: starts without errors in `vpinball.log`; backglass, DMD and PuP on the right screens; color; scores; nudge,
plunger, buttons; LED strips; SSF. Sound: Probe `listen` (front RL RR, rear SL SR, backbox L R) and the owner's ear;
CabSound level and on-screen menu. **Gate:** if PuP, DOF or SSF fails here, decide before copying the rest.

**4. CabSound** DONE 2026-12-01 (798 tests, published 11:33, owner: levels and menu work): table from 10.9's menu via its log, menu keys from 10.9, TableCheck `--tables` + own-folder layout. (TDD). No Equalizer APO change expected.
- Read menu keys and the conflict list from the 10.9 `Mapping.*` keys, else fall back to the 10.8 file.
- TableCheck: table folder and exe as settings, search subfolders, keep 10.8 working.
- Publish on the owner's OK; levels in CabSound.json stay.

**5. Popper** STARTED 2026-12-01: emulator "VPX 10.9" added, Attack from Mars moved (`tools\ps\popper-109.ps1` add-emulator / move / back / show; awaiting the owner's test). (backup first). Add a second emulator "VPX 10.9": games `C:\VPinball 10.9\Tables`, exe folder
`C:\VPinball 10.9`, same media folder, script without the FullScreen options, `VPXEXE=VPinballX_BGFX64.exe`.
Prove it with one pilot table (subfolder names, launch, exit, loading screen). Then switch each table after it passes.
Ghostbusters keeps its 10.8 emulator and its `VPinballX_GL32.exe` override (see My calls).

**6. Rest of the tables, batches of 10.** copy -> verify -> owner plays -> fresh NVRAM -> switch in Popper -> log.

**7. Clean up**, only after two weeks without problems and on the owner's OK: archive 10.8.

## Rollback
- One table: switch it back to the 10.8 emulator in Popper. Scores made in 10.9 stay in 10.9.
- Settings: `RESTORE.txt` in the Desktop backup. Everything: restore the Popper database.

## Open risks
- 10.9 is a beta. Keep build 7132 until the migration is done.
- PuP, B2S and DOF plugins are described as preliminary / not feature complete: some tables may stay on 10.8 for now.
- VPinMAME per-ROM registry settings (DIP, volume, DMD options): check in the pilot whether 10.9 uses them.
- **Color DMD: 19 tables have only `.pac` colors** (pin2dmd format). The 10.9 Serum and VNI plugins read cRZ/cROM/cROMc and pal/vni, not pac: expect no color there (pilot check: Monster Bash). Fix per table: a Serum or pal/vni file, or keep it on 10.8. Tables:
  Bram Stokers Dracula (Williams 1993) VPW 1.0; Fish Tales (Williams 1992) VPW 1.1; Indiana Jones The Pinball Adventure (Williams 1993) LW; Jurassic Park (Data East 1993) VPW 1.0; Metallica Premium Monsters (Stern 2013) VPW 2.0.2; Monster Bash (Williams 1998) LW; NBA Fastbreak (Bally 1997) LW; No Fear (Williams 1995) VPW v1.1.1; Red and Ted's Road Show (Williams 1994) VPW 1.5.4; Simpsons Pinball Party, The (Stern 2003) LW; TOTAN4k 1.5; Tales of the Arabian Nights (Williams 1996) LW; Teenage Mutant Ninja Turtles (Data East 1991) v1.2.3e; The Addams Family (Bally 1992) 2.4.41; The Walking Dead LE Premium (Stern 2014) night 1.1; Theatre of Magic (Bally 1995) LW; Transformers Pro (Stern 2011) v.2.4; Twilight Zone (Bally 1993) VPW Edition v1.0; World Cup Soccer (Bally 1994) VPW v1.2
- 10.9 physics, nudge and sound code are new: tables may feel or sound different.

## My calls (owner can change)
- 100 tables: all except Elasticity_Test, Nudge Test, Screen Size and Ghostbusters. The 9 others not in Popper are copied, not added to it.
- **Ghostbusters stays on 10.8:** its script needs VPinSPA (32-bit only, per its own notes); 10.9 here is 64-bit.
- Laser Cue: ROM `lsrcu_l2` is not in the roms folder (its NVRAM is); the owner must supply it. Not in Popper.
- Elvira: her PuP pack (3.7 GB) lies in `VPinMAME\roms\eatpm_l4`, and PUPVideos\eatpm_l4 is empty: so it does not play today. Not copied; owner decides.
- Scores: the few values 10.9 already saved in `Tables\user\VPReg.ini` are not copied; they would hide the real 10.8 scores.
- Mass Effect: its fixed AltSound path (C:Visual Pinball...) is not this PC's layout; leave it, test in the pilot.
- Test first with plugins on; the old COM programs stay installed.
- `The Matrix (Original 2026)` and `StarCraft ...test` backglasses match no table: ask in phase 1 (`spagb_100b2s` is Ghostbusters).

## Pilot results (2026-12-01)
- Attack from Mars: ROM, NVRAM in the new folder, Serum color, DOF (WEMOS on COM4), lights and sound OK (owner).
- CabSound menu: build 7132's `RawKeyboard` (on by default) kept the keys from CabSound's hook. `RawKeyboard = 0` fixed it
  (owner confirmed; backup `App\backups\VPinballX-10.9.ini.*-before-rawkeyboard.bak`). Keep it off.
- A table started from 10.9's own menu shows as "Visual Pinball" in CabSound: no per-table levels. Start with -Play/Popper,
  or teach CabSound (phase 4).
- Monster Bash: `.pac` not read, as expected. Its `old` pin2dmd.pal/.vni put in the 10.9 folder only; not seen yet.
- Pairs in `old` folders exist for: Fish Tales, Indiana Jones, Jurassic Park, Monster Bash, Simpsons, TOTAN (both), TMNT,
  Addams Family, Theatre of Magic, World Cup Soccer, Twilight Zone (tz_94h). Dracula: only drac_l1p.
- None: Metallica, Walking Dead, Transformers (single-palette pal only), NBA Fastbreak, No Fear, Red and Ted's (none usable).
- Avengers CRASHED by itself 1 s after start (owner; no dump or Windows record). Log: VNI output handed to UpscaleDMD, PuP just started, static prerender not finished. Cause unknown; single-switch test inis in `C:\VPinball 10.9\Tests`.
- **Avengers crash SOLVED (2026-12-01):** PupCapture\12341241234.bmp: the 10.9 PuP library (libpupdmd) reads the number
  with std::stoi, too big -> unhandled error, exit 0xC0000409. Moved to PupCapture-unreadable in the 10.9 copy only; ran
  45 s with everything on. Only such file in all packs. VpxMigrate skips these. VPX bug, worth reporting upstream.
- Monster Bash color works with the pal/vni pair (owner). Batman 66, America's Most Haunted, Mass Effect: work (owner).
- **Popper:** Attack from Mars launched and exited from Popper in 10.9 (owner + logs); all six pilot tables moved 2026-12-01.
- **10.9's own launcher (owner is trying it instead of Popper):** `vpx-migrate media` imports Popper media, playlists (tags) and
  title per table; six pilot tables done, looks good (owner). Portrait theme `C:\VPinball 10.9\Themes\Cabinet` on, looks good
  (owner; `ThemeFolders`/`Theme` in the 10.9 ini). Import media with every batch. Popper vs launcher: decide at the end.
  Wheel bar (2026-12-01, owner OK): `Themes\Cabinet\overlay-9x16.png` = dark band + outline like the stock overlay (still, not
  color-cycling); preview docs/vpx-109-wheelbar-preview.png. Remove the file to undo.
- Each batch: copy, verify, pal/vni pairs, media, 30 s run test, move in Popper.
- **View (owner, 2026-12-01):** Attack from Mars' POV for all tables: `vpx-migrate pov` (scales adjusted to each playfield's size;
  backups App\backups\ini-before-pov-*). Done for batch 1 and the pilot. Run with every batch, after verify.
- **Batch 1 (2026-12-01):** 10 copied, verified, media, view, 30 s run test (`tools\ps\run-109.ps1`): all run. 9 moved in Popper.
  AC-DC: script set ball IDs (10.9 refuses); fixed in the 10.9 copy only (remembers the IDs, IsBellBall), runs clean, moved. Bell not played yet.
  No color: Blizzard of Ozz, Borderlands, BTILC (originals, own DMD), Dracula (.pac only).
- **Avengers frame drops = PuP videos (measured 2026-12-01, test copy in `C:\VPinball 10.9\Tests\perf`, 120 fps target):**
  PuP off 119.8 everywhere. 1080p pack: 1 video 110, new video every second 97, 3 at once 65. Tesseract/flashers/Hulk alone: no cost.
  720p: 119.7 / 119 / 98. 540p: 119.7 / 118 / 97. Reflection 3 + SSR off: no help. D3D11 and Vulkan slower than D3D12 (idle 96 / 60).
  Owner: Avengers without PuP in 10.9, backglass instead: 10.9 pack deleted (identical original in 10.8), option Pup Pack = Off,
  VpxMigrate skips it (`noPup`); backglass and DMD seen on screen. 720p stays the option for other PuP tables if they drop frames.
- **Batch 2 (2026-12-01):** all 10 run and moved in Popper (26 tables in 10.9 now). Darkest Dungeon: PUPFolder in its .ini (PuP root is
  empty before the pack starts in 10.9) and option "Cooperative Mode" default 0 -> 1 (10.9 refuses a default outside the range).
  Charlie Brown: `VolumeDial` undefined (4 places, also in 10.8): not changed. Only Darkest Dungeon has such an option; GetRoot also
  in Blizzard of Ozz and BTILC (both run clean). run-109.ps1 now reports script errors as ERROR and survives a restarted log.
- **Batch 3 (2026-12-01):** all 10 copied, verified, run in 10.9 (no script errors). 9 moved in Popper (35 in 10.9 now, backup
  PUPDatabase.db.20261201-132021-911.bak); Guardians of the Galaxy has no Popper entry, so it is only in 10.9's launcher.
  Elvira without PuP. Fish Tales: older pal+vni from `altcolor\ft_l5\old`. Charlie Brown: `VolumeDial` -> `MechVol` (4x, 10.9 copy,
  .vbs backup in App\backups), script error gone; its sounds `fx_relay` / `fx_match` are not in the table. Futurama / Guardians
  "Playlist folder not found": folders empty in the 10.8 pack (or absent), not a copy fault. Guardians: `GOTG.UltraDMD` missing in 10.8 too.
- **Batch 4 (2026-12-01):** Hook, Ice Cold Beer, Indiana Jones, JAWS, John Wick, JP's Space Cadet, Jurassic Park, King Kong, Last Action
  Hero, Lethal Weapon 3: copied, verified, run in 10.9 (no script errors). 9 moved in Popper (44 in 10.9, backup
  PUPDatabase.db.20261201-135618-441.bak); John Wick has no Popper entry or media. Indiana Jones and Jurassic Park: older pal+vni from
  `altcolor\<rom>\old`. Laser Cue skipped (no ROM). Space Cadet "Playlist folder not found": no files in the 10.8 pack either.
- **Owner checks (2026-12-01):** AC-DC bell fixed, Avengers smooth.
- **Batch 5 (2026-12-01):** Lord of the Rings, Medieval Madness, Metallica, Mission Impossible, NBA Fastbreak, Nightmare Before
  Christmas, No Fear, No Good Gofers, Pinball Magic, Pirates (Siggis): copied, verified, run in 10.9 (no script errors). 8 moved in
  Popper (52 in 10.9, backup PUPDatabase.db.20261201-140507-751.bak); Mission Impossible and No Fear have no Popper entry.
  No color: Metallica, NBA Fastbreak, No Fear (only .pac).
- **Batch 6 (2026-12-01):** Radical, Red and Ted's, Ripley's, Rocky Legends, Rollercoaster Tycoon, RollerGames, Scared Stiff, Simpsons,
  South Park, Spider-Man VE: copied, verified, run in 10.9 (no script errors), all 10 moved in Popper (62 in 10.9, backup
  PUPDatabase.db.20261201-141322-478.bak). Simpsons: older pal+vni from `altcolor\simpprty\old`. Spider-Man: pal only. Red and Ted's: only .pac.
  Rocky Legends "Playlist folder not found": no files in the 10.8 pack either.
- **Batch 7 (2026-12-01):** Beachboys (missed in batch 1), Star Fox, Star Trek LE, TNG, Star Wars, Star Wars Trilogy, StarCraft, Stranger
  Things, Super Mario Bros, Swords of Fury: copied, verified, run in 10.9 (no script errors). 8 moved in Popper (70 in 10.9, backup
  PUPDatabase.db.20261201-142840-391.bak). Not in Popper: Beachboys, Star Wars Trilogy. StarCraft uses ROM alias `startrp2sc`: 10.9 looks up
  altcolor/altsound under the alias, so pin2dmd.pal/.vni copied to `altcolor\startrp2sc` (works). AltSound left off: the script mutes ROM sound.
  Only Mass Effect also uses an alias (own folders).
- **Batch 8 (2026-12-01):** Tales from the Crypt, Arabian Nights, Turtles, Terminator 2, Addams Family, Goonies, Matrix, Munsters, The
  Shadow, Walking Dead: copied, verified, run in 10.9 (no script errors), all 10 moved in Popper (80 in 10.9, backup
  PUPDatabase.db.20261201-143655-704.bak). Older pal+vni from `old` for Arabian Nights, Turtles, Addams. Walking Dead: no usable color.
- **Batch 9 (2026-12-01):** the last 13 (Theatre of Magic to X-Files): copied, verified, run in 10.9 (no script errors). 11 moved in Popper
  (91 in 10.9, backup PUPDatabase.db.20261201-144840-350.bak). TOTAN4k and X-Files have no Popper entry. Older pal+vni from `old`: Theatre of
  Magic, TOTAN4k, Twilight Zone (tz_94h), World Cup Soccer. Transformers: no usable color. Theatre of Magic keeps its own 10.8 view (playfield
  inside a 952 x 2594 frame; Attack from Mars' view in App\backups `*.afm-view-20261201.bak`).
- **All tables done (2026-12-01): 99 of 100 in 10.9.** Left: Laser Cue (ROM `lsrcu_l2` missing), Ghostbusters (stays 10.8). Not in Popper (8):
  Guardians, John Wick, Mission Impossible, No Fear, Beachboys, Star Wars Trilogy, TOTAN4k, X-Files. Next: owner's checks, then Popper or
  10.9's launcher, then two good weeks before 10.8 is retired.
- **Loading screen (2026-12-01):** `C:\VPinball 10.9\assets\vpinball-logo1-4.webp` replaced by the OBM logos (Chrome, Neon, Flat, Motion; 10.9
  picks one at random, seen live). Originals, OBM copies and RESTORE.txt: `App\backups\vpx109-loading-logos-20261201-145815`.
  A 10.9 update may bring the old logos back. The eight tables without a Popper entry: owner says not yet.
- **Loading screen, owner's choice (2026-12-01):** "Flat" (no. 3) only: in all four `vpinball-logo1-4.webp`, and its ball as the icon
  `vpinball.webp`. Originals (5 files) and copies in the same backup folder (`original`, `obm-flat`). The launcher shows no logo.
- **Cabinet buttons in 10.9 (2026-12-01):** recorded with the Probe (log in `probe-log.txt`): PinOne sends Start F9+j6, Credit F8+j7,
  Exit R+j8, Help H+j15, CabSound F4/F5/I/G/VolUp/VolDown (+j19/16/17/18/20/21), System Menu j22 only, tilt bob j9 only (Probe numbers
  are 1-based, 10.9's are 0-based). Added to 10.9's own keys: Start `| Key;66`, Credit1 `| Key;65`, ExitGame `| Key;21`, Tilt `| joy;8`,
  ShowRules `Key;11`, InGameUI `| joy;21`. 10.9 kept them after a test run. Backup:
  `App\backups\VPinballX-10.9.ini.20261201-160009.before-buttons.bak`. CabSound already takes 10.8's Start (F9) as a second menu-close
  key, so it needs no change. Open: owner test on the cabinet; analog nudge and plunger in 10.9's Input page; no launch button recorded.
- **Start in 10.9's launcher (2026-12-01):** owner launches with the launch button; Start there opened 10.9's menu (built in, no setting).
  CabSound now holds back 10.9's Start keys (1, F9) only while 10.9 runs without a table (`LauncherStartBlock`, 14 tests; 853 pass).
  Published 16:15 (backup `App\backups\CabSound.exe.20261201-161504.bak`). Owner test open.
- **Launcher flash (2026-12-01):** 10.9's launcher is a player too; each switch closes all windows (~0.5 s, desktop shows) and
  reopens them. Try 1: borderless instead of true fullscreen: `FullScreen`, `PlayfieldFullScreen`, `BackglassFullScreen`,
  `ScoreViewFullScreen` = 0 (sizes unchanged). Backup `App\backups\VPinballX-10.9.ini.20261201-162233.before-borderless.bak`.
  Owner tested: did not help; set back to 1 the same day. Next ideas: taskbar auto-hide; a CabSound cover screen during the switch.
- **Plunger, nudge, tilt (2026-12-01):** 10.9 had the PinOne plunger axis (514) mapped as position AND speed (PinOne has no speed
  sensor), analog nudge unmapped (`Mapping.Nudge0.AccX/AccY` empty), and the simulated plumb on next to the real tilt bob (j8).
  Owner: real tilt bob only. Set `SimulatedPlumb = 0`, cleared `Mapping.Plunger0.Velocity` (10.9 derives the speed).
  Backup `App\backups\VPinballX-10.9.ini.20261201-163317.before-plumb-plunger.bak`. Open: owner maps nudge in 10.9's Input page
  (PinOne X flipped / Y as acceleration, like 10.8: `LRAxis 1 flip`, `UDAxis 2`, gain 100), test with `docs\Nudge Test and Calibration.vpx`.
- **Boot (2026-12-01, owner):** 10.9's launcher replaces Popper at boot. Startup folder: `VPinball 10.9.lnk` (VPinballX_BGFX64.exe, no
  arguments = launcher, working folder `C:\VPinball 10.9`); Popper's shortcut moved to `App\backups\startup-popper-20261201-180101`
  (move it back and delete the 10.9 one to undo). CabSound and DOF still start. Open: owner reboot test.
