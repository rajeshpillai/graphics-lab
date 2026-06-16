using Paint.Core.History;
using Paint.Core.Model;
using SkiaSharp;

namespace Paint.Core.Tools;

/// <summary>
/// Everything a tool needs to operate, plus stroke/undo bookkeeping. One instance is shared by the
/// editor and handed to the active tool. Tools paint into the active layer between
/// <see cref="BeginStroke"/> and <see cref="CommitStroke"/>; the context snapshots the affected
/// region and records an undoable command automatically.
/// </summary>
public sealed class ToolContext
{
    private Layer? _strokeLayer;
    private SKBitmap? _strokeBefore;
    private SKRect _dirty = SKRect.Empty;
    private bool _strokeActive;

    public ToolContext(PaintDocument document, HistoryStack history)
    {
        Document = document;
        History = history;
        Brush = new BrushSettings();
    }

    public PaintDocument Document { get; private set; }
    public HistoryStack History { get; private set; }
    public BrushSettings Brush { get; set; }

    public SKColor PrimaryColor { get; set; } = SKColors.Black;
    public SKColor SecondaryColor { get; set; } = SKColors.White;

    public Layer? ActiveLayer => Document.ActiveLayer;
    public DocumentSelection Selection => Document.Selection;

    public bool IsStrokeActive => _strokeActive;

    /// <summary>Point the context at a different document (e.g. New / Open). Cancels any stroke.</summary>
    public void Retarget(PaintDocument document, HistoryStack history)
    {
        CancelStroke();
        Document = document;
        History = history;
    }

    /// <summary>Create a canvas on the active layer, pre-clipped to the active selection.</summary>
    public SKCanvas? CreateClippedLayerCanvas()
    {
        var layer = ActiveLayer;
        if (layer is null || layer.IsLocked) return null;
        var canvas = layer.CreateCanvas();
        Selection.ApplyClip(canvas);
        return canvas;
    }

    // --- Stroke lifecycle ---------------------------------------------------

    /// <summary>Begin an undoable raster stroke on the active layer. Returns false if not editable.</summary>
    public bool BeginStroke()
    {
        var layer = ActiveLayer;
        if (layer is null || layer.IsLocked) return false;
        CancelStroke();
        _strokeLayer = layer;
        _strokeBefore = layer.Bitmap.Copy();
        _dirty = SKRect.Empty;
        _strokeActive = true;
        return true;
    }

    /// <summary>Grow the stroke's dirty region (document coordinates).</summary>
    public void AccumulateDirty(SKRect rect)
    {
        if (rect.IsEmpty) return;
        _dirty = _dirty.IsEmpty ? rect : SKRect.Union(_dirty, rect);
    }

    /// <summary>Finish the stroke and push an undoable command for the affected region.</summary>
    public void CommitStroke(string label)
    {
        if (!_strokeActive || _strokeLayer is null || _strokeBefore is null)
        {
            CancelStroke();
            return;
        }

        var dirtyI = SKRectI.Round(SKRect.Inflate(_dirty, 1, 1));
        var cmd = RasterEditCommand.Capture(_strokeLayer, _strokeBefore, dirtyI, label);
        if (cmd is not null)
        {
            History.Push(cmd);
            Document.MarkDirty();
        }
        _strokeBefore.Dispose();
        _strokeBefore = null;
        _strokeLayer = null;
        _strokeActive = false;
        RequestRepaint();
    }

    /// <summary>Abort an in-progress stroke, restoring the layer to its pre-stroke pixels.</summary>
    public void CancelStroke()
    {
        if (_strokeActive && _strokeLayer is not null && _strokeBefore is not null)
        {
            _strokeLayer.RestoreRegion(new SKRectI(0, 0, _strokeLayer.Width, _strokeLayer.Height), _strokeBefore);
        }
        _strokeBefore?.Dispose();
        _strokeBefore = null;
        _strokeLayer = null;
        _dirty = SKRect.Empty;
        _strokeActive = false;
    }

    /// <summary>Push an already-applied non-raster command (e.g. selection or layer op).</summary>
    public void PushCommand(IUndoableCommand command)
    {
        History.Push(command);
        Document.MarkDirty();
    }

    /// <summary>Ask the editor view to repaint. The app wires this to the canvas invalidation.</summary>
    public void RequestRepaint() => RepaintRequested?.Invoke(this, EventArgs.Empty);
    public event EventHandler? RepaintRequested;
}
