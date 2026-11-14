# Table stereo restore + new sound checks — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Report and undo (per table, owner's OK) the 2026-11-13 mono conversion, and add scanner checks for silent sounds and ball-rolling problems.

**Architecture:** Pure logic in `CabSound.Core` (audio facts, restore matching, report text, new findings), unit-tested.
`tools/CabSound.TableCheck` gets `stereo` (read-only report) and `unmono` (patch through the existing safe `Patch` path);
the `mono` command is removed. Docs (skill, log, HANDOFF, CLAUDE.md) follow.

**Tech Stack:** .NET 10, xUnit, OpenMcdf 2.4.1 (existing `VpxFile`), legacy DirectSound test in scratch (Task 1).

**Spec:** `docs/superpowers/specs/2026-11-14-table-stereo-restore-design.md`

## Global Constraints
- TDD: test first, see it fail, then code. Run `dotnet test tests\CabSound.Core.Tests`; all must pass (841 at start).
- Never change a table in `C:\vPinball\VisualPinball\Tables` without the owner's OK **for that table**. No task in this
  plan applies `unmono` to a real table; Task 6 stops at the owner's OK.
- Only sound streams change; output (Table/Backglass) and the 17-byte tail stay (`VpxSound.WithAudioFrom`).
- `stereo` and `scan`/`check` change nothing. Never run `-ExtractVBS` in the Tables folder.
- Report file: `docs/tables-stereo-report.md`. Backups: `C:\vPinball\CabSound\App\backups`, names
  `<table file>.<yyyyMMdd-HHmmss>[-suffix].bak` (e.g. `Batman66_1.1.0.vpx.20261113-101542-before-mono.bak`).
- Match the existing style: short doc comments, records, static pure classes, owner-facing text in plain English.

## Review Focus
1. Table with several backups (StarCraft, Space Cadet, Monster Bash, Fireworks Mania): the **oldest** `.vpx` backup is
   the reference; a sound already given its stereo back (Fireworks Mania gameloop etc.) is equal to it and must not be
   listed as "to restore". → Task 3 test `Plan_AlreadyStereoAgain_NotListed`.
2. Sound later moved to the Backglass (Space Cadet sc_*): still recognised as mono'd (data match ignores output), and
   restore keeps Backglass. → Task 3 test `Plan_MovedToBackglassAfterMono_RestoredOutputKept`.
3. Sound changed by hand after mono, or stream order different: not byte-equal → left alone with a reason, never
   restored. → Task 3 test `Plan_ChangedSinceMono_LeftAlone`.
4. Odd data: 8-bit, 24-bit, float, empty, odd byte count, non-wav (ogg/mp3): audio analysis returns "unknown", never
   throws. → Task 2 test `Facts_NonPcm16_Unknown_NoThrow`.
5. Table with no backup (never touched, or own sidecar tables): report says "never made mono", `unmono` refuses with
   that message. → Task 3 test `OldestBackup_NoneOrOtherTable_Null` + Task 5 manual check.

---

### Task 0: Commit the open `restore` work

The branch `tools/table-check` has uncommitted work from 2026-11-14 (`restore` command, `WithAudioFrom`, log/skill/HANDOFF).

- [ ] **Step 1:** `dotnet test tests\CabSound.Core.Tests` → expected `Passed! ... 841`.
- [ ] **Step 2:** Commit (do not add `vpinball.log`):

```bash
git add .claude/skills/table-sound-fix/SKILL.md HANDOFF.md docs/tables-sound-log.md src/CabSound.Core/VpxSound.cs table-check.bat tests/CabSound.Core.Tests/VpxSoundTests.cs tools/CabSound.TableCheck/Program.cs docs/superpowers/specs/2026-11-14-table-stereo-restore-design.md docs/superpowers/plans/2026-11-14-table-stereo-restore.md
git commit -m "feat: table check restore command; stereo restore spec + plan"
```

### Task 1: Cabinet test — do 24-bit and float 3D sounds play? (scratch, no repo code)

**Files:** scratch only: copy `dstest2.cs` (2026-11-14 test: legacy `DirectSoundCreate`, `DSBCAPS_CTRL3D|GLOBALFOCUS`,
WASAPI loopback per channel) to the session scratchpad. If it is gone, rebuild it from memory note `vpx-stereo-ssf`.

- [ ] **Step 1:** Add formats: 24-bit PCM mono/stereo (`wFormatTag 1`, `wBitsPerSample 24`) and 32-bit float mono/stereo
  (`wFormatTag 3`, `wBitsPerSample 32`), same noise, same 4 positions.
- [ ] **Step 2:** Check VPX and Popper are not running; run it. Expected output per format: buffer `OK`/`FAILED`, and
  per position the channel split. (It plays short noise bursts on the cabinet; the owner already OK'd this test type.)
- [ ] **Step 3:** Write the result into memory `vpx-stereo-ssf.md` (one line per format).
- [ ] **Step 4: Decision for Task 4:** if every 24-bit and float buffer was created and positioned like mono →
  `UntestedFormat` check is **not** built (drop its tests in Task 4); otherwise build it, with the finding text naming
  what failed (e.g. "24-bit stereo: not created → silent").

### Task 2: Audio facts per sound

**Files:**
- Create: `src/CabSound.Core/SoundAudio.cs`
- Modify: `src/CabSound.Core/TableSoundCheck.cs` (`SoundInfo` record), `src/CabSound.Core/VpxSound.cs` (`Info`)
- Test: `tests/CabSound.Core.Tests/SoundAudioTests.cs`

**Interfaces:**
- Produces: `public sealed record AudioFacts(double PeakDb, double? Correlation, bool SumClips);`
  `public static class SoundAudio { public static AudioFacts? Facts(VpxSound s); }` — null unless 16-bit PCM wav with
  1 or 2 channels and whole frames.
  `SoundInfo(string Name, SoundOutput Output, int Channels, int Bits, bool IsWav, AudioFacts? Audio = null)`;
  `VpxSound.Info` fills `Audio` with `SoundAudio.Facts(this)`.
- Definitions: `PeakDb` = 20·log10(max |sample| / 32768), `double.NegativeInfinity` for all zeros (stereo: over both
  channels). `Correlation` = Pearson of L and R over all frames (stereo only; null for mono or when either side is all
  zero). `SumClips` = stereo and max |L+R| > 32767 (VPX sums L+R).

- [ ] **Step 1: Tests** (`SoundAudioTests`, build sounds with `VpxSoundTests.Stream`):
  - `Facts_IdenticalChannels_CorrelationOne`: L=R=noise → `Correlation` ≈ 1.0 (±0.001), `SumClips` false for peaks ≤ 16000.
  - `Facts_OppositeChannels_CorrelationMinusOne`: R = −L → ≈ −1.0.
  - `Facts_LoudStereo_SumClips`: L=R=20000 → `SumClips` true; L=20000, R=−20000 → false.
  - `Facts_Silent_PeakMinusInfinity`: all zeros → `PeakDb` = −∞, `Correlation` null.
  - `Facts_Mono_PeakOnly`: mono peak 16384 → `PeakDb` ≈ −6.02, `Correlation` null, `SumClips` false.
  - `Facts_NonPcm16_Unknown_NoThrow`: 8-bit, 24-bit, odd byte count, empty data, `.ogg` path → `null`, no exception.
- [ ] **Step 2:** Run → FAIL (`SoundAudio` missing).
- [ ] **Step 3:** Implement `SoundAudio.Facts`; add `Audio` to `SoundInfo` (optional last parameter, so existing
  `new SoundInfo(...)` calls still compile) and to `VpxSound.Info`.
- [ ] **Step 4:** Run all tests → PASS.
- [ ] **Step 5:** Commit `feat: audio facts per table sound (peak, L/R correlation, L+R clipping)`.

### Task 3: Restore matching + stereo report text

**Files:**
- Create: `src/CabSound.Core/StereoRestore.cs`
- Test: `tests/CabSound.Core.Tests/StereoRestoreTests.cs`

**Interfaces:**
- Consumes: `VpxSound.MakeMono()`, `VpxSound.CanMakeMono`, `SoundAudio.Facts` (Task 2).
- Produces:
  - `public enum RestoreVerdict { Restore, LeftAlone }`
  - `public sealed record RestoreItem(string Stream, string Name, SoundOutput Output, RestoreVerdict Verdict, string Reason, AudioFacts? Before);`
    (`Before` = facts of the backup's stereo audio; `Reason` = "" for Restore.)
  - `public static string? StereoRestore.OldestBackup(string tableFile, IEnumerable<string> backupNames)` — oldest
    `<tableFile>.<yyyyMMdd-HHmmss>...bak` by stamp (case-insensitive name match), null if none. `.vbs` backups ignored.
  - `public static IReadOnlyList<RestoreItem> StereoRestore.Plan(IReadOnlyList<(string Stream, VpxSound Sound)> now, IReadOnlyList<(string Stream, VpxSound Sound)> backup)`
  - `public sealed record TableStereo(string File, string? Backup, IReadOnlyList<RestoreItem> Items, string? NotReason = null);`
  - `public static string StereoRestore.Markdown(IReadOnlyList<TableStereo> tables)` and
    `public static string StereoRestore.Detail(TableStereo t)` (one table, console).
- Rules for `Plan`, per backup sound at the same stream with the same name (case-insensitive):
  - backup `CanMakeMono` and now mono and `now.Data` byte-equal to `backup.MakeMono().Mono.Data` → `Restore`
    (output now may be Backglass; that is fine).
  - backup `CanMakeMono`, now mono, data differs → `LeftAlone`, reason `"changed since the mono step"`.
  - now audio equal to backup audio (same channels and data) → not listed.
  - stream missing in now or name differs → `LeftAlone`, reason `"not at the same place in the table"`.
- Report wording (Markdown): `# Table stereo report (<yyyy-MM-dd>)`, one line on why (from the spec: "VPX places
  stereo table sounds like mono; the mono step only made them ~6 dB quieter"), then per table `## <file>`:
  - no backup → `Never made mono by CabSound: nothing to restore.`
  - else `Made mono: <n> sounds (about 6 dB quieter than before). Restore: <list>.` + `Left alone: name (reason)`
  - flags, each its own bullet, only when present: `Opposite phase (weak in VPX, stereo or mono): names`,
    `Clips when VPX adds L+R (keep mono?): names`, `On the backbox, will get stereo back: names`.
  - tables sorted by file name; tables with nothing to restore listed last under `## Nothing to restore` (one line each).

- [ ] **Step 1: Tests:**
  - `OldestBackup_PicksEarliestStamp`: `["T.vpx.20261114-034113.bak","T.vpx.20261113-140050.bak","T.vbs.20261101-000000.bak"]` → `"T.vpx.20261113-140050.bak"`.
  - `OldestBackup_NoneOrOtherTable_Null`: `["Other.vpx.20261113-1.bak"]` → null.
  - `Plan_MonoStep_Restore`: backup stereo 16-bit Table `sling`; now = `backup.MakeMono().Mono` → one item, `Restore`.
  - `Plan_MovedToBackglassAfterMono_RestoredOutputKept`: now = mono'd then `WithOutput(Backglass)` → `Restore`, `Output` Backglass.
  - `Plan_AlreadyStereoAgain_NotListed`: now = backup sound → empty list.
  - `Plan_ChangedSinceMono_LeftAlone`: now mono with one sample different → `LeftAlone`, `"changed since the mono step"`.
  - `Plan_DifferentStreamOrName_LeftAlone`.
  - `Markdown_ShowsCountsFlagsAndNothingToRestore`: one table with a Restore item whose `Before` has
    `Correlation −0.95` and one with `SumClips` → both flag lines present; a table with `Backup` null appears under
    `## Nothing to restore`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement `StereoRestore`.
- [ ] **Step 4:** Run all tests → PASS.
- [ ] **Step 5:** Commit `feat: stereo restore matching and report`.

### Task 4: Scanner checks: drop stereo, add silent + rolling

**Files:**
- Modify: `src/CabSound.Core/TableSoundCheck.cs`, `src/CabSound.Core/TableSoundReport.cs`
- Test: `tests/CabSound.Core.Tests/TableSoundCheckTests.cs`, `tests/CabSound.Core.Tests/TableSoundReportTests.cs`

**Interfaces:**
- Consumes: `SoundInfo.Audio` (Task 2); Task 1 decision.
- Produces: `FindingKind` without `StereoTableSound`, `StereoNotConverted`; new members:
  `OppositePhase` (Table sound, `Correlation` ≤ −0.8), `SilentAudio` (any sound the script plays or not, `PeakDb` < −60),
  `UntestedFormat` (only if Task 1 says so: Table wav sound with Bits ≠ 16),
  `RollMissing`, `RollUnplaced`, `RollClips` (Table sound whose name contains `roll`, `SumClips` true).
  "Roll sound" = sound name (or built-name prefix) containing `roll`, case-insensitive.
  A missing roll sound gives `RollMissing` **instead of** `MissingSound`; an unplaced one `RollUnplaced` **instead of**
  `UnplacedSound`.
- Report `Kinds` rows (Short, Title, Fix):
  - `opp-phase`, "Stereo sounds that cancel out in VPX (L+R)", "Check by ear; use one channel instead (by hand)."
  - `silent`, "Sounds with no audio (below -60 dB)", "Replace with a working sound or comment the call out."
  - `untested-fmt`, "24-bit / float table sounds (may not play in SSF)", per Task 1 result.
  - `roll-missing`, "Ball rolling sounds the table doesn't have (silent)", "Point at the table's rolling sounds."
  - `roll-unplaced`, "Ball rolling played without a position (all exciters)", "Add AudioPan/AudioFade of the ball."
  - `roll-clips`, "Stereo rolling sound clips when VPX adds L+R", "Lower its volume in the script."
  Sound-level kinds (`opp-phase`, `silent`, `untested-fmt`, `roll-clips`) print as a name list like the old stereo rows.

- [ ] **Step 1: Tests** (replace `StereoTableSounds_ListedOnce_WithConvertibility`):
  - `Stereo_NoLongerAFinding`: stereo 16-bit Table sound, placed → no findings.
  - `OppositePhase_FlaggedAtMinus08_NotAtMinus05`.
  - `SilentAudio_Flagged_BelowMinus60_NotAtMinus50`.
  - `RollMissing_InsteadOfMissing`: script plays `"BallRoll_" & b` with no `BallRoll_*` sound → one `RollMissing`
    (sound `BallRoll_*`), no `MissingSound`.
  - `RollUnplaced_InsteadOfUnplaced`: `PlaySound "fx_ballrolling", -1, v` → `RollUnplaced`; via a placing helper
    (`PlaySoundAt`) → nothing.
  - `RollClips_OnlyForRollSounds`: `SumClips` true on `ramproll` → `RollClips`; on `sling` → nothing.
  - `UntestedFormat_...` per Task 1 decision (or none).
  - `TableSoundReportTests`: Summary/Detail show the new short names; no "stereo" row anymore.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Implement in `TableSoundCheck.Run` and `TableSoundReport.Kinds`/`Detail`.
- [ ] **Step 4:** Run all tests → PASS.
- [ ] **Step 5:** Commit `feat: scanner: silent and ball-rolling checks; stereo is no longer a finding`.

### Task 5: Tool commands `stereo` and `unmono`; remove `mono`

**Files:**
- Modify: `tools/CabSound.TableCheck/Program.cs`, `table-check.bat` (usage comments)

**Interfaces:**
- Consumes: `StereoRestore.OldestBackup/Plan/Markdown/Detail` (Task 3), existing `ReadClosed`, `Patch`, `VpxFile.Read`.
- Produces (command line):
  - `stereo` → all `.vpx` in the Tables folder; writes `docs\tables-stereo-report.md` (cwd = repo root, as the .bat
    sets it), prints the path and a one-line count. Changes nothing.
  - `stereo <table.vpx>` → `StereoRestore.Detail` to the console only.
  - `unmono <table.vpx>` → no backup: print `Never made mono by CabSound: nothing to do.` and return 0; else
    `Patch(table, contents, replace, "given their stereo back")` with `replace[stream] = now.WithAudioFrom(backupSound)`
    for every `Restore` item; print each name with its output; print `Left alone:` lines.
  - Remove `mono` from the switch, usage text, header comment and `table-check.bat`.

- [ ] **Step 1:** Implement; `dotnet build tools\CabSound.TableCheck -c Release` → 0 errors.
- [ ] **Step 2:** `table-check.bat stereo` → report written; open it and check by hand against the log for Batman 66
  (expect 18 to restore), Space Cadet (15 mono'd incl. sc_* on the backbox flagged), Fireworks Mania (17 minus the 7
  already restored = 10), Monster Bash (oldest backup 2026-11-12 used), JAWS (never made mono).
- [ ] **Step 3:** `table-check.bat stereo "<scratch copy of a table without backup>"` → "Never made mono".
- [ ] **Step 4:** `unmono` dry check on a **scratch copy**: copy `Batman66_1.1.0.vpx` to the scratchpad and run
  `table-check.bat unmono "<copy>" --backups <scratch folder holding a copy of the Batman66 before-mono backup>`.
  Expected: 18 sounds restored, "Streams: only the 18 sound streams changed", "VPX opens the patched copy", backup in
  the scratch folder; then `stereo "<copy>"` → nothing left to restore.
- [ ] **Step 5:** `table-check.bat scan` → compare with `docs/tables-sound-log.md` counts: no `stereo` column; note new
  counts (silent / opp-phase / roll-*) for the log.
- [ ] **Step 6:** Commit `feat: table check stereo report and unmono; mono command removed` (include
  `docs/tables-stereo-report.md`).

### Task 6: Docs, then the owner

**Files:** `.claude/skills/table-sound-fix/SKILL.md`, `docs/tables-sound-log.md`, `HANDOFF.md`, `CLAUDE.md`

- [ ] **Step 1:** Skill: remove `mono` from loop step 4, auto mode and fix patterns; add "Stereo is fine for SSF
  (memory `vpx-stereo-ssf`); undo old mono with `unmono` after the owner's OK per table; log `stereo restored <date>`";
  add the new finding kinds to "Read" (silent / opposite phase / rolling).
- [ ] **Step 2:** Log: header line explaining the new status note; no table rows change yet.
- [ ] **Step 3:** HANDOFF "Start here" + CLAUDE.md (test count, `table-check.bat` commands: `scan | check | stereo |
  unmono | backglass | restore`).
- [ ] **Step 4:** Run all tests → PASS; commit `docs: stereo restore in the table loop`.
- [ ] **Step 5:** Ask the owner: first table for `unmono` (suggest Batman 66, the one they know). Nothing is applied
  to a real table before that OK.
