using SkiaSharp;

namespace Paint.Core.Model;

/// <summary>
/// The active selection region. When <see cref="IsEmpty"/> the whole document is editable;
/// otherwise painting/filters are clipped to <see cref="Path"/>.
/// </summary>
public sealed class DocumentSelection : IDisposable
{
    private SKPath? _path;

    /// <summary>The selection outline in document coordinates, or null when nothing is selected.</summary>
    public SKPath? Path => _path;

    public bool IsEmpty => _path is null || _path.IsEmpty;

    public SKRect Bounds => _path?.Bounds ?? SKRect.Empty;

    public void Set(SKPath path)
    {
        _path?.Dispose();
        _path = new SKPath(path);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetRectangle(SKRect rect)
    {
        var p = new SKPath();
        p.AddRect(rect);
        Set(p);
        p.Dispose();
    }

    public void SetEllipse(SKRect rect)
    {
        var p = new SKPath();
        p.AddOval(rect);
        Set(p);
        p.Dispose();
    }

    public void Clear()
    {
        if (_path is null) return;
        _path.Dispose();
        _path = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Apply this selection as a clip on a canvas (no-op when empty).</summary>
    public void ApplyClip(SKCanvas canvas)
    {
        if (_path is { IsEmpty: false })
            canvas.ClipPath(_path, antialias: true);
    }

    public event EventHandler? Changed;

    public void Dispose() => _path?.Dispose();
}
