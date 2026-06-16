using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Paint.Core.Rendering;
using Paint.Core.Tools;
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;
using Windows.System;

namespace Paint.Editing;

/// <summary>
/// The editing surface. Composites the document via <see cref="DocumentRenderer"/>, applies a
/// pan/zoom transform, draws the active tool's overlay and the selection marquee, and translates
/// Uno pointer events (including pen pressure) into <see cref="PointerInput"/> for the active tool.
/// </summary>
public sealed class CanvasControl : SKCanvasElement
{
    private EditorSession? _session;
    private float _scale = 1f;
    private SKPoint _translation;
    private bool _needsFit = true;

    private bool _panning;
    private SKPoint _panStart;
    private SKPoint _panOrigin;

    public CanvasControl()
    {
        PointerPressed += OnPointerPressed;
        PointerMoved += OnPointerMoved;
        PointerReleased += OnPointerReleased;
        PointerWheelChanged += OnPointerWheel;
        SizeChanged += (_, _) => { _needsFit = true; Invalidate(); };
    }

    public EditorSession? Session
    {
        get => _session;
        set
        {
            if (_session is not null)
            {
                _session.RepaintRequested -= OnRepaint;
                _session.DocumentReplaced -= OnDocumentReplaced;
            }
            _session = value;
            if (_session is not null)
            {
                _session.RepaintRequested += OnRepaint;
                _session.DocumentReplaced += OnDocumentReplaced;
            }
            _needsFit = true;
            Invalidate();
        }
    }

    public float Zoom => _scale;

    public void FitToView() { _needsFit = true; Invalidate(); }

    private void OnRepaint(object? sender, EventArgs e) => Invalidate();
    private void OnDocumentReplaced(object? sender, EventArgs e) { _needsFit = true; Invalidate(); }

    protected override void RenderOverride(SKCanvas canvas, Size area)
    {
        canvas.Clear(new SKColor(0x2B, 0x2B, 0x2B));
        if (_session is null) return;
        var doc = _session.Document;

        if (_needsFit)
        {
            ComputeFit(area, doc.Width, doc.Height);
            _needsFit = false;
        }

        canvas.Save();
        canvas.Translate(_translation.X, _translation.Y);
        canvas.Scale(_scale);

        // Document border / drop shadow for visual separation.
        using (var shadow = new SKPaint { Color = new SKColor(0, 0, 0, 90), IsAntialias = true })
        {
            shadow.ImageFilter = SKImageFilter.CreateDropShadowOnly(0, 2f / _scale, 4f / _scale, 4f / _scale,
                new SKColor(0, 0, 0, 120));
            canvas.DrawRect(new SKRect(0, 0, doc.Width, doc.Height), shadow);
        }

        DocumentRenderer.Render(canvas, doc, checkerBackground: true);

        // Selection marquee (committed selection).
        if (!doc.Selection.IsEmpty && doc.Selection.Path is { } selPath)
        {
            using var marquee = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                Color = SKColors.Black,
                StrokeWidth = 1f / _scale,
                PathEffect = SKPathEffect.CreateDash(new[] { 4f / _scale, 4f / _scale }, 0),
            };
            canvas.DrawPath(selPath, marquee);
        }

        // Active tool overlay (shape rubber-band, in-progress marquee).
        _session.ActiveTool.DrawOverlay(_session.Context, canvas);

        canvas.Restore();
    }

    private void ComputeFit(Size area, int docW, int docH)
    {
        if (docW <= 0 || docH <= 0 || area.Width <= 0 || area.Height <= 0) return;
        const float margin = 24f;
        float availW = (float)area.Width - margin * 2;
        float availH = (float)area.Height - margin * 2;
        _scale = MathF.Min(availW / docW, availH / docH);
        if (_scale <= 0 || float.IsInfinity(_scale)) _scale = 1f;
        _scale = MathF.Min(_scale, 1f); // never upscale on initial fit
        _translation = new SKPoint(
            ((float)area.Width - docW * _scale) / 2f,
            ((float)area.Height - docH * _scale) / 2f);
    }

    // --- Pointer routing ----------------------------------------------------

    private SKPoint ToDocument(Point viewPoint) =>
        new((float)((viewPoint.X - _translation.X) / _scale),
            (float)((viewPoint.Y - _translation.Y) / _scale));

    private static PointerKind MapKind(PointerDeviceType t) => t switch
    {
        PointerDeviceType.Pen => PointerKind.Pen,
        PointerDeviceType.Touch => PointerKind.Touch,
        _ => PointerKind.Mouse,
    };

    private PointerInput BuildInput(PointerRoutedEventArgs e)
    {
        var pp = e.GetCurrentPoint(this);
        var kind = MapKind(e.Pointer.PointerDeviceType);
        var mods = InputModifiers.None;
        if (e.KeyModifiers.HasFlag(VirtualKeyModifiers.Shift)) mods |= InputModifiers.Shift;
        if (e.KeyModifiers.HasFlag(VirtualKeyModifiers.Control)) mods |= InputModifiers.Control;
        if (e.KeyModifiers.HasFlag(VirtualKeyModifiers.Menu)) mods |= InputModifiers.Alt;
        return new PointerInput(ToDocument(pp.Position), pp.Properties.Pressure, kind, mods,
            pp.Properties.IsEraser);
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_session is null) return;
        var pp = e.GetCurrentPoint(this);

        // Middle button or space-less pan: middle button pans the view.
        if (pp.Properties.IsMiddleButtonPressed)
        {
            _panning = true;
            _panStart = new SKPoint((float)pp.Position.X, (float)pp.Position.Y);
            _panOrigin = _translation;
            CapturePointer(e.Pointer);
            return;
        }

        CapturePointer(e.Pointer);
        _session.ActiveTool.OnPointerDown(_session.Context, BuildInput(e));
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_session is null) return;

        if (_panning)
        {
            var pp = e.GetCurrentPoint(this);
            _translation = new SKPoint(
                _panOrigin.X + ((float)pp.Position.X - _panStart.X),
                _panOrigin.Y + ((float)pp.Position.Y - _panStart.Y));
            Invalidate();
            return;
        }

        _session.ActiveTool.OnPointerMove(_session.Context, BuildInput(e));
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_session is null) return;
        if (_panning)
        {
            _panning = false;
            ReleasePointerCapture(e.Pointer);
            return;
        }
        _session.ActiveTool.OnPointerUp(_session.Context, BuildInput(e));
        ReleasePointerCapture(e.Pointer);
    }

    private void OnPointerWheel(object sender, PointerRoutedEventArgs e)
    {
        if (_session is null) return;
        var pp = e.GetCurrentPoint(this);
        float delta = pp.Properties.MouseWheelDelta;
        float factor = delta > 0 ? 1.1f : 1f / 1.1f;

        // Zoom around the cursor: keep the document point under the cursor fixed.
        var cursor = new SKPoint((float)pp.Position.X, (float)pp.Position.Y);
        var docPoint = ToDocument(pp.Position);
        _scale = Math.Clamp(_scale * factor, 0.05f, 32f);
        _translation = new SKPoint(cursor.X - docPoint.X * _scale, cursor.Y - docPoint.Y * _scale);
        Invalidate();
    }
}
