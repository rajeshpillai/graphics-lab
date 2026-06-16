namespace Paint.Core.History;

/// <summary>
/// A reversible edit. Commands are pushed onto the <see cref="HistoryStack"/> already-applied
/// (the tool performs the edit, then records a command that knows how to <see cref="Undo"/> and
/// <see cref="Redo"/> it).
/// </summary>
public interface IUndoableCommand : IDisposable
{
    /// <summary>Short human-readable label, e.g. "Brush", "Add Layer", "Invert".</summary>
    string Label { get; }

    void Undo();
    void Redo();
}
