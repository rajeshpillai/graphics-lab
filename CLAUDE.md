# CLAUDE.md

Guidance for AI assistants (Claude Code et al.) working in **graphics-labs**.

## What this repo is

A monorepo of standalone graphics experiments, organized as **`<language>/<core-library>/`**. Each
leaf is an independent, runnable experiment. See [README.md](README.md) for the full layout and the
index of experiments.

## Ground rules

- **Single git repo at the root.** There is exactly one `.git`, at `graphics-labs/`. Do **not**
  `git init` inside experiment folders. There is one `.gitignore` at the root for the whole
  monorepo.
- **Keep experiments self-contained.** An experiment under one `<language>/<library>/` folder must
  not depend on another experiment. Shared helper code is the exception, not the rule — prefer
  duplication over coupling between labs.
- **One README per experiment.** Every leaf documents prerequisites, build, and run steps.
- **Add to the index.** When you create a new experiment, add a row to the Experiments table in the
  root [README.md](README.md).

## Commit conventions

- **No AI attribution in commits.** Do not add `Co-Authored-By: Claude ...` trailers, "Generated
  with Claude Code" lines, or any other AI hint to commit messages or PR descriptions. Write plain,
  human commit messages describing the change.

## Adding a new experiment

1. Pick/confirm the language folder (`csharp`, `c`, `rust`, `zig`, …); create it if missing.
2. Create `<language>/<library>/` and scaffold the project there.
3. Write a `README.md` in the experiment folder (prereqs, build, run).
4. Add a row to the root README's Experiments table.
5. Ensure build artifacts are covered by the root `.gitignore`.

## Current experiments

### `csharp/uno-skiasharp-paint`

A Krita-like drawing application built on **Uno Platform** (desktop/Skia, `net9.0-desktop`) with
**SkiaSharp** for the drawing surface, plus an `AssemblyLoadContext`-based **plugin system**
(tools, filters, panels). See its [README](csharp/uno-skiasharp-paint/README.md) for architecture
and run instructions.

Key facts for working in it:
- Targets `net9.0-desktop` (the box has .NET 9 SDK; .NET 10 is not installed).
- Drawing surface uses `SKCanvasElement` (from `Uno.WinUI.Graphics2DSK`), which reuses Uno's own
  Skia canvas — not the older `SKXamlCanvas`.
- On Linux it renders via Skia over X11; runtime needs `libfontconfig1`, `dbus`, and mesa GL.
- Brush engine is informed by `libmypaint` (dab-based stamping with pressure dynamics).
