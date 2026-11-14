---
name: table-sound-fix
description: Use when the owner wants VPX table sounds / SSF fixed ("next table", "next batch", "fix table sounds", "continue the table loop"). Batches of 5 tables, one plan per batch, apply only after the owner's OK, log every table.
---

# Table sound fix loop

Fixes the sound of VPX tables for this SSF cabinet, 5 tables per approval (owner, 2026-11-14). Tools: `table-check.bat`
(`tools/CabSound.TableCheck`). Log: `docs/tables-sound-log.md` (every table and its status). Background: CLAUDE.md
"Cabinet facts", memory notes `vpx-sound-patching` and `vpx-stereo-ssf`.

**Stereo is fine for SSF** (measured 2026-11-14: VPX 10.8 places stereo, 24-bit and float table sounds exactly like
mono; it plays L+R). Never make sounds mono. The old mono step (2026-11-13) only made sounds ~6 dB quieter: undo it
per table with `unmono` after the owner's OK (report: `table-check.bat stereo`, `docs/tables-stereo-report.md`).

## Loop (one batch of 5 tables per round; owner 2026-11-14)
1. **Pick 5**: the next 5 tables in `docs/tables-stereo-report.md` (the stereo pass), else the first 5 `todo` rows in
   the log, unless the owner names tables. For each: `table-check.bat stereo "<table.vpx>"` and `check "<table.vpx>"`.
   Both only read.
2. **Read** the flagged script lines with context (sidecar `.vbs` if present, else the embedded script; get it with
   VPX `-ExtractVBS` on a COPY in the scratchpad, never in the Tables folder). Check what each flagged line really does.
   New findings (2026-11-14): `silent` (no audio), `opp-phase` (L and R cancel when VPX adds them), `roll-missing`,
   `roll-unplaced`, `roll-clips` (ball rolling sounds; rollover/troll/scroll are not rolling).
3. **One plan for the batch**, short, one block per table: sounds that get stereo back (count + clip/phase flags),
   script changes (each with line), what you will NOT change and why, risk. Tables with nothing to decide say so in one
   line. Ask once: apply all / apply all except <tables> / change. Object placements and output moves (`table`,
   `backglass`) are listed per table so the owner can drop single changes.
4. **Apply after the OK only**, table by table (each table keeps its own backup and checks), VPX and Popper closed.
   If any step fails on a table, stop that table, carry on with the rest, and report it:
   - Stereo back: `table-check.bat unmono "<table.vpx>"` (backs up, verifies, replaces; output and settings kept).
   - Script: new sidecar `<table>.vbs` next to the .vpx, from the embedded script (tables with a sidecar are skipped).
     First lines: `' CabSound sidecar <date>: ...` listing the changes. Keep the file's line endings (CRLF).
     This gawk needs `\\\\1` for a gensub backreference (test first).
   - Compile check: copy, insert `Err.Raise 999` after `Option Explicit`, `cscript //nologo <copy>`; must print
     "compiled OK" (no `//B`, or errors are hidden). `Option Explicit` may be indented or start with a stray CR: match
     `^[ \t\r]*Option Explicit`. A *runtime* error also proves it compiled (VBScript compiles the whole file first);
     only a "compilation error" means the sidecar is broken.
   - Run `table-check.bat check` again: only the findings you chose to keep may remain.
5. **Log** each table: status `done <date>` (or `skipped: reason`), what changed (`stereo restored <date>` for unmono),
   backup paths, "not yet heard on the cabinet". One commit per batch. Then offer the next batch.

Helpers (repo `tools/ps/`, Windows PowerShell, OpenMcdf from the TableCheck Release build; read-only):
`vpx-sounds.ps1 <table.vpx>` = every sound: output, name, channels, length, file; `vpx-items.ps1 <table.vpx> a,b,c` =
type of the named objects (Wall = no X/Y; Primitive/Kicker/Plunger/... have X/Y).
Line endings: keep the sidecar's own (CRLF or LF). Git Bash `sed` strips CR unless `-b`. If `Option Explicit` is
commented out, put the test `Err.Raise 999` on line 1 instead.

## Auto mode (owner asked 2026-11-13: "auto fixing all"; mono dropped 2026-11-14)
Only judgement-free changes, per table, no per-table OK: skip tables with a sidecar; a new sidecar only with
(1) `Vol(x)+Y` -> `Vol(x) * Y` and (2) in `_Hit`/`_UnHit` subs a bare `PlaySound "x"` / `PlaySound SoundFX(...)` ->
`PlaySoundAt ..., ActiveBall` (only if the table has a placing 2-argument `PlaySoundAt`; never Backglass sounds);
installed only after the compile check. Status `done <date> (auto)` with "review: ..." = what still needs a person
(object placements, backbox moves, missing sounds). The 2026-11-13 runner was scratch (one.sh + auto.awk).

## Fix patterns (proven on Batman 66, 2026-11-13)
- `Vol(ActiveBall)+VolTable` -> `Vol(ActiveBall)*VolTable` (soft hits quiet). Tell the owner the table volume may need raising.
- Unplaced table sound: `PlaySoundVol "x", v` / `PlaySound "x"` -> `PlaySoundAtVol "x", <object>, v` (or the table's own
  placing helper) with the nearest table object that has X/Y (kicker, bumper, trigger, flipper, primitive; walls have
  none). In a `_Hit` sub `ActiveBall` works; in solenoid subs it does not.
- Missing sound: point at an existing sound that fits (e.g. `fx_plunger` -> `plunger`), else comment the call out.
- Knocker on the backglass: use a Table-output knocker sound at an object near the top of the playfield.
- Callouts / game effects set to Table output (they play on the exciters): `table-check.bat backglass "<table>" SFX_* ...`
  moves them to the backbox (StarCraft).
  After `backglass` on a table the old mono step changed, `unmono` gives all its mono'd sounds their stereo back
  (backbox ones included). `restore <table> <backup> <patterns>` still works for single sounds.
  Owner's default (2026-11-14): impact effects stay on the table (exciters + shaker), voices/music to the backbox.
  **Answered 2026-11-14 (owner, on the cabinet): backbox sounds do NOT drive the sub/shaker.** So impact effects
  (explosions, booms, hits) must stay on Table output; only voices, callouts and music go to the backbox.
  `table-check.bat table "<table>" <name|prefix*> ...` moves backbox sounds back to Table output (same safe path).
- Before placing at an object, check it has X/Y (not a Wall/Ramp/Rubber): list item types from the GameItem streams
  (int type first; NAME record = int byte length + UTF-16). Undefined helper subs only fail at runtime: grep for them.
- Review pass on `(auto)` tables (2026-11-14, Space Cadet): the auto rule also put game effects (e.g. `sc_*`) at the
  ball. Check each auto sidecar's placements; voices/callouts/music go to the backbox (`backglass`), impact effects stay
  on the table, and the sidecar is rebuilt from the embedded script without those placements (back up the old sidecar).
- Rolling volume x10 -> x3.
- Leave alone: cabinet sounds (nudge, coin, start button, shaker, tilt), VR-only sounds, backglass callouts/music.

## Rules
- **Skip every table that already has a sidecar `.vbs` not written by this loop** (owner, 2026-11-13): set status
  `skipped: has sidecar` and note whether it was already sound-updated (CabSound/SSF marks, date). Pick the next table.
- Never change a table without the owner's OK. One OK covers one batch of up to 5 tables and exactly the changes in
  that batch's plan; anything new found while applying needs its own OK.
- Old pre-SSF tables with dozens of unplaced sounds: propose the main ones (slings, bumpers, kickers, flippers,
  drain, plunger, targets) and say what is left; do not rewrite the whole script.
- ROM tables: only mechanical sounds; the ROM's sound is out of scope.
- Never run `-ExtractVBS` in the Tables folder (it writes a .vbs there and would replace a sidecar).
