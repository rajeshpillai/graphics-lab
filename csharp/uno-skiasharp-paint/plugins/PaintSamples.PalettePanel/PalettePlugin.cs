using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Paint.Plugins.Abstractions;
using SkiaSharp;
using Windows.UI;

namespace PaintSamples.PalettePanel;

/// <summary>
/// Sample plugin that contributes a dockable UI panel — a clickable color swatch palette. Built as
/// an Uno class library so it can construct real <see cref="UIElement"/>s; the host shares its
/// Uno/WinUI assemblies with the plugin so the control types unify across the load-context boundary.
/// </summary>
public sealed class PalettePlugin : IPaintPlugin
{
    public string Name => "Sample Palette Panel";
    public string Author => "graphics-labs";
    public Version Version => new(1, 0, 0);

    public void Initialize(IPluginRegistry registry)
    {
        registry.Log($"{Name} contributing a swatch palette panel");
        registry.RegisterPanel(new PanelDescriptor(
            id: "sample.palette",
            title: "Plugin Palette",
            viewFactory: () => BuildPalette(registry.Editor),
            dock: PanelDock.Right));
    }

    private static readonly SKColor[] Swatches =
    {
        new(0x00, 0x00, 0x00), new(0x44, 0x44, 0x44), new(0x88, 0x88, 0x88), new(0xFF, 0xFF, 0xFF),
        new(0xE6, 0x19, 0x4B), new(0xF5, 0x82, 0x31), new(0xFF, 0xE1, 0x19), new(0x3C, 0xB4, 0x4B),
        new(0x43, 0x63, 0xD8), new(0x91, 0x1E, 0xB4), new(0x46, 0xF0, 0xF0), new(0xF0, 0x32, 0xE6),
        new(0xBF, 0xEF, 0x45), new(0xFA, 0xBE, 0xD4), new(0x9A, 0x63, 0x24), new(0x80, 0x00, 0x00),
        new(0x80, 0x80, 0x00), new(0x00, 0x80, 0x80), new(0x00, 0x00, 0x80), new(0xA9, 0xA9, 0xA9),
    };

    private static UIElement BuildPalette(IEditorServices editor)
    {
        const int columns = 5;
        int rows = (Swatches.Length + columns - 1) / columns;

        var grid = new Grid { ColumnSpacing = 4, RowSpacing = 4 };
        for (int c = 0; c < columns; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (int r = 0; r < rows; r++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int i = 0; i < Swatches.Length; i++)
        {
            var sk = Swatches[i];
            var btn = new Button
            {
                Width = 32,
                Height = 32,
                Padding = new Thickness(0),
                Background = new SolidColorBrush(Color.FromArgb(255, sk.Red, sk.Green, sk.Blue)),
            };
            ToolTipService.SetToolTip(btn, $"#{sk.Red:X2}{sk.Green:X2}{sk.Blue:X2}");
            btn.Click += (_, _) =>
            {
                editor.PrimaryColor = sk;
                editor.RequestRepaint();
            };
            Grid.SetColumn(btn, i % columns);
            Grid.SetRow(btn, i / columns);
            grid.Children.Add(btn);
        }

        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = "Click a swatch to set the brush color.", Opacity = 0.7, FontSize = 12, TextWrapping = TextWrapping.Wrap },
                grid,
            },
        };
    }
}
