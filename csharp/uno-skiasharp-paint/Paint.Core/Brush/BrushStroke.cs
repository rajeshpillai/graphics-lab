using Paint.Core.Tools;
using SkiaSharp;

namespace Paint.Core.Brush;

/// <summary>
/// A single brush/eraser stroke in progress. Stamps soft round "dabs" along the pointer path at a
/// fixed spacing, with radius/opacity optionally modulated by pen pressure. This is a simplified,
/// SkiaSharp-native take on libmypaint's dab-based model (no per-pixel 15-bit pipeline; we lean on
/// Skia's compositing instead).
/// </summary>
public sealed class BrushStroke
{
    private readonly BrushSettings _settings;
    private readonly SKColor _color;
    private readonly bool _erase;

    private SKPoint _last;
    private float _lastPressure;
    private float _carry; // leftover distance from the previous segment, for even spacing
    private bool _started;

    public BrushStroke(BrushSettings settings, SKColor color, bool erase)
    {
        _settings = settings;
        _color = color;
        _erase = erase;
    }

    /// <summary>Accumulated bounds of everything stamped so far (document coords).</summary>
    public SKRect DirtyBounds { get; private set; } = SKRect.Empty;

    /// <summary>Stamp the first dab at the stroke's start.</summary>
    public void Begin(SKCanvas canvas, SKPoint p, float pressure)
    {
        _last = p;
        _lastPressure = pressure;
        _carry = 0f;
        _started = true;
        Stamp(canvas, p, pressure);
    }

    /// <summary>Stamp dabs along the segment from the last point to <paramref name="p"/>.</summary>
    public void Extend(SKCanvas canvas, SKPoint p, float pressure)
    {
        if (!_started)
        {
            Begin(canvas, p, pressure);
            return;
        }

        var delta = p - _last;
        float segLen = MathF.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        if (segLen < 0.001f)
            return;

        // Spacing is a fraction of the (max) dab diameter, at least 1px.
        float step = MathF.Max(1f, _settings.Spacing * _settings.Size);
        var dir = new SKPoint(delta.X / segLen, delta.Y / segLen);

        float dist = _carry;
        while (dist <= segLen)
        {
            float t = dist / segLen;
            var c = new SKPoint(_last.X + dir.X * dist, _last.Y + dir.Y * dist);
            float press = _lastPressure + (pressure - _lastPressure) * t;
            Stamp(canvas, c, press);
            dist += step;
        }

        _carry = dist - segLen;
        _last = p;
        _lastPressure = pressure;
    }

    private void Stamp(SKCanvas canvas, SKPoint center, float pressure)
    {
        pressure = Math.Clamp(pressure, 0f, 1f);

        float radius = _settings.Size * 0.5f;
        if (_settings.PressureAffectsSize)
        {
            float scale = _settings.MinSizeRatio + (1f - _settings.MinSizeRatio) * pressure;
            radius *= scale;
        }
        if (radius < 0.4f) return;

        float alpha = _settings.Opacity * _settings.Flow;
        if (_settings.PressureAffectsOpacity)
            alpha *= pressure;
        alpha = Math.Clamp(alpha, 0f, 1f);
        if (alpha <= 0f) return;

        byte a = (byte)(alpha * 255);
        var solid = new SKColor(_color.Red, _color.Green, _color.Blue, a);
        var edge = new SKColor(_color.Red, _color.Green, _color.Blue, 0);

        // Hardness controls where the falloff begins; clamp away from 1 so there's always a feather.
        float h = Math.Clamp(_settings.Hardness, 0f, 0.98f);

        using var shader = SKShader.CreateRadialGradient(
            center,
            radius,
            new[] { solid, edge },
            new[] { h, 1f },
            SKShaderTileMode.Clamp);

        using var paint = new SKPaint
        {
            IsAntialias = true,
            Shader = shader,
            // Soft erase via DstOut: dst keeps (1 - dabAlpha); normal paint via SrcOver.
            BlendMode = _erase ? SKBlendMode.DstOut : SKBlendMode.SrcOver,
        };

        canvas.DrawCircle(center, radius, paint);

        var bounds = new SKRect(center.X - radius, center.Y - radius, center.X + radius, center.Y + radius);
        DirtyBounds = DirtyBounds.IsEmpty ? bounds : SKRect.Union(DirtyBounds, bounds);
    }
}
