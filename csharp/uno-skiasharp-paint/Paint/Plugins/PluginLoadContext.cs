using System.Reflection;
using System.Runtime.Loader;

namespace Paint.Plugins;

/// <summary>
/// Isolated load context for a single plugin assembly. Each plugin gets its own context so plugins
/// may carry their own dependency versions. Assemblies the host already provides — notably
/// Paint.Core and Paint.Plugins.Abstractions (referenced by the plugin with copy-local disabled) —
/// are NOT found by the resolver and therefore fall back to the default context, which keeps the
/// contract type identity shared between host and plugin.
/// </summary>
internal sealed class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;

    public PluginLoadContext(string pluginPath)
        : base(name: $"plugin:{Path.GetFileNameWithoutExtension(pluginPath)}", isCollectible: false)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        // Any assembly the host already has loaded (the contracts, SkiaSharp, the whole Uno/WinUI
        // stack) must resolve to the host's single copy so types unify across the context boundary.
        // Returning null defers to the Default context, which serves the already-loaded assembly.
        if (assemblyName.Name is { } name &&
            Default.Assemblies.Any(a => string.Equals(a.GetName().Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
    }
}
