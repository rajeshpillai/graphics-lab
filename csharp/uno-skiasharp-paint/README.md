# uno-skiasharp-paint

A **Krita-like drawing application** built with [Uno Platform](https://platform.uno/) and
[SkiaSharp](https://skiasharp.com/), with an extensible **plugin system**. This is an experiment in
[graphics-labs](../../README.md) exploring Uno + SkiaSharp for desktop creative tooling.

> **Status:** Milestone 1 complete and runnable. Full tool suite (canvas, layers, save/load,
> shapes/fill/selection, undo/redo) plus a working plugin system that extends tools, filters and
> panels. Verified building and launching on Linux/X11 with .NET 9.

## Features

- **SkiaSharp canvas** via `SKCanvasElement` with pan (middle-drag) and zoom (wheel, around cursor).
- **Tools:** Brush and Eraser (soft dab-stamping engine with pen-pressure dynamics), Flood Fill,
  Line / Rectangle / Ellipse (live rubber-band preview), Rect / Ellipse marquee Selection, and Move.
- **Layers:** add / duplicate / delete / reorder / merge-down, per-layer opacity, visibility, and
  16 blend modes; layer panel with top-of-stack-first ordering.
- **Undo/redo** with dirty-rectangle raster snapshots (memory proportional to edited area).
- **Filters:** Grayscale, Invert, Brighten, Gaussian Blur (built-in) + plugin filters.
- **Save/Load:** native `.paint` project (ZIP of per-layer PNGs + JSON manifest) and PNG export.
- **Plugin system:** drop-in assemblies loaded in isolated `AssemblyLoadContext`s contribute tools,
  filters and dockable UI panels. See [PLUGINS.md](PLUGINS.md).

## Stack

| Concern | Choice |
|---|---|
| UI framework | Uno Platform (`Uno.Sdk` 6.5.x), desktop/Skia head |
| Target framework | `net9.0-desktop` (Linux X11 / macOS / Windows) |
| Drawing surface | `SKCanvasElement` (`Uno.WinUI.Graphics2DSK`) — reuses Uno's own Skia canvas, HW-accelerated |
| 2D graphics | SkiaSharp 3.119.x |
| Presentation | MVVM + Uno.Extensions hosting/DI |
| Plugins | `AssemblyLoadContext` + `AssemblyDependencyResolver`, shared contracts assembly |
| Brush engine | Dab-based stamping with pressure dynamics, inspired by [libmypaint](https://github.com/mypaint/libmypaint) |

## Prerequisites

- **.NET 9 SDK** (this project targets `net9.0-desktop`):
  ```bash
  dotnet --version   # 9.0.x
  ```
- **Uno templates** (only needed if you regenerate/scaffold; not needed just to build/run):
  ```bash
  dotnet new install Uno.Templates
  ```
- **Linux runtime libraries** (for the Skia/X11 desktop head). On modern Debian/Ubuntu (22.04+,
  24.04):
  ```bash
  sudo apt-get install -y libfontconfig1 libgl1 libglx-mesa0 dbus
  ```
  > On older releases (≤ Ubuntu 20.04) the OpenGL package was named `libgl1-mesa-glx`; it was
  > split/renamed to `libgl1` + `libglx-mesa0` on newer releases, so use the names above.

  On Arch:
  ```bash
  sudo pacman -S --needed fontconfig mesa dbus libxrandr libxi
  ```
  > DBus is required for the X11 backend; missing libs are the usual cause of a blank window or a
  > crash on launch.

## Build

```bash
cd csharp/uno-skiasharp-paint
dotnet build Paint/Paint.csproj -f net9.0-desktop -c Debug
```

The **first** build downloads native SkiaSharp binaries and Uno tooling, so it is slow; subsequent
builds are fast.

## Run

```bash
cd csharp/uno-skiasharp-paint
dotnet run --project Paint/Paint.csproj -f net9.0-desktop
```

For a release build:

```bash
dotnet run --project Paint/Paint.csproj -f net9.0-desktop -c Release
```

### Run with the sample plugins

`dotnet run` alone does **not** include the plugins (they are separate assemblies staged into the
app's output `plugins/` folder). Use the helper script, which builds the app + sample plugins,
stages them, and launches:

```bash
./run.sh            # Debug
./run.sh Release    # Release
./run.sh Debug nobuild   # skip build, just stage + run
```

You should then see "Spray (plugin)" in the toolbar, "Sepia/Vignette (plugin)" in the Filters menu,
and a "Plugin Palette" panel in the right inspector. See [PLUGINS.md](PLUGINS.md) to write your own.

## Project layout

```
csharp/uno-skiasharp-paint/
├── Paint.sln
├── run.sh                                  ← build + stage plugins + run
├── PLUGINS.md                              ← how to write a plugin
├── Directory.Build.props / .targets        ← shared MSBuild config
├── Directory.Packages.props                ← central package versions (SkiaSharp pinned)
│
├── Paint/                                  ← Uno app head (UI, canvas, plugin host)
│   ├── Platforms/Desktop/Program.cs        ← desktop entry point (X11 / framebuffer / macOS / Win32)
│   ├── MainPage.xaml(.cs)                   ← shell: menus, tool palette, inspector, layers
│   ├── Editing/                            ← EditorSession (controller) + CanvasControl (SKCanvasElement)
│   ├── Plugins/                            ← PluginHost + isolated PluginLoadContext
│   └── Serialization/                      ← .paint project + PNG (ProjectSerializer)
│
├── Paint.Core/                            ← document/layer model, undo, tools, brush engine, filters (SkiaSharp only, no UI)
│   ├── Model/  History/  Rendering/
│   ├── Tools/   (PointerInput, ToolContext, BrushSettings, BuiltIn/ tools)
│   ├── Brush/   (BrushStroke — dab engine)
│   └── Filters/ (IFilter + built-ins)
│
├── Paint.Plugins.Abstractions/            ← plugin contracts (IPaintPlugin, IPluginRegistry, PanelDescriptor, IEditorServices)
│
└── plugins/
    ├── PaintSamples.Effects/              ← net9.0 plugin: Spray tool + Sepia/Vignette filters
    └── PaintSamples.PalettePanel/         ← Uno net9.0-desktop plugin: swatch palette panel
```

## Plugin system (planned)

Plugins are .NET assemblies dropped into a `plugins/` folder and loaded at startup via an isolated
`AssemblyLoadContext` per plugin. A plugin can contribute:

- **Tools** — new drawing tools that receive pointer/pressure events on the canvas.
- **Filters** — image effects run over a layer/selection via SkiaSharp.
- **Panels** — dockable UI panels (e.g. a custom color picker or brush settings).

A plugin references only `Paint.Plugins.Abstractions` (with `<Private>false</Private>` and
`<ExcludeAssets>runtime</ExcludeAssets>` so the contract type identity is shared with the host), and
sets `<EnableDynamicLoading>true</EnableDynamicLoading>` so its `.deps.json` is generated.

## Notes / known constraints

- **Pen pressure** on Linux/X11 depends on the tablet driver exposing it through X input; it is not
  guaranteed and should be verified on real hardware. Mouse input reports a constant pressure (0.5).
- Targets `.NET 9` because that is what is installed; switch the TFM to `net10.0-desktop` if you
  upgrade the SDK.
