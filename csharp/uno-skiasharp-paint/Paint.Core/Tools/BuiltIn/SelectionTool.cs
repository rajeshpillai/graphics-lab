using SkiaSharp;

namespace Paint.Core.Tools.BuiltIn;

public enum SelectionShape { Rectangle, Ellipse }

/// <summary>
/// Rectangular / elliptical marquee selection. Dragging defines the selection; a click without a
/// drag (or Escape) clears it. The selection constrains subsequent painting and filters.
/// </summary>
public sealed class SelectionTool : ITool
{
    private readonly SelectionShape _shape;
    private SKPoint _start;
    private SKPoint _current;
    private bool _dragging;

    public SelectionTool(SelectionShape shape) => _shape = shape;

    public string Id => _shape == SelectionShape.Ellipse ? "select.ellipse" : "select.rect";
    public string Name => _shape == SelectionShape.Ellipse ? "Ellipse Select" : "Rect Select";
    public string? IconGlyph => _shape == SelectionShape.Ellipse ? "" : "";

    public void OnPointerDown(ToolContext context, PointerInput input)
    {
        _start = input.Position;
        _current = input.Position;
        _dragging = true;
    }

    public void OnPointerMove(ToolContext context, PointerInput input)
    {
        if (!_dragging) return;
        _current = input.Position;
        context.RequestRepaint();
    }

    public void OnPointerUp(ToolContext context, PointerInput input)
    {
        if (!_dragging) return;
        _dragging = false;
        _current = input.Position;

        var rect = Rect();
        if (rect.Width < 2 || rect.Height < 2)
        {
            context.Selection.Clear();
        }
        else if (_shape == SelectionShape.Ellipse)
        {
            context.Selection.SetEllipse(rect);
        }
        else
        {
            context.Selection.SetRectangle(rect);
        }
        context.RequestRepaint();
    }

    public void OnCancel(ToolContext context)
    {
        _dragging = false;
        context.Selection.Clear();
        context.RequestRepaint();
    }

    public void DrawOverlay(ToolContext context, SKCanvas canvas)
    {
        if (!_dragging) return;
        using var paint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = SKColors.Black,
            StrokeWidth = 1,
            IsAntialias = false,
            PathEffect = SKPathEffect.CreateDash(new[] { 4f, 4f }, 0),
        };
        var r = Rect();
        if (_shape == SelectionShape.Ellipse) canvas.DrawOval(r, paint);
        else canvas.DrawRect(r, paint);
    }

    private SKRect Rect() => new(
        MathF.Min(_start.X, _current.X),
        MathF.Min(_start.Y, _current.Y),
        MathF.Max(_start.X, _current.X),
        MathF.Max(_start.Y, _current.Y));
}
