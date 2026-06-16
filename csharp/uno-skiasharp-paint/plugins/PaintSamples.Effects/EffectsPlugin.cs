using Paint.Plugins.Abstractions;

namespace PaintSamples.Effects;

/// <summary>
/// Sample plugin entry point. The host discovers this type in the plugin DLL, instantiates it, and
/// calls <see cref="Initialize"/> to let it contribute a tool and two filters.
/// </summary>
public sealed class EffectsPlugin : IPaintPlugin
{
    public string Name => "Sample Effects";
    public string Author => "graphics-labs";
    public Version Version => new(1, 0, 0);

    public void Initialize(IPluginRegistry registry)
    {
        registry.Log($"{Name} initializing against {registry.Host.AppName} v{registry.Host.AppVersion}");

        registry.RegisterTool(new SprayTool());
        registry.RegisterFilter(new SepiaFilter());
        registry.RegisterFilter(new VignetteFilter());
    }
}
