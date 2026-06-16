using Paint.Core.Filters;
using SkiaSharp;

namespace PaintSamples.Effects;

/// <summary>Sample plugin filter: warm sepia tone via a color matrix.</summary>
public sealed class SepiaFilter : IFilter
{
    public string Id => "sample.sepia";
    public string Name => "Sepia (plugin)";
    public string? Category => "Plugin";

    public SKBitmap Apply(SKBitmap source)
    {
        var m = new float[]
        {
            0.393f, 0.769f, 0.189f, 0, 0,
            0.349f, 0.686f, 0.168f, 0, 0,
            0.272f, 0.534f, 0.131f, 0, 0,
            0,      0,      0,      1, 0,
        };
        using var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(m) };
        var info = new SKImageInfo(source.Width, source.Height, source.ColorType, source.AlphaType);
        var result = new SKBitmap(info);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, 0, 0, paint);
        return result;
    }
}

/// <summary>Sample plugin filter: darken the edges with a radial vignette.</summary>
public sealed class VignetteFilter : IFilter
{
    public string Id => "sample.vignette";
    public string Name => "Vignette (plugin)";
    public string? Category => "Plugin";

    public SKBitmap Apply(SKBitmap source)
    {
        var info = new SKImageInfo(source.Width, source.Height, source.ColorType, source.AlphaType);
        var result = new SKBitmap(info);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, 0, 0);

        var center = new SKPoint(source.Width / 2f, source.Height / 2f);
        float maxRadius = MathF.Sqrt(center.X * center.X + center.Y * center.Y);

        using var shader = SKShader.CreateRadialGradient(
            center,
            maxRadius,
            new[] { new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 160) },
            new[] { 0.55f, 1f },
            SKShaderTileMode.Clamp);

        // Multiply darkening only where the layer is opaque.
        using var paint = new SKPaint
        {
            Shader = shader,
            BlendMode = SKBlendMode.SrcATop,
        };
        canvas.DrawRect(new SKRect(0, 0, source.Width, source.Height), paint);
        return result;
    }
}
