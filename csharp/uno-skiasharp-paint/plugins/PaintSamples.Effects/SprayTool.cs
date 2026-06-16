using Paint.Core.Tools;
using SkiaSharp;

namespace PaintSamples.Effects;

/// <summary>
/// Sample plugin tool: an airbrush that scatters small dots within the brush radius. Demonstrates a
/// plugin contributing a fully functional <see cref="ITool"/> that uses the host's stroke/undo
/// lifecycle.
/// </summary>
public sealed class SprayTool : ITool
{
    private readonly Random _rng = new(12345);
    private SKCanvas? _canvas;
    private bool _active;

    public string Id => "sample.spray";
    public string Name => "Spray (plugin)";
    public string? IconGlyph => ""; // sparkle-ish glyph

    public void OnPointerDown(ToolContext context, PointerInput input)
    {
        if (!context.BeginStroke()) return;
        _canvas = context.CreateClippedLayerCanvas();
        if (_canvas is null) { context.CancelStroke(); return; }
        _active = true;
        Spray(context, input);
    }

    public void OnPointerMove(ToolContext context, PointerInput input)
    {
        if (_active) Spray(context, input);
    }

    public void OnPointerUp(ToolContext context, PointerInput input)
    {
        if (_active && _canvas is not null)
            Spray(context, input);
        _canvas?.Dispose();
        _canvas = null;
        _active = false;
        context.CommitStroke(Name);
    }

    public void OnCancel(ToolContext context)
    {
        _canvas?.Dispose();
        _canvas = null;
        _active = false;
        context.CancelStroke();
    }

    private void Spray(ToolContext context, PointerInput input)
    {
        if (_canvas is null) return;
        float radius = MathF.Max(2f, context.Brush.Size * 0.5f);
        int density = (int)MathF.Max(4f, radius * 0.6f);
        float dotAlpha = context.Brush.Flow * input.EffectivePressure;

        var color = context.PrimaryColor.WithAlpha((byte)(Math.Clamp(dotAlpha, 0.05f, 1f) * 255));
        using var paint = new SKPaint { Color = color, IsAntialias = true };

        for (int i = 0; i < density; i++)
        {
            // Uniform random point inside the disc.
            float a = (float)(_rng.NextDouble() * Math.PI * 2);
            float r = radius * MathF.Sqrt((float)_rng.NextDouble());
            var p = new SKPoint(input.Position.X + MathF.Cos(a) * r, input.Position.Y + MathF.Sin(a) * r);
            _canvas.DrawCircle(p, 1.1f, paint);
        }

        context.AccumulateDirty(new SKRect(
            input.Position.X - radius, input.Position.Y - radius,
            input.Position.X + radius, input.Position.Y + radius));
        context.ActiveLayer?.RaiseContentChanged();
        context.RequestRepaint();
    }
}
