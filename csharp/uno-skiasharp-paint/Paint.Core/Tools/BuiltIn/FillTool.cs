using SkiaSharp;

namespace Paint.Core.Tools.BuiltIn;

/// <summary>
/// Flood fill (paint bucket). Replaces a contiguous region of similarly-colored pixels in the
/// active layer with the primary color, starting from the clicked pixel. Respects the active
/// selection and a color tolerance.
/// </summary>
public sealed class FillTool : ITool
{
    public string Id => "fill";
    public string Name => "Fill";
    public string? IconGlyph => ""; // bucket

    /// <summary>0..255 per-channel tolerance for treating pixels as the same color.</summary>
    public int Tolerance { get; set; } = 32;

    public void OnPointerDown(ToolContext context, PointerInput input)
    {
        var layer = context.ActiveLayer;
        if (layer is null || layer.IsLocked) return;

        int sx = (int)MathF.Floor(input.Position.X);
        int sy = (int)MathF.Floor(input.Position.Y);
        if (sx < 0 || sy < 0 || sx >= layer.Width || sy >= layer.Height) return;

        if (!context.BeginStroke()) return;

        var bmp = layer.Bitmap;
        int w = bmp.Width, h = bmp.Height;
        var pixels = bmp.Pixels; // managed copy, premultiplied -> SKColor (unpremultiplied)
        SKColor target = pixels[sy * w + sx];
        SKColor replacement = context.PrimaryColor;

        if (ColorsClose(target, replacement, 0))
        {
            context.CancelStroke();
            return;
        }

        // Build a selection mask region (fast point containment) when a selection is active.
        SKRegion? selRegion = null;
        if (!context.Selection.IsEmpty && context.Selection.Path is { } selPath)
        {
            selRegion = new SKRegion();
            using var clip = new SKRegion(new SKRectI(0, 0, w, h));
            selRegion.SetPath(selPath, clip);
        }

        int tol = Tolerance;
        var visited = new bool[w * h];
        var stack = new Stack<(int x, int y)>();
        stack.Push((sx, sy));

        int minX = sx, minY = sy, maxX = sx, maxY = sy;

        while (stack.Count > 0)
        {
            var (x, y) = stack.Pop();
            if (x < 0 || y < 0 || x >= w || y >= h) continue;
            int i = y * w + x;
            if (visited[i]) continue;
            visited[i] = true;

            if (!ColorsClose(pixels[i], target, tol)) continue;
            if (selRegion is not null && !selRegion.Contains(x, y)) continue;

            pixels[i] = replacement;
            if (x < minX) minX = x; else if (x > maxX) maxX = x;
            if (y < minY) minY = y; else if (y > maxY) maxY = y;

            stack.Push((x + 1, y));
            stack.Push((x - 1, y));
            stack.Push((x, y + 1));
            stack.Push((x, y - 1));
        }

        bmp.Pixels = pixels;
        selRegion?.Dispose();

        layer.RaiseContentChanged();
        context.AccumulateDirty(new SKRect(minX, minY, maxX + 1, maxY + 1));
        context.CommitStroke(Name);
    }

    public void OnPointerMove(ToolContext context, PointerInput input) { }
    public void OnPointerUp(ToolContext context, PointerInput input) { }
    public void OnCancel(ToolContext context) { }

    private static bool ColorsClose(SKColor a, SKColor b, int tol)
    {
        return Math.Abs(a.Red - b.Red) <= tol
            && Math.Abs(a.Green - b.Green) <= tol
            && Math.Abs(a.Blue - b.Blue) <= tol
            && Math.Abs(a.Alpha - b.Alpha) <= tol;
    }
}
