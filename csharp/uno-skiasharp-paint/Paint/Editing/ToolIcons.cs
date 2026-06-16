using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Paint.Core.Tools;
using XamlPath = Microsoft.UI.Xaml.Shapes.Path;

namespace Paint.Editing;

/// <summary>
/// Distinct vector icons for each tool, drawn as <see cref="Path"/> geometry so they render
/// identically on every platform (no icon-font dependency — important on Linux/X11 where Segoe
/// symbol fonts are absent). Built-in tools are matched by id; plugin tools fall back to their
/// glyph or an initial.
/// </summary>
public static class ToolIcons
{
    // Path mini-language geometries, authored on a ~24x24 grid. "F0" = even-odd fill (for hollow
    // frames/rings).
    private static readonly Dictionary<string, string> Geometries = new()
    {
        ["brush"]          = "M14 3 L21 10 L12 18 L9 15 Z M8 16 L4 21 L9 18 Z",
        ["eraser"]         = "F0 M4 14 L12 6 L19 13 L13 19 L8 19 Z M9.5 16.5 L13 20 L16 17 L12.5 13.5 Z",
        ["fill"]           = "M6 10 L18 10 L15 20 L9 20 Z M11 4 L13 4 L13 10 L11 10 Z "
                            + "M19 13 C21 16 21 19 19 19 C17 19 17 16 19 13 Z",
        ["shape.line"]     = "M4 18 L6 20 L20 6 L18 4 Z",
        ["shape.rect"]     = "F0 M4 6 L20 6 L20 18 L4 18 Z M7 9 L7 15 L17 15 L17 9 Z",
        ["shape.ellipse"]  = "F0 M12 5 A7 6 0 1 0 12.01 5 Z M12 9 A3 2.5 0 1 0 12.01 9 Z",
        ["select.rect"]    = "M3 3 H10 V5 H5 V10 H3 Z M21 3 H14 V5 H19 V10 H21 Z "
                            + "M3 21 H10 V19 H5 V14 H3 Z M21 21 H14 V19 H19 V14 H21 Z",
        ["select.ellipse"] = "F0 M12 5 A7 6 0 1 0 12.01 5 Z M12 9 A3 2.5 0 1 0 12.01 9 Z M11 11 H13 V13 H11 Z",
        ["move"]           = "M12 2 L8 6 H11 V11 H6 V8 L2 12 L6 16 V13 H11 V18 H8 L12 22 "
                            + "L16 18 H13 V13 H18 V16 L22 12 L18 8 V11 H13 V6 H16 Z",
        // Sample plugin tool — scattered dots (airbrush).
        ["sample.spray"]   = "M7 7 h2 v2 h-2 Z M12 5 h2 v2 h-2 Z M16 9 h2 v2 h-2 Z M9 12 h2 v2 h-2 Z "
                            + "M14 13 h2 v2 h-2 Z M11 17 h2 v2 h-2 Z M17 15 h2 v2 h-2 Z M6 15 h2 v2 h-2 Z",
    };

    /// <summary>Build an icon element for a tool: a vector path when known, else glyph/initial.</summary>
    public static UIElement BuildIcon(ITool tool)
    {
        if (Geometries.TryGetValue(tool.Id, out var data) && TryParse(data, out var geometry))
        {
            return new XamlPath
            {
                Data = geometry,
                Fill = ForegroundBrush(),
                Stretch = Stretch.Uniform,
                Width = 22,
                Height = 22,
            };
        }

        if (!string.IsNullOrWhiteSpace(tool.IconGlyph))
            return new FontIcon { Glyph = tool.IconGlyph, FontSize = 18 };

        // Last resort: first letter of the tool name.
        return new TextBlock
        {
            Text = string.IsNullOrEmpty(tool.Name) ? "?" : tool.Name[..1].ToUpperInvariant(),
            FontSize = 16,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
        };
    }

    private static Brush ForegroundBrush()
    {
        if (Application.Current.Resources.TryGetValue("SystemControlForegroundBaseHighBrush", out var b)
            && b is Brush brush)
            return brush;
        return new SolidColorBrush(Microsoft.UI.Colors.White);
    }

    private static bool TryParse(string data, out Geometry geometry)
    {
        try
        {
            geometry = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), data);
            return geometry is not null;
        }
        catch
        {
            geometry = null!;
            return false;
        }
    }
}
