using SkiaSharp;

namespace Paint.Core.Tools.BuiltIn;

/// <summary>
/// Moves the entire active layer's pixels by dragging. The pre-drag pixels are captured and
/// re-stamped at the current offset each move, then committed as a single undoable edit on release.
/// </summary>
public sealed class MoveTool : ITool
{
    private SKBitmap? _original;
    private SKPoint _start;
    private bool _dragging;

    public string Id => "move";
    public string Name => "Move";
    public string? IconGlyph => ""; // open-with / move

    public void OnPointerDown(ToolContext context, PointerInput input)
    {
        var layer = context.ActiveLayer;
        if (layer is null || layer.IsLocked) return;
        if (!context.BeginStroke()) return;

        _original = layer.Bitmap.Copy();
        _start = input.Position;
        _dragging = true;
    }

    public void OnPointerMove(ToolContext context, PointerInput input)
    {
        if (!_dragging || _original is null) return;
        var layer = context.ActiveLayer;
        if (layer is null) return;

        float dx = input.Position.X - _start.X;
        float dy = input.Position.Y - _start.Y;

        using (var canvas = layer.CreateCanvas())
        {
            canvas.Clear(SKColors.Transparent);
            canvas.DrawBitmap(_original, dx, dy);
        }
        layer.RaiseContentChanged();
        context.RequestRepaint();
    }

    public void OnPointerUp(ToolContext context, PointerInput input)
    {
        if (!_dragging)
            return;
        _dragging = false;
        _original?.Dispose();
        _original = null;

        // The whole layer may have changed; mark the full layer dirty.
        var layer = context.ActiveLayer;
        if (layer is not null)
            context.AccumulateDirty(new SKRect(0, 0, layer.Width, layer.Height));
        context.CommitStroke(Name);
    }

    public void OnCancel(ToolContext context)
    {
        _dragging = false;
        _original?.Dispose();
        _original = null;
        context.CancelStroke();
        context.RequestRepaint();
    }
}
