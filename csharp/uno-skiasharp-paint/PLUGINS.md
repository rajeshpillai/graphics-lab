# Writing plugins for uno-skiasharp-paint

Plugins are ordinary .NET assemblies dropped into the app's `plugins/` folder. At startup the host
scans that folder, loads each plugin in an **isolated `AssemblyLoadContext`**, finds every public
`IPaintPlugin` implementation, and calls `Initialize` so the plugin can contribute **tools**,
**filters** and **panels**.

## The contract

Everything a plugin needs lives in **`Paint.Plugins.Abstractions`** (which references
`Paint.Core` for the document/tool/filter model):

```csharp
public interface IPaintPlugin
{
    string Name { get; }
    string Author { get; }
    Version Version { get; }
    void Initialize(IPluginRegistry registry);
}

public interface IPluginRegistry
{
    HostInfo Host { get; }            // app name + version
    IEditorServices Editor { get; }   // live colors + repaint, for interactive panels
    void RegisterTool(ITool tool);
    void RegisterFilter(IFilter filter);
    void RegisterPanel(PanelDescriptor panel);
    void Log(string message);
}
```

- **`ITool`** (`Paint.Core.Tools`) — receives `PointerInput` (position + pressure) and paints into
  the active layer using the `ToolContext` stroke/undo lifecycle.
- **`IFilter`** (`Paint.Core.Filters`) — `SKBitmap Apply(SKBitmap source)`; the host wraps the
  result in an undoable command.
- **`PanelDescriptor`** — a dockable panel whose `ViewFactory` returns the panel's UI control as
  `object` (the host casts it to a Uno `UIElement`).

## Project setup (the important bits)

A plugin project must keep the **shared** assemblies out of its own output so types unify with the
host across the load-context boundary:

```xml
<PropertyGroup>
  <EnableDynamicLoading>true</EnableDynamicLoading> <!-- emits .deps.json -->
</PropertyGroup>

<ItemGroup>
  <ProjectReference Include="..\..\Paint.Core\Paint.Core.csproj"
                    Private="false" ExcludeAssets="runtime" />
  <ProjectReference Include="..\..\Paint.Plugins.Abstractions\Paint.Plugins.Abstractions.csproj"
                    Private="false" ExcludeAssets="runtime" />
  <!-- SkiaSharp shared with the host: -->
  <PackageReference Include="SkiaSharp" PrivateAssets="all" ExcludeAssets="runtime" />
</ItemGroup>
```

The host's `PluginLoadContext` additionally forces **any** assembly the host has already loaded
(the Uno/WinUI stack, SkiaSharp, the contracts) to resolve to the host's single copy — so even a
UI-bearing plugin's controls are the same types the host renders.

- A **tools/filters-only** plugin is a plain `Microsoft.NET.Sdk` library targeting `net9.0`
  (see [`plugins/PaintSamples.Effects`](plugins/PaintSamples.Effects)).
- A **panel/UI** plugin uses `Sdk="Uno.Sdk"` and targets `net9.0-desktop` so it can build real
  controls (see [`plugins/PaintSamples.PalettePanel`](plugins/PaintSamples.PalettePanel)).

## Minimal example

```csharp
public sealed class MyPlugin : IPaintPlugin
{
    public string Name => "My Plugin";
    public string Author => "me";
    public Version Version => new(1, 0, 0);

    public void Initialize(IPluginRegistry registry)
    {
        registry.RegisterFilter(new MyFilter());
        registry.RegisterTool(new MyTool());
    }
}
```

## Deploying

Build the plugin, then copy its `<name>.dll` + `<name>.deps.json` into
`Paint/bin/<Config>/net9.0-desktop/plugins/<name>/`. The [`run.sh`](run.sh) script does this for the
two bundled samples — add a `stage_plugin` line for your own.

## The bundled samples

| Plugin | Kind | Contributes |
|--------|------|-------------|
| `PaintSamples.Effects` | `net9.0` library | **Spray** tool, **Sepia** + **Vignette** filters |
| `PaintSamples.PalettePanel` | Uno `net9.0-desktop` library | **Plugin Palette** dockable swatch panel |
