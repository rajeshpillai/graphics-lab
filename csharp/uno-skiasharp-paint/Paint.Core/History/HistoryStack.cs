namespace Paint.Core.History;

/// <summary>
/// Undo/redo stack. Tools apply an edit and then <see cref="Push"/> a command describing it.
/// Pushing clears the redo stack. Capacity-bounded to keep raster snapshots from growing without
/// limit.
/// </summary>
public sealed class HistoryStack
{
    private readonly List<IUndoableCommand> _undo = new();
    private readonly List<IUndoableCommand> _redo = new();
    private readonly int _capacity;

    public HistoryStack(int capacity = 100) => _capacity = Math.Max(1, capacity);

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public string? NextUndoLabel => CanUndo ? _undo[^1].Label : null;
    public string? NextRedoLabel => CanRedo ? _redo[^1].Label : null;

    /// <summary>Record an already-applied command. Clears the redo history.</summary>
    public void Push(IUndoableCommand command)
    {
        foreach (var c in _redo) c.Dispose();
        _redo.Clear();

        _undo.Add(command);
        while (_undo.Count > _capacity)
        {
            _undo[0].Dispose();
            _undo.RemoveAt(0);
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Undo()
    {
        if (!CanUndo) return;
        var cmd = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        cmd.Undo();
        _redo.Add(cmd);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Redo()
    {
        if (!CanRedo) return;
        var cmd = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        cmd.Redo();
        _undo.Add(cmd);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        foreach (var c in _undo) c.Dispose();
        foreach (var c in _redo) c.Dispose();
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Raised after any change to the stack (push/undo/redo/clear).</summary>
    public event EventHandler? Changed;
}
