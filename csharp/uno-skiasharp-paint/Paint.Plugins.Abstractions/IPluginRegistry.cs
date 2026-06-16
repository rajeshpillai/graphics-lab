using Paint.Core.Filters;
using Paint.Core.Tools;

namespace Paint.Plugins.Abstractions;

/// <summary>
/// The registration surface handed to a plugin during <see cref="IPaintPlugin.Initialize"/>. A
/// plugin contributes tools, filters and panels through these methods. The host owns the resulting
/// registrations and surfaces them in the UI.
/// </summary>
public interface IPluginRegistry
{
    /// <summary>Information about the host (version, app name) for compatibility checks.</summary>
    HostInfo Host { get; }

    /// <summary>Live editor services (active colors, repaint) for interactive plugins.</summary>
    IEditorServices Editor { get; }

    /// <summary>Register a drawing tool. It appears in the toolbar.</summary>
    void RegisterTool(ITool tool);

    /// <summary>Register an image filter. It appears in the Filters menu.</summary>
    void RegisterFilter(IFilter filter);

    /// <summary>Register a dockable panel.</summary>
    void RegisterPanel(PanelDescriptor panel);

    /// <summary>Write a line to the host's plugin log/console (for diagnostics).</summary>
    void Log(string message);
}

/// <summary>Minimal host metadata exposed to plugins.</summary>
public sealed record HostInfo(string AppName, Version AppVersion);
