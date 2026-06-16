using System.ComponentModel;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Paint.Core.Model;

/// <summary>
/// A single raster layer. Owns an <see cref="SKBitmap"/> pixel buffer (premultiplied BGRA8888)
/// the same size as its owning document. Tools paint into <see cref="Bitmap"/> via a canvas.
/// </summary>
public sealed class Layer : INotifyPropertyChanged, IDisposable
{
    private string _name;
    private float _opacity = 1f;
    private bool _isVisible = true;
    private bool _isLocked;
    private LayerBlendMode _blendMode = LayerBlendMode.Normal;

    public Layer(int width, int height, string name)
    {
        Id = Guid.NewGuid();
        _name = name;
        Bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        Bitmap.Erase(SKColors.Transparent);
    }

    private Layer(Guid id, SKBitmap bitmap, string name)
    {
        Id = id;
        Bitmap = bitmap;
        _name = name;
    }

    public Guid Id { get; }

    /// <summary>The layer's pixel buffer. Document-sized, premultiplied BGRA8888.</summary>
    public SKBitmap Bitmap { get; private set; }

    public int Width => Bitmap.Width;
    public int Height => Bitmap.Height;

    public string Name
    {
        get => _name;
        set => Set(ref _name, value);
    }

    /// <summary>0..1 layer opacity applied during compositing.</summary>
    public float Opacity
    {
        get => _opacity;
        set => Set(ref _opacity, Math.Clamp(value, 0f, 1f));
    }

    public bool IsVisible
    {
        get => _isVisible;
        set => Set(ref _isVisible, value);
    }

    public bool IsLocked
    {
        get => _isLocked;
        set => Set(ref _isLocked, value);
    }

    public LayerBlendMode BlendMode
    {
        get => _blendMode;
        set => Set(ref _blendMode, value);
    }

    /// <summary>Creates a canvas for painting into this layer's bitmap.</summary>
    public SKCanvas CreateCanvas() => new(Bitmap);

    /// <summary>Snapshot a sub-rectangle of this layer's pixels (used by the undo system).</summary>
    public SKBitmap SnapshotRegion(SKRectI rect)
    {
        rect = SKRectI.Intersect(rect, new SKRectI(0, 0, Width, Height));
        var snapshot = new SKBitmap(new SKImageInfo(rect.Width, rect.Height, Bitmap.ColorType, Bitmap.AlphaType));
        using var canvas = new SKCanvas(snapshot);
        canvas.DrawBitmap(Bitmap, rect, new SKRect(0, 0, rect.Width, rect.Height));
        return snapshot;
    }

    /// <summary>Restore previously snapshotted pixels into a sub-rectangle (used by undo/redo).</summary>
    public void RestoreRegion(SKRectI rect, SKBitmap pixels)
    {
        using var canvas = new SKCanvas(Bitmap);
        canvas.Save();
        canvas.ClipRect(rect);
        // Clear the target region first so we overwrite (not blend) the stored pixels.
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(pixels, new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom));
        canvas.Restore();
        RaiseContentChanged();
    }

    /// <summary>Replace the entire bitmap (e.g. after a full-layer filter). Old bitmap is disposed.</summary>
    public void ReplaceBitmap(SKBitmap bitmap)
    {
        var old = Bitmap;
        Bitmap = bitmap;
        old.Dispose();
        RaiseContentChanged();
    }

    public Layer Clone()
    {
        var copy = Bitmap.Copy();
        return new Layer(Guid.NewGuid(), copy, Name)
        {
            _opacity = _opacity,
            _isVisible = _isVisible,
            _isLocked = _isLocked,
            _blendMode = _blendMode,
        };
    }

    /// <summary>Raised when pixel content changes (as opposed to a property). Drives canvas repaint.</summary>
    public event EventHandler? ContentChanged;
    public void RaiseContentChanged() => ContentChanged?.Invoke(this, EventArgs.Empty);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public void Dispose() => Bitmap.Dispose();
}
