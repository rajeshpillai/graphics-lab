using SkiaSharp;

namespace Paint.Core.Tools.BuiltIn;

public enum ShapeKind { Line, Rectangle, Ellipse }

/// <summary>
/// Draws a line, rectangle or ellipse. Shows a live rubber-band preview as an overlay while
/// dragging and only commits pixels to the layer on release. Hold Shift to constrain
/// (square/circle, or 45° line).
/// </summary>
public sealed class ShapeTool : ITool
{
    private readonly ShapeKind _kind;
    private SKPoint _start;
    private SKPoint _current;
    private bool _dragging;
    private bool _fill;

    public ShapeTool(ShapeKind kind)
    {
        _kind = kind;
    }

    public string Id => _kind switch
    {
        ShapeKind.Line => "shape.line",
        ShapeKind.Rectangle => "shape.rect",
        ShapeKind.Ellipse => "shape.ellipse",
        _ => "shape",
    };

    public string Name => _kind switch
    {
        ShapeKind.Line => "Line",
        ShapeKind.Rectangle => "Rectangle",
        ShapeKind.Ellipse => "Ellipse",
        _ => "Shape",
    };

    public string? IconGlyph => _kind switch
    {
        ShapeKind.Line => "",
        ShapeKind.Rectangle => "",
        ShapeKind.Ellipse => "",
        _ => null,
    };

    /// <summary>When true, rectangle/ellipse are filled with the primary color instead of stroked.</summary>
    public bool Fill
    {
        get => _fill;
        set => _fill = value;
    }

    public void OnPointerDown(ToolContext context, PointerInput input)
    {
        if (context.ActiveLayer is null || context.ActiveLayer.IsLocked) return;
        _start = input.Position;
        _current = input.Position;
        _dragging = true;
        context.RequestRepaint();
    }

    public void OnPointerMove(ToolContext context, PointerInput input)
    {
        if (!_dragging) return;
        _current = Constrain(input);
        context.RequestRepaint();
    }

    public void OnPointerUp(ToolContext context, PointerInput input)
    {
        if (!_dragging) return;
        _current = Constrain(input);
        _dragging = false;

        if (!context.BeginStroke())
            return;

        var canvas = context.CreateClippedLayerCanvas();
        if (canvas is null)
        {
            context.CancelStroke();
            return;
        }

        using (canvas)
        using (var paint = BuildPaint(context, forPreview: false))
        {
            DrawShape(canvas, paint);
        }

        context.AccumulateDirty(PreviewBounds(context));
        context.ActiveLayer?.RaiseContentChanged();
        context.CommitStroke(Name);
    }

    public void OnCancel(ToolContext context)
    {
        _dragging = false;
        context.RequestRepaint();
    }

    public void DrawOverlay(ToolContext context, SKCanvas canvas)
    {
        if (!_dragging) return;
        using var paint = BuildPaint(context, forPreview: true);
        DrawShape(canvas, paint);
    }

    private SKPoint Constrain(PointerInput input)
    {
        var p = input.Position;
        if (!input.HasModifier(InputModifiers.Shift)) return p;

        float dx = p.X - _start.X;
        float dy = p.Y - _start.Y;
        if (_kind == ShapeKind.Line)
        {
            // Snap to nearest 45°.
            float angle = MathF.Atan2(dy, dx);
            float snapped = MathF.Round(angle / (MathF.PI / 4)) * (MathF.PI / 4);
            float len = MathF.Sqrt(dx * dx + dy * dy);
            return new SKPoint(_start.X + MathF.Cos(snapped) * len, _start.Y + MathF.Sin(snapped) * len);
        }

        // Square / circle: equalize extents, preserving drag direction.
        float size = MathF.Max(MathF.Abs(dx), MathF.Abs(dy));
        return new SKPoint(_start.X + MathF.CopySign(size, dx), _start.Y + MathF.CopySign(size, dy));
    }

    private SKPaint BuildPaint(ToolContext context, bool forPreview)
    {
        bool fill = _fill && _kind != ShapeKind.Line;
        var color = context.PrimaryColor;
        if (forPreview)
            color = color.WithAlpha((byte)(color.Alpha * 0.85f));

        return new SKPaint
        {
            Color = color,
            IsAntialias = true,
            Style = fill ? SKPaintStyle.Fill : SKPaintStyle.Stroke,
            StrokeWidth = MathF.Max(1f, context.Brush.Size * 0.5f),
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
        };
    }

    private void DrawShape(SKCanvas canvas, SKPaint paint)
    {
        switch (_kind)
        {
            case ShapeKind.Line:
                canvas.DrawLine(_start, _current, paint);
                break;
            case ShapeKind.Rectangle:
                canvas.DrawRect(Rect(), paint);
                break;
            case ShapeKind.Ellipse:
                canvas.DrawOval(Rect(), paint);
                break;
        }
    }

    private SKRect Rect() => new SKRect(
        MathF.Min(_start.X, _current.X),
        MathF.Min(_start.Y, _current.Y),
        MathF.Max(_start.X, _current.X),
        MathF.Max(_start.Y, _current.Y));

    private SKRect PreviewBounds(ToolContext context)
    {
        float pad = MathF.Max(1f, context.Brush.Size);
        var r = _kind == ShapeKind.Line
            ? new SKRect(MathF.Min(_start.X, _current.X), MathF.Min(_start.Y, _current.Y),
                         MathF.Max(_start.X, _current.X), MathF.Max(_start.Y, _current.Y))
            : Rect();
        return SKRect.Inflate(r, pad, pad);
    }
}
