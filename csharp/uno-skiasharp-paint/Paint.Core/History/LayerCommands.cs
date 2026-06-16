using Paint.Core.Model;

namespace Paint.Core.History;

/// <summary>Add a layer at a given index.</summary>
public sealed class AddLayerCommand : IUndoableCommand
{
    private readonly PaintDocument _doc;
    private readonly Layer _layer;
    private readonly int _index;

    public AddLayerCommand(PaintDocument doc, Layer layer, int index)
    {
        _doc = doc;
        _layer = layer;
        _index = index;
    }

    public string Label => "Add Layer";
    public void Redo() => _doc.InsertLayer(_layer, _index);
    public void Undo() => _doc.RemoveLayer(_layer);
    // The layer's pixels live on while it can be restored; only disposed if dropped from history.
    public void Dispose() { }
}

/// <summary>Remove a layer, remembering its position for undo.</summary>
public sealed class RemoveLayerCommand : IUndoableCommand
{
    private readonly PaintDocument _doc;
    private readonly Layer _layer;
    private readonly int _index;

    public RemoveLayerCommand(PaintDocument doc, Layer layer)
    {
        _doc = doc;
        _layer = layer;
        _index = doc.Layers.IndexOf(layer);
    }

    public string Label => "Delete Layer";
    public void Redo() => _doc.RemoveLayer(_layer);
    public void Undo() => _doc.InsertLayer(_layer, _index);
    public void Dispose() { }
}

/// <summary>Reorder a layer from one index to another.</summary>
public sealed class MoveLayerCommand : IUndoableCommand
{
    private readonly PaintDocument _doc;
    private readonly int _from;
    private readonly int _to;

    public MoveLayerCommand(PaintDocument doc, int from, int to)
    {
        _doc = doc;
        _from = from;
        _to = to;
    }

    public string Label => "Reorder Layer";
    public void Redo() => _doc.MoveLayer(_from, _to);
    public void Undo() => _doc.MoveLayer(_to, _from);
    public void Dispose() { }
}

/// <summary>Generic reversible change to a layer scalar property (opacity, visibility, blend mode...).</summary>
public sealed class LayerPropertyCommand<T> : IUndoableCommand
{
    private readonly Action<T> _apply;
    private readonly T _oldValue;
    private readonly T _newValue;

    public LayerPropertyCommand(string label, Action<T> apply, T oldValue, T newValue)
    {
        Label = label;
        _apply = apply;
        _oldValue = oldValue;
        _newValue = newValue;
    }

    public string Label { get; }
    public void Redo() => _apply(_newValue);
    public void Undo() => _apply(_oldValue);
    public void Dispose() { }
}
