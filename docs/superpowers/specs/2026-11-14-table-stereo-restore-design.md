# Table stereo: report + restore (design, 2026-11-14)

## Why
- Owner: "Stereo sounds may be needed for SSF". Goal: the best SSF sound per table; owner approves changes.
- **Measured 2026-11-14** (memory `vpx-stereo-ssf`): VPX 10.8.0 plays table .wav sounds through legacy DirectSound
  3D buffers in the file's own format. On this card a stereo sound comes out of exactly the same speakers as the
  mono sound at every position tested (front/rear, left/right). Windows sums L+R. So:
  - mono conversion gave **no positioning gain**;
  - our `mono` ((L+R)/2) made each converted sound **~6 dB quieter** than VPX played it before, so the balance in
    each table changed (converted mech sounds vs the table's other sounds);
  - stereo only really matters on **Backglass** output (plain stereo on the backbox).
- Owner's choice 2026-11-14: **restore stereo**.

## Scope
- All VPX tables. FP tables: not touched.
- Tables with their own (non-CabSound) sidecar were never made mono: report only.
- Sidecars, backbox moves (`backglass`) and output settings stay as they are. Only the audio of sounds our `mono`
  made changes back.

## Parts
1. **Core `StereoRestore`** (pure, unit-tested):
   - Input: current sounds + sounds of the table's **oldest** backup in App\backups (= before any CabSound change).
   - A sound counts as "made mono by CabSound" only if its current audio is **byte-equal** to `MakeMono()` of the
     backup's sound with the same name. Anything else (renamed, already changed by hand, different length): left
     alone and listed.
   - Per sound: name, output now (Table/Backglass), before/after format, peak of L+R (clip risk), L/R correlation
     (near -1 = opposite phase: sums to almost nothing in VPX), and the verdict: `restore`, `left alone: <why>`.
2. **TableCheck `stereo [table]`** (read-only): runs (1) for one or all tables, writes
   `docs/tables-stereo-report.md`: one section per table: what mono changed (n sounds, ~6 dB), what restore will do,
   flags (clip risk, opposite phase, backbox sounds that were mono'd first, e.g. Space Cadet sc_*).
3. **TableCheck `unmono <table>`**: does what the report says for that table, through the existing safe patch path
   (VPX/Popper closed, patched copy in %TEMP%, only intended streams changed, -ExtractVBS hash check, backup, replace).
   Same as `restore` with the sound list worked out by (1) instead of patterns.
4. **Skill + log**: drop `mono` from the loop and auto mode; log notes `stereo restored <date>` per table.
5. **Scanner checks (`scan` / `check`)** — existing checks stay (missing sounds, `Vol(ball)+X`, unplaced, no fade,
   knocker on Backglass, roll x>=5). Changes (owner 2026-11-14):
   - **Drop** "stereo 16-bit Table sounds" (stereo is fine for SSF). "Stereo it can't convert" becomes part of the
     24-bit/float check below.
   - **New: silent in VPX** (from the audio, Core, unit-tested):
     - opposite-phase stereo: L/R correlation near -1, so L+R is far quieter than either side;
     - silent or near-silent audio: all-zero data, or peak below -60 dBFS;
     - 24-bit / 32-bit float table sounds: flagged until the test in "Testing" shows VPX plays them in SSF mode
       (then the check is dropped or kept by that result).
   - **New: ball rolling** (script, Core, unit-tested):
     - rolling sounds the script plays (names with `roll`, incl. `BallRoll_*`, `fx_ballrolling*`, ramp rolls) that the
       table does not have;
     - a rolling sound played with no position (no pan/fade argument, or `PlaySound` without `AudioPan`/`AudioFade`
       or a placing helper): it plays on all exciters at once;
     - a stereo rolling sound whose L+R peak clips (> full scale), since VPX sums L+R and loops it.

## Flags the report raises (owner decides per table)
- Opposite-phase or clipping stereo: VPX plays L+R; such a sound may be weak or distorted in stereo too. Option: keep
  our mono for that one sound (or a level-matched mono, later).
- Game effects moved to the backbox after mono (Space Cadet, Fireworks Mania already fixed): restore gives the
  backbox real stereo back.
- Owner's earlier default stays: impact effects belong on the table (exciters + shaker); voices/music on the backbox.
  Tables where effects went to the backbox are listed for a later check (open question: does the backbox still
  drive sub/shaker?). **Answered 2026-11-14 (owner): no, backbox sounds do not drive the sub/shaker.**

## Approvals
- Report: no OK needed (read-only).
- `unmono`: **per table**, owner's OK each (owner approved the spec 2026-11-14 with "per table").
  **Changed 2026-11-14 (owner, after 20 tables one by one): batches of 5 tables.** One plan for the batch (per table:
  stereo restore, `check` findings, proposed script/output changes), one OK for the batch; the owner can leave tables
  or single changes out. Each table still gets its own backup, verify and `check`; one log commit per batch.

## Testing
- TDD in Core: byte-equal match finds mono'd sounds; other changes left alone; correlation and clip flags on
  synthetic samples; restore keeps output/volume/pan/fade (reuses `WithAudioFrom`).
- First, a cabinet test like the 2026-11-14 one (legacy DirectSound, CTRL3D, WASAPI loopback): do 24-bit and
  32-bit float mono/stereo 3D buffers create and play, and on which channels? Result goes into memory `vpx-stereo-ssf`.
- Scanner: each new check has tests with a hit and a near-miss (e.g. correlation -0.5 not flagged; roll played via a
  placing helper not flagged). Re-run `scan` on all tables and compare counts with the 2026-11-13 scan.
- On the tool: report on 3 tables checked by hand (Batman 66, Space Cadet, Fireworks Mania), then `unmono` on one
  table, `check` again, and a listen test on the cabinet (Probe `listen`) for the level.

## Known gaps of `check` (owner 2026-11-14; not built, ideas for later checks)
- **Right object?** `check` only sees that a sound has a position (placing helper, `AudioPan`/`AudioFade`), not
  whether it sits at the right object (e.g. a scoop sound placed at the other scoop: Creature `sw16scoop`, found by
  reading the line, not by `check`).
- **Table or backbox?** `check` does not judge whether a sound belongs on the table (exciters) or on the backbox,
  e.g. voices/callouts set to Table output, or game effects moved to the backbox. Found today only when reading
  flagged lines. Owner's default: impact effects on the table, voices/music on the backbox.

## Not in scope
- Converting 24-bit / float sounds (only flagged), re-mixing, per-sound volume tuning, ROM sound.
- Fixing the new findings automatically: they go into the per-table loop like the other findings (owner's OK each).
