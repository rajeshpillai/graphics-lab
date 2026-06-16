using SkiaSharp;

namespace Paint.Core.Filters;

/// <summary>Helpers shared by the built-in filters.</summary>
internal static class FilterUtil
{
    /// <summary>Run a Skia color filter / image filter over the source into a fresh bitmap.</summary>
    public static SKBitmap WithPaint(SKBitmap source, SKPaint paint)
    {
        var info = new SKImageInfo(source.Width, source.Height, source.ColorType, source.AlphaType);
        var result = new SKBitmap(info);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, 0, 0, paint);
        return result;
    }
}

public sealed class InvertFilter : IFilter
{
    public string Id => "invert";
    public string Name => "Invert Colors";
    public string? Category => "Color";

    public SKBitmap Apply(SKBitmap source)
    {
        // Invert RGB, keep alpha.
        var m = new float[]
        {
            -1, 0, 0, 0, 1,
            0, -1, 0, 0, 1,
            0, 0, -1, 0, 1,
            0, 0, 0, 1, 0,
        };
        using var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(m) };
        return FilterUtil.WithPaint(source, paint);
    }
}

public sealed class GrayscaleFilter : IFilter
{
    public string Id => "grayscale";
    public string Name => "Grayscale";
    public string? Category => "Color";

    public SKBitmap Apply(SKBitmap source)
    {
        const float r = 0.299f, g = 0.587f, b = 0.114f;
        var m = new float[]
        {
            r, g, b, 0, 0,
            r, g, b, 0, 0,
            r, g, b, 0, 0,
            0, 0, 0, 1, 0,
        };
        using var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(m) };
        return FilterUtil.WithPaint(source, paint);
    }
}

public sealed class BrightnessContrastFilter : IFilter
{
    private readonly float _brightness; // -1..1
    private readonly float _contrast;   // 0..2 (1 = no change)

    public BrightnessContrastFilter(float brightness = 0.1f, float contrast = 1.1f)
    {
        _brightness = brightness;
        _contrast = contrast;
    }

    public string Id => "brightness-contrast";
    public string Name => "Brighten";
    public string? Category => "Color";

    public SKBitmap Apply(SKBitmap source)
    {
        float c = _contrast;
        float t = (0.5f - 0.5f * c + _brightness);
        var m = new float[]
        {
            c, 0, 0, 0, t,
            0, c, 0, 0, t,
            0, 0, c, 0, t,
            0, 0, 0, 1, 0,
        };
        using var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(m) };
        return FilterUtil.WithPaint(source, paint);
    }
}

public sealed class GaussianBlurFilter : IFilter
{
    private readonly float _sigma;

    public GaussianBlurFilter(float sigma = 3f) => _sigma = sigma;

    public string Id => "gaussian-blur";
    public string Name => "Gaussian Blur";
    public string? Category => "Blur";

    public SKBitmap Apply(SKBitmap source)
    {
        using var paint = new SKPaint { ImageFilter = SKImageFilter.CreateBlur(_sigma, _sigma) };
        return FilterUtil.WithPaint(source, paint);
    }
}
