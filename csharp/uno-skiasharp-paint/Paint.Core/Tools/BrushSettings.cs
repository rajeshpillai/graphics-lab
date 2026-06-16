using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Paint.Core.Tools;

/// <summary>
/// Tunable parameters shared by the brush/eraser engine. Loosely models libmypaint's core dynamics:
/// a stamped soft round dab, with radius and opacity optionally driven by pen pressure.
/// </summary>
public sealed class BrushSettings : INotifyPropertyChanged
{
    private float _size = 12f;
    private float _hardness = 0.5f;
    private float _opacity = 1f;
    private float _flow = 1f;
    private float _spacing = 0.12f;
    private bool _pressureAffectsSize = true;
    private bool _pressureAffectsOpacity = false;
    private float _minSizeRatio = 0.15f;

    /// <summary>Maximum dab diameter in pixels (radius is half of this).</summary>
    public float Size
    {
        get => _size;
        set => Set(ref _size, Math.Clamp(value, 1f, 2000f));
    }

    /// <summary>0 = very soft falloff, 1 = hard edge.</summary>
    public float Hardness
    {
        get => _hardness;
        set => Set(ref _hardness, Math.Clamp(value, 0f, 1f));
    }

    /// <summary>Overall stroke opacity (0..1).</summary>
    public float Opacity
    {
        get => _opacity;
        set => Set(ref _opacity, Math.Clamp(value, 0f, 1f));
    }

    /// <summary>Per-dab paint amount (0..1); lower values build up gradually.</summary>
    public float Flow
    {
        get => _flow;
        set => Set(ref _flow, Math.Clamp(value, 0.01f, 1f));
    }

    /// <summary>Distance between dabs as a fraction of dab diameter (smaller = smoother, slower).</summary>
    public float Spacing
    {
        get => _spacing;
        set => Set(ref _spacing, Math.Clamp(value, 0.01f, 1f));
    }

    public bool PressureAffectsSize
    {
        get => _pressureAffectsSize;
        set => Set(ref _pressureAffectsSize, value);
    }

    public bool PressureAffectsOpacity
    {
        get => _pressureAffectsOpacity;
        set => Set(ref _pressureAffectsOpacity, value);
    }

    /// <summary>Dab size at zero pressure as a fraction of <see cref="Size"/> (when pressure affects size).</summary>
    public float MinSizeRatio
    {
        get => _minSizeRatio;
        set => Set(ref _minSizeRatio, Math.Clamp(value, 0f, 1f));
    }

    public BrushSettings Clone() => new()
    {
        _size = _size,
        _hardness = _hardness,
        _opacity = _opacity,
        _flow = _flow,
        _spacing = _spacing,
        _pressureAffectsSize = _pressureAffectsSize,
        _pressureAffectsOpacity = _pressureAffectsOpacity,
        _minSizeRatio = _minSizeRatio,
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
