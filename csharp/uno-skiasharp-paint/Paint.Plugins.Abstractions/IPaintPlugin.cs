namespace Paint.Plugins.Abstractions;

/// <summary>
/// Entry point a plugin assembly exposes. The host discovers concrete, public, parameterless
/// implementations of this interface in each plugin DLL, instantiates them, and calls
/// <see cref="Initialize"/> once with a registry the plugin uses to contribute tools, filters and
/// panels.
/// </summary>
public interface IPaintPlugin
{
    /// <summary>Human-readable plugin name.</summary>
    string Name { get; }

    /// <summary>Plugin author / vendor.</summary>
    string Author { get; }

    /// <summary>Plugin version.</summary>
    Version Version { get; }

    /// <summary>Register the plugin's contributions with the host.</summary>
    void Initialize(IPluginRegistry registry);
}
