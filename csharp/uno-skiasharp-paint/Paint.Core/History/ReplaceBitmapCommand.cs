using Paint.Core.Model;
using SkiaSharp;

namespace Paint.Core.History;

/// <summary>
/// Reversible replacement of an entire layer bitmap (used by filters and other whole-layer ops).
/// Holds copies of the before/after pixels and swaps them on undo/redo.
/// </summary>
public sealed class ReplaceBitmapCommand : IUndoableCommand
{
    private readonly Layer _layer;
    private readonly SKBitmap _before;
    private readonly SKBitmap _after;

    /// <param name="before">Pixels prior to the change (ownership transfers to the command).</param>
    /// <param name="after">Pixels after the change (ownership transfers to the command).</param>
    public ReplaceBitmapCommand(Layer layer, SKBitmap before, SKBitmap after, string label)
    {
        _layer = layer;
        _before = before;
        _after = after;
        Label = label;
    }

    public string Label { get; }

    public void Undo() => _layer.ReplaceBitmap(_before.Copy());
    public void Redo() => _layer.ReplaceBitmap(_after.Copy());

    public void Dispose()
    {
        _before.Dispose();
        _after.Dispose();
    }
}
