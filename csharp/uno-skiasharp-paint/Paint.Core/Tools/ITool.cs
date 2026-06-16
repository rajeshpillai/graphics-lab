using SkiaSharp;

namespace Paint.Core.Tools;

/// <summary>
/// A drawing/editing tool. The editor routes pointer events to the active tool. Built-in tools and
/// plugin tools both implement this. A tool may paint directly into the active layer (using the
/// <see cref="ToolContext"/> stroke lifecycle) and may draw a transient preview/overlay that is not
/// part of the document (e.g. a shape rubber-band).
/// </summary>
public interface ITool
{
    /// <summary>Stable id, unique across built-ins and plugins (e.g. "brush", "acme.spray").</summary>
    string Id { get; }

    /// <summary>Display name shown in the toolbar.</summary>
    string Name { get; }

    /// <summary>Optional icon glyph (Material Symbols / Segoe MDL2 code point), may be null.</summary>
    string? IconGlyph { get; }

    void OnPointerDown(ToolContext context, PointerInput input);
    void OnPointerMove(ToolContext context, PointerInput input);
    void OnPointerUp(ToolContext context, PointerInput input);

    /// <summary>Called if the gesture is cancelled (e.g. tool switch, Escape).</summary>
    void OnCancel(ToolContext context);

    /// <summary>
    /// Draw a transient overlay (selection marquee, shape preview, brush outline) on top of the
    /// composited document, in document coordinates. Default: nothing.
    /// </summary>
    void DrawOverlay(ToolContext context, SKCanvas canvas)
    {
    }
}
