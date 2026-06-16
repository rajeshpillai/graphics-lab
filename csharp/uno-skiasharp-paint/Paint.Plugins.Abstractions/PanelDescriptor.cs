namespace Paint.Plugins.Abstractions;

/// <summary>Where a plugin panel prefers to dock in the app shell.</summary>
public enum PanelDock
{
    Left,
    Right,
    Bottom,
}

/// <summary>
/// Describes a dockable panel contributed by a plugin. The <see cref="ViewFactory"/> returns the
/// panel's UI control as <see cref="object"/> so this contract stays free of any UI-framework
/// dependency; the host casts the result to its framework element type (a Uno
/// <c>FrameworkElement</c>). A plugin that ships panels references Uno itself to build the control.
/// </summary>
public sealed class PanelDescriptor
{
    public PanelDescriptor(string id, string title, Func<object> viewFactory, PanelDock dock = PanelDock.Right)
    {
        Id = id;
        Title = title;
        ViewFactory = viewFactory;
        Dock = dock;
    }

    /// <summary>Stable id, unique across plugins (e.g. "acme.swatches").</summary>
    public string Id { get; }

    /// <summary>Header text shown on the panel.</summary>
    public string Title { get; }

    /// <summary>Preferred docking location.</summary>
    public PanelDock Dock { get; }

    /// <summary>Factory that creates the panel's view (a UI control). Invoked by the host.</summary>
    public Func<object> ViewFactory { get; }
}
