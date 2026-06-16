using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Paint.Core.Filters;
using Paint.Core.History;
using Paint.Core.Model;
using Paint.Core.Tools;
using Paint.Core.Tools.BuiltIn;
using Paint.Plugins.Abstractions;
using SkiaSharp;

namespace Paint.Editing;

/// <summary>
/// Central editor state and controller: owns the document, history and tool context, the catalog of
/// tools/filters/panels (built-in + plugin-contributed), and the high-level editing commands the UI
/// invokes. UI binds to this; it knows nothing about XAML.
/// </summary>
public sealed class EditorSession : INotifyPropertyChanged
{
    private ITool _activeTool = null!;
    private IFilter? _lastFilter;

    public EditorSession()
    {
        Document = PaintDocument.CreateWithBackground(1280, 800, SKColors.White);
        History = new HistoryStack();
        Context = new ToolContext(Document, History);
        Context.RepaintRequested += (_, _) => RepaintRequested?.Invoke(this, EventArgs.Empty);
        History.Changed += (_, _) => OnPropertyChanged(nameof(CanUndo)) ;

        RegisterBuiltins();
        _activeTool = Tools[0];
    }

    public PaintDocument Document { get; private set; }
    public HistoryStack History { get; private set; }
    public ToolContext Context { get; private set; }

    public ObservableCollection<ITool> Tools { get; } = new();
    public ObservableCollection<IFilter> Filters { get; } = new();
    public ObservableCollection<PanelDescriptor> Panels { get; } = new();

    public ITool ActiveTool
    {
        get => _activeTool;
        set
        {
            if (ReferenceEquals(_activeTool, value) || value is null) return;
            _activeTool.OnCancel(Context);
            _activeTool = value;
            OnPropertyChanged();
            RepaintRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    public BrushSettings Brush => Context.Brush;

    public SKColor PrimaryColor
    {
        get => Context.PrimaryColor;
        set { Context.PrimaryColor = value; OnPropertyChanged(); }
    }

    public SKColor SecondaryColor
    {
        get => Context.SecondaryColor;
        set { Context.SecondaryColor = value; OnPropertyChanged(); }
    }

    public bool CanUndo => History.CanUndo;
    public bool CanRedo => History.CanRedo;

    /// <summary>Raised when the canvas needs repainting (tool edits, layer changes, doc swap).</summary>
    public event EventHandler? RepaintRequested;

    /// <summary>Raised after the document instance is replaced (New/Open).</summary>
    public event EventHandler? DocumentReplaced;

    // --- Catalog ------------------------------------------------------------

    private void RegisterBuiltins()
    {
        Tools.Add(new BrushTool());
        Tools.Add(new EraserTool());
        Tools.Add(new FillTool());
        Tools.Add(new ShapeTool(ShapeKind.Line));
        Tools.Add(new ShapeTool(ShapeKind.Rectangle));
        Tools.Add(new ShapeTool(ShapeKind.Ellipse));
        Tools.Add(new SelectionTool(SelectionShape.Rectangle));
        Tools.Add(new SelectionTool(SelectionShape.Ellipse));
        Tools.Add(new MoveTool());

        Filters.Add(new GrayscaleFilter());
        Filters.Add(new InvertFilter());
        Filters.Add(new BrightnessContrastFilter());
        Filters.Add(new GaussianBlurFilter());
    }

    // --- Document lifecycle -------------------------------------------------

    public void NewDocument(int width, int height, SKColor background)
    {
        var old = Document;
        Document = PaintDocument.CreateWithBackground(width, height, background);
        History = new HistoryStack();
        History.Changed += (_, _) => OnPropertyChanged(nameof(CanUndo));
        Context.Retarget(Document, History);
        old.Dispose();

        OnPropertyChanged(nameof(Document));
        DocumentReplaced?.Invoke(this, EventArgs.Empty);
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Swap in a document loaded from disk.</summary>
    public void AdoptDocument(PaintDocument document)
    {
        var old = Document;
        Document = document;
        History = new HistoryStack();
        History.Changed += (_, _) => OnPropertyChanged(nameof(CanUndo));
        Context.Retarget(Document, History);
        old.Dispose();

        OnPropertyChanged(nameof(Document));
        DocumentReplaced?.Invoke(this, EventArgs.Empty);
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    // --- Edit commands ------------------------------------------------------

    public void Undo()
    {
        Context.CancelStroke();
        History.Undo();
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void Redo()
    {
        History.Redo();
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection()
    {
        Document.Selection.Clear();
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyFilter(IFilter filter)
    {
        var layer = Document.ActiveLayer;
        if (layer is null || layer.IsLocked) return;

        var before = layer.Bitmap.Copy();
        var result = filter.Apply(layer.Bitmap);
        var afterStored = result.Copy();
        layer.ReplaceBitmap(result);

        History.Push(new ReplaceBitmapCommand(layer, before, afterStored, filter.Name));
        Document.MarkDirty();
        _lastFilter = filter;
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    // --- Layer commands -----------------------------------------------------

    public void AddLayer()
    {
        int index = Document.ActiveLayerIndex + 1;
        var layer = new Layer(Document.Width, Document.Height, $"Layer {Document.Layers.Count + 1}");
        Document.InsertLayer(layer, index);
        History.Push(new AddLayerCommand(Document, layer, index));
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void RemoveActiveLayer()
    {
        var layer = Document.ActiveLayer;
        if (layer is null || Document.Layers.Count <= 1) return;
        var cmd = new RemoveLayerCommand(Document, layer);
        Document.RemoveLayer(layer);
        History.Push(cmd);
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void MoveActiveLayer(int delta)
    {
        int from = Document.ActiveLayerIndex;
        int to = from + delta;
        if (to < 0 || to >= Document.Layers.Count) return;
        Document.MoveLayer(from, to);
        History.Push(new MoveLayerCommand(Document, from, to));
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void DuplicateActiveLayer()
    {
        var layer = Document.ActiveLayer;
        if (layer is null) return;
        var copy = layer.Clone();
        copy.Name = layer.Name + " copy";
        int index = Document.ActiveLayerIndex + 1;
        Document.InsertLayer(copy, index);
        History.Push(new AddLayerCommand(Document, copy, index));
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public void MergeActiveLayerDown()
    {
        int index = Document.ActiveLayerIndex;
        if (index <= 0) return;
        var top = Document.Layers[index];
        var bottom = Document.Layers[index - 1];

        var before = bottom.Bitmap.Copy();
        using (var canvas = bottom.CreateCanvas())
        using (var paint = new SKPaint
        {
            Color = new SKColor(255, 255, 255, (byte)(top.Opacity * 255)),
            BlendMode = top.BlendMode.ToSkia(),
        })
        {
            canvas.DrawBitmap(top.Bitmap, 0, 0, paint);
        }
        var afterStored = bottom.Bitmap.Copy();
        bottom.RaiseContentChanged();

        // Compose a single multi-step undo: re-add the top layer and restore the bottom pixels.
        Document.RemoveLayer(top);
        Document.ActiveLayerIndex = index - 1;
        History.Push(new MergeDownCommand(Document, top, index, bottom, before, afterStored));
        RepaintRequested?.Invoke(this, EventArgs.Empty);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
