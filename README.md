# graphics-labs

A monorepo of **standalone graphics experiments** across different languages, libraries, and
frameworks. Each experiment is self-contained and runnable on its own — the repo just keeps them
together under one roof (and one `.git`).

## Layout

The tree is organized two levels deep: **language → core library/framework under test**.

```
graphics-labs/
├── README.md            ← you are here
├── CLAUDE.md            ← guidance for AI assistants working in this repo
├── .gitignore           ← single ignore file for the whole monorepo
│
└── <language>/          ← zig, c, rust, csharp, ...
    └── <library>/       ← the core library/framework being explored
        └── ...          ← a self-contained, independently runnable experiment
```

- **Level 1 — language**: `csharp`, `c`, `rust`, `zig`, …
- **Level 2 — core library**: the thing being tested (e.g. `uno-skiasharp-paint`, `c-raylib`, …).
- **Leaf**: one experiment, with its own build config and README explaining how to run it.

There is a **single git repository at the root** — no nested repos. Build artifacts (`bin/`,
`obj/`, `target/`, `zig-out/`, …) are ignored globally.

## Experiments

| Language | Experiment | Libraries under test | Description |
|----------|------------|----------------------|-------------|
| C# | [`csharp/uno-skiasharp-paint`](csharp/uno-skiasharp-paint) | [Uno Platform](https://platform.uno/), [SkiaSharp](https://skiasharp.com/) | A Krita-like drawing app with a plugin system (tools, filters, panels). |

_(More experiments will be added over time — append a row above when you add one.)_

## Conventions

- **Self-contained leaves.** Each experiment owns its build files and can be built/run without the
  others. Cross-experiment dependencies are avoided.
- **One README per experiment** documenting prerequisites, how to build, and how to run.
- **Per-language toolchains.** Each language folder assumes that language's toolchain is installed;
  the experiment README lists exact versions where it matters.

## License

Experiments may vendor or reference third-party code under their own licenses; see each
experiment's directory for details.
