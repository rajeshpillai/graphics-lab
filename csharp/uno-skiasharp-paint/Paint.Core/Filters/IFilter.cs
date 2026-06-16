using SkiaSharp;

namespace Paint.Core.Filters;

/// <summary>
/// An image effect applied to a layer's pixels. Built-in and plugin filters implement this. The
/// host invokes <see cref="Apply"/> with the current layer pixels and replaces the layer with the
/// result inside an undoable command.
/// </summary>
public interface IFilter
{
    /// <summary>Stable id, unique across built-ins and plugins (e.g. "invert", "acme.vignette").</summary>
    string Id { get; }

    /// <summary>Display name shown in the Filters menu.</summary>
    string Name { get; }

    /// <summary>Optional grouping label (e.g. "Color", "Blur"), may be null.</summary>
    string? Category { get; }

    /// <summary>
    /// Produce a new bitmap from <paramref name="source"/> (the current layer pixels, document-sized,
    /// premultiplied BGRA8888). Must not mutate <paramref name="source"/>. Return a new bitmap of the
    /// same dimensions.
    /// </summary>
    SKBitmap Apply(SKBitmap source);
}
