using Paint.Core.Model;
using SkiaSharp;

namespace Paint.Core.Rendering;

/// <summary>
/// Composites a <see cref="PaintDocument"/>'s layer stack onto a canvas, honoring per-layer
/// visibility, opacity and blend mode. Bottom layer (index 0) is drawn first.
/// </summary>
public static class DocumentRenderer
{
    /// <summary>
    /// Draw the composited document into <paramref name="canvas"/>. The caller is responsible for
    /// any transform (pan/zoom); this draws in document pixel space starting at (0,0).
    /// </summary>
    /// <param name="checkerBackground">When true, paints a checkerboard behind the layers to
    /// represent transparency (typical for the editing view, off for flattened export).</param>
    public static void Render(SKCanvas canvas, PaintDocument document, bool checkerBackground = true)
    {
        if (checkerBackground)
            DrawCheckerboard(canvas, document.Width, document.Height);

        foreach (var layer in document.Layers)
        {
            if (!layer.IsVisible || layer.Opacity <= 0f) continue;

            using var paint = new SKPaint
            {
                Color = new SKColor(255, 255, 255, (byte)(layer.Opacity * 255)),
                BlendMode = layer.BlendMode.ToSkia(),
                IsAntialias = false,
            };
            canvas.DrawBitmap(layer.Bitmap, 0, 0, paint);
        }
    }

    /// <summary>Flatten the document into a single opaque/transparent image (no checkerboard).</summary>
    public static SKImage Flatten(PaintDocument document)
    {
        var info = new SKImageInfo(document.Width, document.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(SKColors.Transparent);
        Render(surface.Canvas, document, checkerBackground: false);
        return surface.Snapshot();
    }

    /// <summary>Encode the flattened document to PNG bytes.</summary>
    public static SKData EncodePng(PaintDocument document)
    {
        using var image = Flatten(document);
        return image.Encode(SKEncodedImageFormat.Png, 100);
    }

    private static void DrawCheckerboard(SKCanvas canvas, int width, int height, int cell = 16)
    {
        var light = new SKColor(0xFF, 0xFF, 0xFF);
        var dark = new SKColor(0xCC, 0xCC, 0xCC);
        using var paintLight = new SKPaint { Color = light };
        using var paintDark = new SKPaint { Color = dark };

        canvas.DrawRect(0, 0, width, height, paintLight);
        for (int y = 0; y < height; y += cell)
        {
            for (int x = 0; x < width; x += cell)
            {
                bool isDark = (((x / cell) + (y / cell)) % 2) == 1;
                if (isDark)
                    canvas.DrawRect(x, y, cell, cell, paintDark);
            }
        }
    }
}
