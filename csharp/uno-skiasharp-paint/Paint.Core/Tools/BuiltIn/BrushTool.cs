using Paint.Core.Brush;
using SkiaSharp;

namespace Paint.Core.Tools.BuiltIn;

/// <summary>Base for the brush and eraser, which share the dab-stamping stroke machinery.</summary>
public abstract class StrokeToolBase : ITool
{
    private BrushStroke? _stroke;
    private SKCanvas? _canvas;

    public abstract string Id { get; }
    public abstract string Name { get; }
    public abstract string? IconGlyph { get; }
    protected abstract bool Erase { get; }

    protected virtual SKColor ResolveColor(ToolContext context, PointerInput input) =>
        input.IsEraserTip ? context.SecondaryColor : context.PrimaryColor;

    public void OnPointerDown(ToolContext context, PointerInput input)
    {
        if (!context.BeginStroke()) return;
        _canvas = context.CreateClippedLayerCanvas();
        if (_canvas is null)
        {
            context.CancelStroke();
            return;
        }

        bool erase = Erase || input.IsEraserTip;
        _stroke = new BrushStroke(context.Brush, ResolveColor(context, input), erase);
        _stroke.Begin(_canvas, input.Position, input.EffectivePressure);
        context.ActiveLayer?.RaiseContentChanged();
        context.RequestRepaint();
    }

    public void OnPointerMove(ToolContext context, PointerInput input)
    {
        if (_stroke is null || _canvas is null) return;
        _stroke.Extend(_canvas, input.Position, input.EffectivePressure);
        context.ActiveLayer?.RaiseContentChanged();
        context.RequestRepaint();
    }

    public void OnPointerUp(ToolContext context, PointerInput input)
    {
        if (_stroke is null || _canvas is null)
        {
            EndStroke(context);
            return;
        }
        _stroke.Extend(_canvas, input.Position, input.EffectivePressure);
        context.AccumulateDirty(_stroke.DirtyBounds);
        _canvas.Dispose();
        _canvas = null;
        _stroke = null;
        context.CommitStroke(Name);
    }

    public void OnCancel(ToolContext context)
    {
        EndStroke(context);
        context.CancelStroke();
        context.RequestRepaint();
    }

    private void EndStroke(ToolContext context)
    {
        _canvas?.Dispose();
        _canvas = null;
        _stroke = null;
    }
}

public sealed class BrushTool : StrokeToolBase
{
    public override string Id => "brush";
    public override string Name => "Brush";
    public override string? IconGlyph => ""; // brush
    protected override bool Erase => false;
}

public sealed class EraserTool : StrokeToolBase
{
    public override string Id => "eraser";
    public override string Name => "Eraser";
    public override string? IconGlyph => ""; // eraser
    protected override bool Erase => true;
}
