using SkiaSharp;

namespace Paint.Plugins.Abstractions;

/// <summary>
/// A minimal, UI-framework-free surface plugins can use to interact with the live editor — read and
/// set the active colors, and request a repaint. Handed to plugins via
/// <see cref="IPluginRegistry.Editor"/>. Panels (e.g. a swatch palette) use this to affect the
/// canvas without depending on the host's concrete types.
/// </summary>
public interface IEditorServices
{
    SKColor PrimaryColor { get; set; }
    SKColor SecondaryColor { get; set; }

    /// <summary>Ask the canvas to repaint.</summary>
    void RequestRepaint();
}
