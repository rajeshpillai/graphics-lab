using Paint.Core.Model;
using SkiaSharp;

namespace Paint.Core.History;

/// <summary>
/// Reversible edit to a rectangular region of a single layer's pixels. Stores the "before" and
/// "after" pixels of just the dirty rectangle, keeping memory proportional to the edited area
/// rather than the whole layer.
/// </summary>
public sealed class RasterEditCommand : IUndoableCommand
{
    private readonly Layer _layer;
    private readonly SKRectI _rect;
    private readonly SKBitmap _before;
    private readonly SKBitmap _after;

    private RasterEditCommand(Layer layer, SKRectI rect, SKBitmap before, SKBitmap after, string label)
    {
        _layer = layer;
        _rect = rect;
        _before = before;
        _after = after;
        Label = label;
    }

    public string Label { get; }

    /// <summary>
    /// Build a command from a full-layer "before" snapshot taken at the start of the edit and the
    /// layer's current (post-edit) pixels, cropping both to <paramref name="dirtyRect"/>. Returns
    /// null when the dirty rect is empty (nothing actually changed).
    /// </summary>
    public static RasterEditCommand? Capture(Layer layer, SKBitmap beforeFullLayer, SKRectI dirtyRect, string label)
    {
        dirtyRect = SKRectI.Intersect(dirtyRect, new SKRectI(0, 0, layer.Width, layer.Height));
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
            return null;

        var before = CropFrom(beforeFullLayer, dirtyRect);
        var after = layer.SnapshotRegion(dirtyRect);
        return new RasterEditCommand(layer, dirtyRect, before, after, label);
    }

    private static SKBitmap CropFrom(SKBitmap source, SKRectI rect)
    {
        var crop = new SKBitmap(new SKImageInfo(rect.Width, rect.Height, source.ColorType, source.AlphaType));
        using var canvas = new SKCanvas(crop);
        canvas.DrawBitmap(source, rect, new SKRect(0, 0, rect.Width, rect.Height));
        return crop;
    }

    public void Undo() => _layer.RestoreRegion(_rect, _before);
    public void Redo() => _layer.RestoreRegion(_rect, _after);

    public void Dispose()
    {
        _before.Dispose();
        _after.Dispose();
    }
}
