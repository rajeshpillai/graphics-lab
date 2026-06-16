using SkiaSharp;

namespace Paint.Core.Tools;

public enum PointerKind { Mouse, Pen, Touch }

[Flags]
public enum InputModifiers
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
}

/// <summary>
/// A UI-agnostic pointer sample in document coordinates. The app translates Uno's
/// PointerRoutedEventArgs into this so Paint.Core never depends on the UI framework.
/// </summary>
public readonly record struct PointerInput(
    SKPoint Position,
    float Pressure,
    PointerKind Kind,
    InputModifiers Modifiers,
    bool IsEraserTip)
{
    /// <summary>Pressure to use, treating non-pen devices (which report a constant 0.5) as full.</summary>
    public float EffectivePressure => Kind == PointerKind.Pen ? Pressure : 1f;

    public bool HasModifier(InputModifiers m) => (Modifiers & m) == m;
}
