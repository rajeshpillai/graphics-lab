using System.Reflection;
using Paint.Core.Filters;
using Paint.Core.Tools;
using Paint.Editing;
using Paint.Plugins.Abstractions;

namespace Paint.Plugins;

/// <summary>Diagnostics about a plugin load attempt, surfaced in the UI / log.</summary>
public sealed record PluginLoadResult(string File, string? Name, bool Success, string? Error,
    int Tools, int Filters, int Panels);

/// <summary>
/// Discovers and loads plugin assemblies from a folder, instantiates their <see cref="IPaintPlugin"/>
/// implementations in isolated load contexts, and lets them register tools/filters/panels into the
/// <see cref="EditorSession"/> via an <see cref="IPluginRegistry"/>.
/// </summary>
public sealed class PluginHost
{
    private readonly EditorSession _session;
    private readonly HostInfo _hostInfo;
    private readonly Action<string> _log;

    public PluginHost(EditorSession session, HostInfo hostInfo, Action<string>? log = null)
    {
        _session = session;
        _hostInfo = hostInfo;
        _log = log ?? (_ => { });
    }

    public List<PluginLoadResult> Results { get; } = new();

    /// <summary>
    /// Scan <paramref name="pluginsRoot"/> for plugin DLLs. Layout: either DLLs directly in the
    /// folder, or one subfolder per plugin containing its DLL (preferred, keeps deps together).
    /// </summary>
    public void LoadFrom(string pluginsRoot)
    {
        if (!Directory.Exists(pluginsRoot))
        {
            _log($"Plugins folder not found: {pluginsRoot}");
            return;
        }

        foreach (var dll in EnumeratePluginDlls(pluginsRoot))
            LoadAssembly(dll);
    }

    private static IEnumerable<string> EnumeratePluginDlls(string root)
    {
        foreach (var dll in Directory.EnumerateFiles(root, "*.dll", SearchOption.TopDirectoryOnly))
            yield return dll;

        foreach (var dir in Directory.EnumerateDirectories(root))
        {
            var name = Path.GetFileName(dir);
            var candidate = Path.Combine(dir, name + ".dll");
            if (File.Exists(candidate))
            {
                yield return candidate;
                continue;
            }
            foreach (var dll in Directory.EnumerateFiles(dir, "*.dll", SearchOption.TopDirectoryOnly))
                yield return dll;
        }
    }

    private void LoadAssembly(string dllPath)
    {
        var fileName = Path.GetFileName(dllPath);
        try
        {
            var ctx = new PluginLoadContext(dllPath);
            var asm = ctx.LoadFromAssemblyName(new AssemblyName(Path.GetFileNameWithoutExtension(dllPath)));

            var pluginTypes = asm.GetTypes()
                .Where(t => typeof(IPaintPlugin).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false });

            bool any = false;
            foreach (var type in pluginTypes)
            {
                any = true;
                if (Activator.CreateInstance(type) is not IPaintPlugin plugin) continue;

                var registry = new PluginRegistry(_session, _hostInfo, _log);
                plugin.Initialize(registry);

                Results.Add(new PluginLoadResult(fileName, plugin.Name, true, null,
                    registry.ToolCount, registry.FilterCount, registry.PanelCount));
                _log($"Loaded plugin '{plugin.Name}' v{plugin.Version} by {plugin.Author} " +
                     $"({registry.ToolCount} tools, {registry.FilterCount} filters, {registry.PanelCount} panels)");
            }

            if (!any)
                Results.Add(new PluginLoadResult(fileName, null, false, "No IPaintPlugin implementation found", 0, 0, 0));
        }
        catch (Exception ex)
        {
            Results.Add(new PluginLoadResult(fileName, null, false, ex.Message, 0, 0, 0));
            _log($"Failed to load '{fileName}': {ex.Message}");
        }
    }

    /// <summary>Collects a single plugin's registrations into the session.</summary>
    private sealed class PluginRegistry : IPluginRegistry
    {
        private readonly EditorSession _session;
        private readonly Action<string> _log;

        public PluginRegistry(EditorSession session, HostInfo host, Action<string> log)
        {
            _session = session;
            Host = host;
            _log = log;
            Editor = new EditorServices(session);
        }

        public HostInfo Host { get; }
        public IEditorServices Editor { get; }
        public int ToolCount { get; private set; }
        public int FilterCount { get; private set; }
        public int PanelCount { get; private set; }

        public void RegisterTool(ITool tool)
        {
            _session.Tools.Add(tool);
            ToolCount++;
        }

        public void RegisterFilter(IFilter filter)
        {
            _session.Filters.Add(filter);
            FilterCount++;
        }

        public void RegisterPanel(PanelDescriptor panel)
        {
            _session.Panels.Add(panel);
            PanelCount++;
        }

        public void Log(string message) => _log(message);
    }

    /// <summary>Adapts <see cref="EditorSession"/> to the plugin-facing <see cref="IEditorServices"/>.</summary>
    private sealed class EditorServices : IEditorServices
    {
        private readonly EditorSession _session;
        public EditorServices(EditorSession session) => _session = session;

        public SkiaSharp.SKColor PrimaryColor
        {
            get => _session.PrimaryColor;
            set => _session.PrimaryColor = value;
        }

        public SkiaSharp.SKColor SecondaryColor
        {
            get => _session.SecondaryColor;
            set => _session.SecondaryColor = value;
        }

        public void RequestRepaint() => _session.Context.RequestRepaint();
    }
}
