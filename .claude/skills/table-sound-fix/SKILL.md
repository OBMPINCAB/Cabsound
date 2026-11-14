---
name: table-sound-fix
description: Use when the owner wants VPX table sounds / SSF fixed table by table ("next table", "fix table sounds", "continue the table loop"). One table at a time, plan first, apply only after the owner's OK, log every table.
---

# Table sound fix loop

Fixes the sound of VPX tables for this SSF cabinet, one table per approval. Tools: `table-check.bat`
(`tools/CabSound.TableCheck`). Log: `docs/tables-sound-log.md` (every table and its status). Background: CLAUDE.md
"Cabinet facts", memory notes `vpx-sound-patching` and `vpx-stereo-ssf`.

**Stereo is fine for SSF** (measured 2026-11-14: VPX 10.8 places stereo, 24-bit and float table sounds exactly like
mono; it plays L+R). Never make sounds mono. The old mono step (2026-11-13) only made sounds ~6 dB quieter: undo it
per table with `unmono` after the owner's OK (report: `table-check.bat stereo`, `docs/tables-stereo-report.md`).

## Loop (one table per round)
1. **Pick**: the first table in the log with status `todo`, worst first (the log keeps the scan order) unless the owner
   names one. Run `table-check.bat check "<table.vpx>"`.
   Also `table-check.bat stereo "<table.vpx>"`: sounds the old mono step changed (restore them with this round).
2. **Read** the flagged script lines with context (sidecar `.vbs` if present, else the embedded script; get it with
   VPX `-ExtractVBS` on a COPY in the scratchpad, never in the Tables folder). Check what each flagged line really does.
   New findings (2026-11-14): `silent` (no audio), `opp-phase` (L and R cancel when VPX adds them), `roll-missing`,
   `roll-unplaced`, `roll-clips` (ball rolling sounds; rollover/troll/scroll are not rolling).
3. **Plan** for the owner, short: what is wrong, what you will change (unmono: which sounds get stereo back; script: each change with line),
   what you will NOT change and why, risk. Ask: apply / skip / change.
4. **Apply after the OK only**, VPX and Popper closed:
   - Stereo back: `table-check.bat unmono "<table.vpx>"` (backs up, verifies, replaces; output and settings kept).
   - Script: new sidecar `<table>.vbs` next to the .vpx, from the embedded script (tables with a sidecar are skipped).
     First lines: `' CabSound sidecar <date>: ...` listing the changes. Keep the file's line endings (CRLF).
     This gawk needs `\\\\1` for a gensub backreference (test first).
   - Compile check: copy, insert `Err.Raise 999` after `Option Explicit`, `cscript //nologo <copy>`; must print
     "compiled OK" (no `//B`, or errors are hidden). `Option Explicit` may be indented or start with a stray CR: match
     `^[ \t\r]*Option Explicit`. A *runtime* error also proves it compiled (VBScript compiles the whole file first);
     only a "compilation error" means the sidecar is broken.
   - Run `table-check.bat check` again: only the findings you chose to keep may remain.
5. **Log**: set status `done <date>` (or `skipped: reason`), what changed (`stereo restored <date>` for unmono), backup paths, "not yet heard on the cabinet".
   Then offer the next table.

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
  ball. Check each auto sidecar's placements; game effects go to the backbox (`backglass`) and the sidecar is rebuilt
  from the embedded script without those placements (back up the old sidecar first).
- Rolling volume x10 -> x3.
- Leave alone: cabinet sounds (nudge, coin, start button, shaker, tilt), VR-only sounds, backglass callouts/music.

## Rules
- **Skip every table that already has a sidecar `.vbs` not written by this loop** (owner, 2026-11-13): set status
  `skipped: has sidecar` and note whether it was already sound-updated (CabSound/SSF marks, date). Pick the next table.
- Never change a table without the owner's OK for that table. One table per OK, even if several look the same.
- Old pre-SSF tables with dozens of unplaced sounds: propose the main ones (slings, bumpers, kickers, flippers,
  drain, plunger, targets) and say what is left; do not rewrite the whole script.
- ROM tables: only mechanical sounds; the ROM's sound is out of scope.
- Never run `-ExtractVBS` in the Tables folder (it writes a .vbs there and would replace a sidecar).
