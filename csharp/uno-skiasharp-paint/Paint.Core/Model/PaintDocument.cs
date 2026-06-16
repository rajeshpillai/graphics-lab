using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Paint.Core.Model;

/// <summary>
/// The document being edited: a fixed-size canvas with an ordered stack of layers.
/// Layer index 0 is the bottom of the stack; the last index is the top.
/// </summary>
public sealed class PaintDocument : INotifyPropertyChanged, IDisposable
{
    private int _activeLayerIndex;
    private string? _filePath;
    private bool _isDirty;

    public PaintDocument(int width, int height)
    {
        Width = width;
        Height = height;
        Selection = new DocumentSelection();
    }

    public int Width { get; }
    public int Height { get; }

    public SKSizeI Size => new(Width, Height);

    public ObservableCollection<Layer> Layers { get; } = new();

    /// <summary>Active selection mask; empty selection means the whole canvas is editable.</summary>
    public DocumentSelection Selection { get; }

    public int ActiveLayerIndex
    {
        get => _activeLayerIndex;
        set
        {
            var clamped = Layers.Count == 0 ? 0 : Math.Clamp(value, 0, Layers.Count - 1);
            Set(ref _activeLayerIndex, clamped);
            OnPropertyChanged(nameof(ActiveLayer));
        }
    }

    public Layer? ActiveLayer =>
        Layers.Count == 0 ? null : Layers[Math.Clamp(_activeLayerIndex, 0, Layers.Count - 1)];

    /// <summary>Path the document was last saved to / loaded from (native .paint project), if any.</summary>
    public string? FilePath
    {
        get => _filePath;
        set => Set(ref _filePath, value);
    }

    public bool IsDirty
    {
        get => _isDirty;
        set => Set(ref _isDirty, value);
    }

    public static PaintDocument CreateWithBackground(int width, int height, SKColor background)
    {
        var doc = new PaintDocument(width, height);
        var layer = new Layer(width, height, "Background");
        using (var canvas = layer.CreateCanvas())
            canvas.Clear(background);
        doc.Layers.Add(layer);
        doc.ActiveLayerIndex = 0;
        return doc;
    }

    public Layer AddLayer(string? name = null, int? atIndex = null)
    {
        var layer = new Layer(Width, Height, name ?? $"Layer {Layers.Count + 1}");
        var index = atIndex ?? Layers.Count;
        Layers.Insert(Math.Clamp(index, 0, Layers.Count), layer);
        ActiveLayerIndex = index;
        MarkDirty();
        return layer;
    }

    public void InsertLayer(Layer layer, int index)
    {
        Layers.Insert(Math.Clamp(index, 0, Layers.Count), layer);
        ActiveLayerIndex = index;
        MarkDirty();
    }

    public void RemoveLayer(Layer layer)
    {
        var index = Layers.IndexOf(layer);
        if (index < 0) return;
        Layers.RemoveAt(index);
        ActiveLayerIndex = Math.Clamp(index - 1, 0, Math.Max(0, Layers.Count - 1));
        MarkDirty();
    }

    public void MoveLayer(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= Layers.Count) return;
        toIndex = Math.Clamp(toIndex, 0, Layers.Count - 1);
        if (fromIndex == toIndex) return;
        Layers.Move(fromIndex, toIndex);
        ActiveLayerIndex = toIndex;
        MarkDirty();
    }

    public void MarkDirty() => IsDirty = true;

    public void Dispose()
    {
        foreach (var layer in Layers) layer.Dispose();
        Selection.Dispose();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name!);
    }
}
