using Paint.Core.Model;
using SkiaSharp;

namespace Paint.Core.History;

/// <summary>
/// Reversible "merge layer down": the top layer's pixels were composited into the layer below and
/// the top layer removed. Undo re-inserts the top layer and restores the lower layer's pixels.
/// </summary>
public sealed class MergeDownCommand : IUndoableCommand
{
    private readonly PaintDocument _doc;
    private readonly Layer _top;
    private readonly int _topIndex;
    private readonly Layer _bottom;
    private readonly SKBitmap _bottomBefore;
    private readonly SKBitmap _bottomAfter;

    public MergeDownCommand(PaintDocument doc, Layer top, int topIndex, Layer bottom,
        SKBitmap bottomBefore, SKBitmap bottomAfter)
    {
        _doc = doc;
        _top = top;
        _topIndex = topIndex;
        _bottom = bottom;
        _bottomBefore = bottomBefore;
        _bottomAfter = bottomAfter;
    }

    public string Label => "Merge Down";

    public void Undo()
    {
        _bottom.ReplaceBitmap(_bottomBefore.Copy());
        _doc.InsertLayer(_top, _topIndex);
    }

    public void Redo()
    {
        _doc.RemoveLayer(_top);
        _bottom.ReplaceBitmap(_bottomAfter.Copy());
    }

    public void Dispose()
    {
        _bottomBefore.Dispose();
        _bottomAfter.Dispose();
    }
}
