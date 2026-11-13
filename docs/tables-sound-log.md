# Table sound log

One row per table, in the order of the scan of 2026-11-13 (worst first). Loop: `.claude/skills/table-sound-fix`.
Status: `todo`, `done <date>`, `skipped: reason`, `not scanned: reason`, `nothing to do`. Issues = scanner findings at that scan.

| Table | Issues | Status | Notes |
|---|---|---|---|
| Spider-Man Vault Edition 2.1 LW.vpx | 123 | done 2026-11-13 | mono 27 (backup `App\backups\Spider-Man Vault Edition 2.1 LW.vpx.20261113-125557.bak`) + new CabSound sidecar: 88 lines placed (flippers, slings, bumpers, plunger, spinner, motors, up-kickers at their object; all _Hit/_UnHit sounds at the ball), SolenoideFuori -> solenoid, SolenoideDentro off. Left: diverter (a wall), no knocker sound in table, unused Parete/Lane. Not yet heard on the cabinet; ROM smanve_101 |
| Elvira and the Party Monsters (Bally 1989) re-vamped 1.6 (lipebello Mod).vpx | 113 | done 2026-11-13 | mono 82 (backup `App\backups\Elvira and the Party Monsters (Bally 1989) re-vamped 1.6 (lipebello Mod).vpx.20261113-131322.bak`) + new CabSound sidecar: 25 lines placed (rollovers, kicker holes, coffin targets, ramp triggers at the ball; Boogie Men solenoid at boogie1, coffin reset at sw53); these now get the table's VolumeDial 0.8 like its other mech sounds. Left: GI relay, LUT click, unused 24-bit VUKEnter/VUKOut. Not yet heard on the cabinet; ROM eatpm_l4 |
| JAWS_50Th_Anniversary.vpx | 113 | skipped: has sidecar | stereo 57, unplaced 55, loud-roll 1; sidecar .vbs; sidecar has sound edits, not marked CabSound: pan/fade curve ^2 (was ^10), centre nudge pan (2026-11-12) |
| Red and Ted's Road Show (Williams 1994) VPW 1.5.4.vpx | 111 | done 2026-11-13 | mono 88 (backup `App\backups\Red and Ted's Road Show (Williams 1994) VPW 1.5.4.vpx.20261113-134054.bak`) + new CabSound sidecar: 23 lines (3 diverters, Ted and Red heads, bulldozer, Start City kickout, lock-up pin at sw52, 2 ramp switches at the ball; diverter close name typo fixed; missing solenoid -> SafeHouseKick); now with VolumeDial 0.8. Left: dead WireRampHitS. Not yet heard on the cabinet; ROM rs_l6 |
| StarCraft (Sega 1997) v1.2.1.vpx | 107 | done 2026-11-13 | 36 game effects/voices (SFX_*, FX_SpeciesTracker*) moved to the backbox with the new backglass command + mono 11 mechanical sounds (original backup `App\backups\StarCraft (Sega 1997) v1.2.1.vpx.20261113-135311.bak`; 135323 = between the two steps) + new CabSound sidecar: auto-launch at Plunger, autoplay launch-lane kick at the ball. Left: 9 sounds not in the table (GI click, drop-target/relay sounds, autoplay Plunger). Not yet heard on the cabinet; ROM startrp2 |
| Harry Potter (Original 2020) LW (nFozzy).vpx | 103 | done 2026-11-13 | mono 81 (backup `App\backups\Harry Potter (Original 2020) LW (nFozzy).vpx.20261113-135750.bak`) + new CabSound sidecar: 9 lines (live slings at sling1/sling2, knocker at Bumper1, cauldron motor at cauldron4, maze plastic roll at rightdivert / the ball). Left: dead RightSlingShot1/LeftSlingShot1/kickbacker subs, magnet IdolMotor, high-score UI clicks, 4 sounds not in table; 24-bit stereo Drain/monster2/Dragon_Roaring. Not yet heard on the cabinet |
| The Matrix (Original) 0.99.0.vpx | 97 | done 2026-11-13 | mono 14 (backup `App\backups\The Matrix (Original) 0.99.0.vpx.20261113-132540.bak`); sidecar not changed. Left: 83 callouts/effects not in the table (incl. magnet, fx_balldrop). Not yet heard on the cabinet; ROM Matrix |
| JPs Space Cadet (GE)V1-2.vpx | 96 | todo | stereo 15, unplaced 79, missing 2 |
| South Park (Sega 1999) Physics Sound Hybrid MOD_1.1.vpx | 96 | todo | stereo 67, unplaced 22, missing 7; ROM sprk_103 |
| Fireworks Mania.vpx | 91 | todo | stereo 17, stereo-other 8, unplaced 50, missing 16 |
| GameOfDog1.0.3-LoadedWeoponCabinet.vpx | 91 | todo | stereo 76, stereo-other 3, unplaced 5, missing 7 |
| Cirqus Voltaire (Bally 1997) VPW Mod v1.1.vpx | 90 | skipped: has sidecar | stereo 84, unplaced 3, loud-roll 3; ROM cv_20h; sidecar .vbs; already sound-updated: CabSound sidecar (2026-11-13) |
| Stranger Things (Original 2020) LW v3.06.vpx | 87 | todo | stereo 73, unplaced 7, missing 7; ROM STLE |
| Star Trek LE (Stern 2013) LW.vpx | 84 | todo | stereo 75, unplaced 5, missing 4; ROM st_161h |
| Shooting The Rapids Deluxe (Original 2026) Tombg.vpx | 78 | todo | stereo 43, stereo-other 1, unplaced 6, missing 28 |
| The Addams Family (Bally 1992) 2.4.41.vpx | 68 | todo | stereo 61, stereo-other 2, unplaced 5; ROM TAF_L7 |
| Gilligan's Island (Bally 1991) LW.vpx | 66 | todo | stereo 53, unplaced 6, missing 7; ROM gi_l9 |
| Star Wars (Data East 1992) LW.vpx | 65 | todo | stereo 59, unplaced 3, missing 3; ROM stwr_107 |
| Back To The Future - The Pinball (Data East 1990) v1.05.vpx | 63 | skipped: has sidecar | stereo 54, stereo-other 2, unplaced 5, missing 2; ROM bttf_a27; sidecar .vbs; already sound-updated: CabSound fixes in sidecar (2026-11-13) |
| The Shadow (Bally 1994) VPW Mod v1.0.vpx | 63 | todo | stereo 45, stereo-other 2, unplaced 3, missing 12, loud-roll 1; ROM ts_lx5 |
| Borderlands (Original 2026) Marty02_LW.vpx | 59 | todo | stereo 26, unplaced 31, missing 1, loud-roll 1 |
| Indiana Jones The Pinball Adventure (Williams 1993) LW.vpx | 59 | todo | stereo 52, unplaced 5, missing 2; ROM ij_l7 |
| Champion Pub (Williams 1998) v1.43.vpx | 58 | todo | stereo 24, unplaced 34; ROM cp_16 |
| King Kong Prototype (Data East 1990)_1.0.1.vpx | 58 | todo | stereo 16, unplaced 2, missing 40; ROM kiko_a10 |
| Teenage Mutant Ninja Turtles (Data East 1991) v1.2.3e.vpx | 57 | todo | stereo 52, stereo-other 3, unplaced 2; ROM tmnt_200 |
| Star Trek The Next Generation (Williams 1993) LW 2.0.vpx | 56 | todo | stereo 51, unplaced 2, missing 3; ROM sttng_l7 |
| Monster Bash (Williams 1998) LW.vpx | 55 | todo | stereo 50, unplaced 5; ROM mb_106b; changed before: backups 2026-11-12 |
| The Goonies Never Say Die (Original 2021) LW.vpx | 54 | todo | stereo 28, unplaced 21, missing 5 |
| Medieval Madness (Williams 1997) VPW v1.0.1.vpx | 48 | skipped: has sidecar | stereo 44, stereo-other 3, unplaced 1; ROM mm_10; sidecar .vbs; sidecar has sound edits, not marked CabSound: ball rolling + other changes, 352 lines (2026-11-12) |
| Time Machine (Data East 1988) v.2.3.1.vpx | 48 | todo | stereo 36, unplaced 9, missing 3; ROM tmac_a24 |
| John_Wick_Legend.vpx | 45 | todo | stereo 20, unplaced 24, loud-roll 1 |
| Beachboys.vpx | 44 | todo | stereo 16, unplaced 27, loud-roll 1 |
| BTILC_2026_Original_1.0.0.vpx | 43 | todo | stereo 27, unplaced 6, missing 10 |
| RollerGames (Williams 1990)_MrJ_2.0_DefinitiveEdition.vpx | 43 | todo | stereo 33, stereo-other 8, unplaced 2; ROM rollr_l2 |
| Star Wars Trilogy (Sega 1997) Physics Sound Hybrid MOD 1.2.vpx | 43 | todo | stereo 24, stereo-other 1, unplaced 17, missing 1; ROM swtril43 |
| Super_Mario_Brothers.vpx | 43 | todo | stereo 24, stereo-other 3, unplaced 16; ROM smb3 |
| Lethal Weapon 3 (Data East 1992) LW.vpx | 42 | todo | stereo 37, unplaced 5; ROM lw3_208 |
| TOTAN4k 1.5.vpx | 42 | skipped: has sidecar | stereo 39, unplaced 3; ROM totan_14; sidecar .vbs; sidecar has sound edits, not marked CabSound: AudioFade curve ^2 (was ^10) (2026-11-12) |
| White Water (Williams 1993) LW.vpx | 42 | todo | stereo 37, unplaced 5; ROM ww_lh6 |
| Harley Davidson (Sega 1999) LW Burger.vpx | 41 | todo | stereo 28, stereo-other 2, unplaced 6, missing 5; ROM harl_a30 |
| DarkestDungeon_3.06.vpx | 39 | done 2026-11-13 | mono 19 (backup `App\backups\DarkestDungeon_3.06.vpx.20261113-132505.bak`); existing sidecar edited (backup `App\backups\DarkestDungeon_3.06.vbs.20261113-132412.bak`): high-score knocker at Bumper2. Left: flipper preload (volume 0), heartbeat, PUP-pack callouts not in table, dead KnockerSolenoid; 24-bit stereo VUKEnter/VUKOut/ShooterLane not converted. Not yet heard on the cabinet |
| Mass Effect 1.7.vpx | 39 | todo | missing 39; ROM afm_113 |
| Pinball Magic (Capcom 1995) LW_burger.vpx | 38 | todo | stereo 33, missing 5; ROM pmv112 |
| Radical (Bally 1990) LW.vpx | 35 | todo | unplaced 35; ROM radcl_l1 |
| X-Files (Sega 1997) Ejse83 LED Mod (Siggis Mod Table).vpx | 35 | todo | stereo 22, unplaced 7, missing 6; ROM xfiles |
| AC-DC LUCI Premium VR (Stern 2013) v1.1.3 LW.vpx | 34 | skipped: has sidecar | stereo 33, unplaced 1; ROM acd_170h; sidecar .vbs; already sound-updated: CabSound fixes in sidecar (2026-11-13) |
| Bram Stokers Dracula (Williams 1993) VPW 1.0.vpx | 34 | todo | stereo 29, missing 5; ROM drac_l1 |
| Creature From The Black Lagoon (Bally 1992) LW.vpx | 33 | todo | stereo 27, unplaced 5, missing 1; ROM cftbl_l4 |
| Nightmare Before Christmas (2024) LW.vpx | 33 | todo | stereo 10, unplaced 3, missing 20 |
| The Walking Dead LE Premium (Stern 2014) night 1.1.vpx | 33 | skipped: has sidecar | stereo 32, unplaced 1; ROM twd_160h; sidecar .vbs; already sound-updated: CabSound SSF fixes in sidecar (2026-11-13) |
| Tron Legacy (Stern 2011) LW 2.1.vpx | 32 | todo | stereo 15, stereo-other 3, unplaced 9, missing 5; ROM trn_174h |
| Goldeneye (Sega 1996) LW.vpx | 30 | todo | stereo 20, unplaced 4, missing 6; ROM gldneye |
| Tales from the Crypt (Data East 1993) LW.vpx | 30 | skipped: has sidecar | stereo 20, unplaced 10; ROM tftc_400; sidecar .vbs; already sound-updated: CabSound fixes in sidecar (2026-11-13) |
| Attack from Mars (Bally 1995) LW 2.02.vpx | 28 | skipped: has sidecar | stereo 13, stereo-other 15; ROM afm_113b; sidecar .vbs; already sound-updated: CabSound fixes in sidecar (2026-11-13) |
| STAR FOX BATTLE FOR LYLAT v2.vpx | 28 | todo | stereo 21, unplaced 3, missing 4 |
| BLIZZARDOFOZZ_v1.0.3a.vpx | 27 | todo | stereo 22, unplaced 5 |
| Rollercoaster Tycoon (Stern 2002) VPW 2.4.vpx | 27 | todo | stereo 6, missing 21; ROM rctycn |
| World Cup Soccer (Bally 1994) VPW v1.2.vpx | 27 | todo | stereo 19, unplaced 8; ROM wcs_l2 |
| NBA Fastbreak (Bally 1997) LW.vpx | 26 | done 2026-11-13 | mono 10 (backup `App\backups\NBA Fastbreak (Bally 1997) LW.vpx.20261113-132516.bak`); existing sidecar edited (backup `App\backups\NBA Fastbreak (Bally 1997) LW.vbs.20261113-132412.bak`): 13 ball-event sounds at the ball (bumper 3, drain, 5 kicker holes, wire ramp, 3 ramp helpers), now with VolumeDial 0.8. Left: LUT clicks, old ball-ball collision code. Not yet heard on the cabinet; ROM nbaf_31 |
| Tom and Jerry (Original 2019) LW.vpx | 25 | todo | stereo 18, stereo-other 2, unplaced 4, missing 1; ROM tomjerry |
| Ice Cold Beer (Taito 1983) Six Pack mod.vpx | 24 | todo | stereo 17, unplaced 7 |
| Torpedo Alley (Data East 1988) Physics Sound Hybrid MOD 1.1.2.vpx | 23 | todo | stereo 17, unplaced 2, missing 4; ROM torp_e21 |
| Baywatch (Sega 1995) LW.vpx | 21 | todo | stereo 14, missing 7; ROM baywatch |
| No Fear (Williams 1995) VPW v1.1.1.vpx | 19 | todo | stereo 14, missing 5; ROM nf_23x |
| Pirates of the Caribbean Siggis Mod 1.0.vpx | 19 | todo | stereo 16, unplaced 3; ROM potc_600as |
| Twilight Zone (Bally 1993) VPW Edition v1.0.vpx | 19 | todo | stereo 18, unplaced 1; ROM tz_94ch |
| Crystal Palace Hotel (Original 2026) V1.1.vpx | 18 | todo | stereo 9, unplaced 9 |
| Nudge Test and Calibration.vpx | 18 | todo | no front/rear, stereo 2, unplaced 10, missing 5 |
| Starship Troopers (Sega 1997) VPW Mod v2.0.vpx | 18 | todo | stereo 11, unplaced 1, missing 6; ROM startrp2 |
| Terminator 2 (Williams 1991) LW.vpx | 18 | todo | stereo 18; ROM t2_l8 |
| Jurassic Park (Data East 1993) VPW 1.0.vpx | 17 | todo | stereo 16, unplaced 1; ROM jupk_600 |
| Scared Stiff (Bally 1996) VPW v1.1.vpx | 17 | todo | stereo 7, missing 10; ROM SS_15 |
| Swords of Fury (Williams 1988) LW.vpx | 17 | todo | stereo 13, missing 4; ROM swrds_l2 |
| Transformers Pro (Stern 2011) v.2.4.vpx | 16 | todo | stereo 13, missing 3; ROM tf_180 |
| World Poker Tour (Stern 2006) v.2.4.1.vpx | 16 | todo | stereo 16; ROM wpt_140a |
| Futurama (Original 2024) v1.2.2.vpx | 15 | todo | stereo 15 |
| Last Action Hero (Data East 1993) VPW 2.0.vpx | 15 | todo | stereo 11, unplaced 1, missing 3; ROM lah_113 |
| Godzilla (Sega 1998) VPW 1.3.vpx | 14 | todo | stereo 11, missing 3; ROM godzilla |
| Simpsons Pinball Party, The (Stern 2003) LW.vpx | 14 | todo | stereo 13, unplaced 1; ROM simpprty |
| America's Most Haunted (Spooky Pinball 2014) HD LW.vpx | 13 | skipped: has sidecar | stereo 1, stereo-other 4, loud-roll 8; sidecar .vbs; already sound-updated: CabSound/SSF fixes in sidecar (2026-11-13) |
| Dr. Dude (Bally 1990) LW.vpx | 13 | todo | stereo 13; ROM dd_l2 |
| Ghostbusters (Stern 2016) LW.vpx | 13 | done 2026-11-13 | mono 10 (backup `App\backups\Ghostbusters (Stern 2016) LW.vpx.20261113-132526.bak`); sidecar not changed. Left: VR coin-door manual clicks. Not yet heard on the cabinet |
| Cactus Canyon (Bally 1998) LW.vpx | 12 | skipped: has sidecar | stereo 12; ROM cc_13; sidecar .vbs; already sound-updated: SSF fixes in sidecar (2026-11-12) |
| Mission Impossible LE (Original 2022) Marty02 v2.6 SorbeppeMOD 1.0.vpx | 11 | todo | stereo-other 1, unplaced 5, missing 4, loud-roll 1 |
| Metallica Premium Monsters (Stern 2013) VPW 2.0.2.vpx | 9 | todo | stereo 9; ROM mtl_180hc |
| Ripley's Believe It or Not! (Stern 2004) LW.vpx | 8 | todo | stereo 8; ROM ripleys |
| Theatre of Magic (Bally 1995) LW.vpx | 8 | todo | stereo 4, unplaced 4; ROM tom_14hb |
| Hook (Data East 1992) LW.vpx | 7 | todo | stereo 2, missing 5; ROM Hook_501 |
| Lord of the Rings (Stern 2003) VPW 1.6.vpx | 5 | todo | stereo 5; ROM lotr |
| No Good Gofers (Williams 1997) LW.vpx | 5 | todo | missing 5; ROM ngg_13 |
| Rocky Legends.vpx | 5 | todo | unplaced 1, missing 4 |
| Apollo 13 (Sega 1995) LW.vpx | 4 | skipped: has sidecar | stereo 3, unplaced 1; ROM apollo13; sidecar .vbs; changed before: backups 2026-11-13; already sound-updated: CabSound fixes in sidecar + mono backup (2026-11-13) |
| Dark Chaos (apophis 2025) 2.0.vpx | 3 | todo | missing 3 |
| Fish Tales (Williams 1992) VPW 1.1.vpx | 3 | todo | stereo 1, unplaced 2; ROM ft_l5 |
| Batman66_1.1.0.vpx | 2 | done 2026-11-13 | mono 18 + sidecar (hit volume, bumpers, kickers placed, missing sounds, knocker, roll x3); left on purpose: VR bats, coin. Not yet heard on the cabinet; sidecar .vbs; changed before: CabSound sidecar; backups 2026-11-13 |
| Centaur (Bally 1981) v2.1.1.vpx | 2 | todo | stereo 1, missing 1; ROM Centaur |
| Tales of the Arabian Nights (Williams 1996) LW.vpx | 1 | todo | missing 1; ROM totan_14 |
| Batman - The Dark Knight (Stern 2008) LW.vpx | 0 | skipped: has sidecar | ok; ROM bdk_294; sidecar .vbs; changed before: backups 2026-11-13; already sound-updated: CabSound sidecar + mono backup (2026-11-13) |
| JP's VPX7 Rev3 Elasticity_Test.vpx | 0 | nothing to do | ok |
| Screen Size Calibration.vpx | 0 | nothing to do | ok |
| Total Nuclear Annihilation (Spooky 2017) LW.vpx | 0 | skipped: has sidecar | ok; sidecar .vbs; changed before: backups 2026-11-12; already sound-updated: sidecar sound fixes + backups (2026-11-12) |
| Masters of the Universe - Collector's Edition (PinEvent V2, FizX - 1.4).fpt | - | not scanned: Future Pinball |  |
