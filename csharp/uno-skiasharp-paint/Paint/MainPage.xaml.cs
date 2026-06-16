using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Paint.Core.Model;
using Paint.Core.Tools;
using Paint.Editing;
using Paint.Plugins;
using Paint.Plugins.Abstractions;
using Paint.Serialization;
using SkiaSharp;
using Windows.UI;

namespace Paint;

public sealed partial class MainPage : Page
{
    private readonly EditorSession _session = new();
    private readonly Dictionary<ITool, ToggleButton> _toolButtons = new();
    private bool _suppressUi;
    private string _lastDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

    public MainPage()
    {
        InitializeComponent();

        Canvas.Session = _session;

        LoadPlugins();
        BuildToolPalette();
        BuildFiltersMenu();
        BuildPluginsMenu();
        BuildBlendModeCombo();
        BuildPluginPanels();

        _session.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditorSession.ActiveTool)) SyncToolSelection();
            else if (e.PropertyName is nameof(EditorSession.PrimaryColor) or nameof(EditorSession.SecondaryColor))
                SyncColorButtons();
        };
        _session.DocumentReplaced += (_, _) => { HookDocument(); RebuildLayers(); };
        _session.Tools.CollectionChanged += (_, _) => BuildToolPalette();
        _session.Filters.CollectionChanged += (_, _) => BuildFiltersMenu();
        _session.Panels.CollectionChanged += (_, _) => BuildPluginPanels();

        HookDocument();

        SyncColorButtons();
        SyncBrushControls();
        RebuildLayers();
        SyncToolSelection();
        Loaded += (_, _) => Canvas.FitToView();
    }

    // --- Plugins ------------------------------------------------------------

    private void LoadPlugins()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "plugins");
        var host = new PluginHost(_session,
            new HostInfo("Uno SkiaSharp Paint", new Version(1, 0)),
            msg => { Console.WriteLine($"[plugin] {msg}"); SetStatus(msg); });
        host.LoadFrom(folder);
        var ok = host.Results.Count(r => r.Success);
        if (host.Results.Count > 0)
            SetStatus($"Plugins: {ok}/{host.Results.Count} loaded from {folder}");
    }

    private void BuildPluginsMenu()
    {
        PluginsMenu.Items.Clear();
        var reload = new MenuFlyoutItem { Text = "Reload Plugins (additive)" };
        reload.Click += (_, _) => LoadPlugins();
        PluginsMenu.Items.Add(reload);
    }

    // --- Tool palette -------------------------------------------------------

    private void BuildToolPalette()
    {
        ToolPalette.Children.Clear();
        _toolButtons.Clear();
        foreach (var tool in _session.Tools)
        {
            var btn = new ToggleButton
            {
                Width = 40,
                Height = 40,
                Padding = new Thickness(0),
                Content = new FontIcon
                {
                    Glyph = string.IsNullOrEmpty(tool.IconGlyph) ? "" : tool.IconGlyph,
                    FontSize = 18,
                },
            };
            ToolTipService.SetToolTip(btn, tool.Name);
            var captured = tool;
            btn.Click += (_, _) => _session.ActiveTool = captured;
            _toolButtons[tool] = btn;
            ToolPalette.Children.Add(btn);
        }
        SyncToolSelection();
    }

    private void SyncToolSelection()
    {
        foreach (var (tool, btn) in _toolButtons)
            btn.IsChecked = ReferenceEquals(tool, _session.ActiveTool);
    }

    // --- Filters ------------------------------------------------------------

    private void BuildFiltersMenu()
    {
        FiltersMenu.Items.Clear();
        foreach (var filter in _session.Filters)
        {
            var item = new MenuFlyoutItem { Text = filter.Name };
            var captured = filter;
            item.Click += (_, _) =>
            {
                _session.ApplyFilter(captured);
                SetStatus($"Applied filter: {captured.Name}");
            };
            FiltersMenu.Items.Add(item);
        }
    }

    // --- Plugin panels ------------------------------------------------------

    private void BuildPluginPanels()
    {
        PluginPanelHost.Children.Clear();
        foreach (var descriptor in _session.Panels)
        {
            var header = new TextBlock
            {
                Text = descriptor.Title.ToUpperInvariant(),
                FontSize = 11,
                Opacity = 0.6,
            };
            PluginPanelHost.Children.Add(header);
            try
            {
                if (descriptor.ViewFactory() is UIElement view)
                    PluginPanelHost.Children.Add(view);
            }
            catch (Exception ex)
            {
                PluginPanelHost.Children.Add(new TextBlock { Text = $"(panel error: {ex.Message})", Opacity = 0.6 });
            }
        }
    }

    // --- Colors -------------------------------------------------------------

    private static Color ToColor(SKColor c) => Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue);
    private static SKColor ToSk(Color c) => new(c.R, c.G, c.B, c.A);

    private void SyncColorButtons()
    {
        PrimaryColorButton.Background = new SolidColorBrush(ToColor(_session.PrimaryColor));
        SecondaryColorButton.Background = new SolidColorBrush(ToColor(_session.SecondaryColor));
        PrimaryColorPicker.Color = ToColor(_session.PrimaryColor);
        SecondaryColorPicker.Color = ToColor(_session.SecondaryColor);
    }

    private void OnPrimaryColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        _session.PrimaryColor = ToSk(args.NewColor);
        PrimaryColorButton.Background = new SolidColorBrush(args.NewColor);
    }

    private void OnSecondaryColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        _session.SecondaryColor = ToSk(args.NewColor);
        SecondaryColorButton.Background = new SolidColorBrush(args.NewColor);
    }

    private void OnSwapColors(object sender, RoutedEventArgs e)
    {
        (_session.PrimaryColor, _session.SecondaryColor) = (_session.SecondaryColor, _session.PrimaryColor);
        SyncColorButtons();
    }

    // --- Brush sliders ------------------------------------------------------

    private void SyncBrushControls()
    {
        _suppressUi = true;
        SizeSlider.Value = _session.Brush.Size;
        HardnessSlider.Value = _session.Brush.Hardness;
        OpacitySlider.Value = _session.Brush.Opacity;
        FlowSlider.Value = _session.Brush.Flow;
        SpacingSlider.Value = _session.Brush.Spacing;
        PressureSize.IsChecked = _session.Brush.PressureAffectsSize;
        PressureOpacity.IsChecked = _session.Brush.PressureAffectsOpacity;
        _suppressUi = false;
        UpdateBrushLabels();
    }

    private void UpdateBrushLabels()
    {
        SizeLabel.Text = $"Size: {_session.Brush.Size:0} px";
        HardnessLabel.Text = $"Hardness: {_session.Brush.Hardness:0.00}";
        OpacityLabel.Text = $"Opacity: {_session.Brush.Opacity:0.00}";
        FlowLabel.Text = $"Flow: {_session.Brush.Flow:0.00}";
        SpacingLabel.Text = $"Spacing: {_session.Brush.Spacing:0.00}";
    }

    private void OnSizeChanged(object s, RangeBaseValueChangedEventArgs e)
    { if (_suppressUi) return; _session.Brush.Size = (float)e.NewValue; UpdateBrushLabels(); }
    private void OnHardnessChanged(object s, RangeBaseValueChangedEventArgs e)
    { if (_suppressUi) return; _session.Brush.Hardness = (float)e.NewValue; UpdateBrushLabels(); }
    private void OnOpacityChanged(object s, RangeBaseValueChangedEventArgs e)
    { if (_suppressUi) return; _session.Brush.Opacity = (float)e.NewValue; UpdateBrushLabels(); }
    private void OnFlowChanged(object s, RangeBaseValueChangedEventArgs e)
    { if (_suppressUi) return; _session.Brush.Flow = (float)e.NewValue; UpdateBrushLabels(); }
    private void OnSpacingChanged(object s, RangeBaseValueChangedEventArgs e)
    { if (_suppressUi) return; _session.Brush.Spacing = (float)e.NewValue; UpdateBrushLabels(); }
    private void OnPressureSizeChanged(object s, RoutedEventArgs e)
    { if (_suppressUi) return; _session.Brush.PressureAffectsSize = PressureSize.IsChecked == true; }
    private void OnPressureOpacityChanged(object s, RoutedEventArgs e)
    { if (_suppressUi) return; _session.Brush.PressureAffectsOpacity = PressureOpacity.IsChecked == true; }

    // --- Layers -------------------------------------------------------------

    private void BuildBlendModeCombo()
    {
        BlendModeCombo.Items.Clear();
        foreach (var mode in Enum.GetValues<LayerBlendMode>())
            BlendModeCombo.Items.Add(mode.ToString());
    }

    private void HookDocument()
    {
        _session.Document.Layers.CollectionChanged += OnLayersChanged;
        _session.Document.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PaintDocument.ActiveLayer) ||
                e.PropertyName == nameof(PaintDocument.ActiveLayerIndex))
                SyncActiveLayerControls();
        };
    }

    private void OnLayersChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildLayers();

    private void RebuildLayers()
    {
        _suppressUi = true;
        LayersList.Items.Clear();

        // Top layer first (document order is bottom-up).
        for (int i = _session.Document.Layers.Count - 1; i >= 0; i--)
        {
            var layer = _session.Document.Layers[i];
            var eye = new ToggleButton
            {
                Content = new FontIcon { Glyph = layer.IsVisible ? "" : "", FontSize = 14 },
                IsChecked = layer.IsVisible,
                Padding = new Thickness(4),
                MinWidth = 0,
            };
            var capturedLayer = layer;
            var capturedEye = eye;
            eye.Click += (_, _) =>
            {
                capturedLayer.IsVisible = capturedEye.IsChecked == true;
                ((FontIcon)capturedEye.Content).Glyph = capturedLayer.IsVisible ? "" : "";
                _session.Document.MarkDirty();
                Canvas.Invalidate();
            };

            var name = new TextBlock { Text = layer.Name, VerticalAlignment = VerticalAlignment.Center };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(eye);
            row.Children.Add(name);

            var item = new ListViewItem { Content = row, Tag = layer };
            LayersList.Items.Add(item);
            if (ReferenceEquals(layer, _session.Document.ActiveLayer))
                LayersList.SelectedItem = item;
        }
        _suppressUi = false;
        SyncActiveLayerControls();
    }

    private void OnLayerSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUi) return;
        if (LayersList.SelectedItem is ListViewItem { Tag: Layer layer })
        {
            int index = _session.Document.Layers.IndexOf(layer);
            if (index >= 0) _session.Document.ActiveLayerIndex = index;
        }
    }

    private void SyncActiveLayerControls()
    {
        var layer = _session.Document.ActiveLayer;
        if (layer is null) return;
        _suppressUi = true;
        LayerOpacitySlider.Value = layer.Opacity;
        BlendModeCombo.SelectedIndex = (int)layer.BlendMode;
        _suppressUi = false;
    }

    private void OnLayerOpacityChanged(object s, RangeBaseValueChangedEventArgs e)
    {
        if (_suppressUi) return;
        if (_session.Document.ActiveLayer is { } layer)
        {
            layer.Opacity = (float)e.NewValue;
            _session.Document.MarkDirty();
            Canvas.Invalidate();
        }
    }

    private void OnBlendModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUi) return;
        if (_session.Document.ActiveLayer is { } layer && BlendModeCombo.SelectedIndex >= 0)
        {
            layer.BlendMode = (LayerBlendMode)BlendModeCombo.SelectedIndex;
            _session.Document.MarkDirty();
            Canvas.Invalidate();
        }
    }

    private void OnAddLayer(object sender, RoutedEventArgs e) { _session.AddLayer(); SetStatus("Added layer"); }
    private void OnDuplicateLayer(object sender, RoutedEventArgs e) => _session.DuplicateActiveLayer();
    private void OnDeleteLayer(object sender, RoutedEventArgs e) => _session.RemoveActiveLayer();
    private void OnMergeDown(object sender, RoutedEventArgs e) => _session.MergeActiveLayerDown();
    private void OnLayerUp(object sender, RoutedEventArgs e) => _session.MoveActiveLayer(+1);
    private void OnLayerDown(object sender, RoutedEventArgs e) => _session.MoveActiveLayer(-1);

    // --- Edit / file --------------------------------------------------------

    private void OnUndo(object sender, RoutedEventArgs e) { _session.Undo(); SetStatus("Undo"); }
    private void OnRedo(object sender, RoutedEventArgs e) { _session.Redo(); SetStatus("Redo"); }
    private void OnClearSelection(object sender, RoutedEventArgs e) => _session.ClearSelection();

    private async void OnNew(object sender, RoutedEventArgs e)
    {
        var (ok, w, h) = await PromptForSizeAsync();
        if (!ok) return;
        _session.NewDocument(w, h, SKColors.White);
        SetStatus($"New document {w}×{h}");
    }

    private async void OnOpen(object sender, RoutedEventArgs e)
    {
        var path = await PromptForPathAsync("Open Project", Path.Combine(_lastDirectory, "untitled.paint"));
        if (path is null) return;
        try
        {
            var doc = ProjectSerializer.Load(path);
            _lastDirectory = Path.GetDirectoryName(path) ?? _lastDirectory;
            _session.AdoptDocument(doc);
            SetStatus($"Opened {path}");
        }
        catch (Exception ex) { SetStatus($"Open failed: {ex.Message}"); }
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        if (_session.Document.FilePath is { } existing)
            DoSave(existing);
        else
            await SaveAsAsync();
    }

    private async void OnSaveAs(object sender, RoutedEventArgs e) => await SaveAsAsync();

    private async Task SaveAsAsync()
    {
        var path = await PromptForPathAsync("Save Project As",
            Path.Combine(_lastDirectory, "untitled.paint"));
        if (path is null) return;
        if (!path.EndsWith(ProjectSerializer.Extension, StringComparison.OrdinalIgnoreCase))
            path += ProjectSerializer.Extension;
        DoSave(path);
    }

    private void DoSave(string path)
    {
        try
        {
            ProjectSerializer.Save(_session.Document, path);
            _lastDirectory = Path.GetDirectoryName(path) ?? _lastDirectory;
            SetStatus($"Saved {path}");
        }
        catch (Exception ex) { SetStatus($"Save failed: {ex.Message}"); }
    }

    private async void OnExportPng(object sender, RoutedEventArgs e)
    {
        var path = await PromptForPathAsync("Export PNG", Path.Combine(_lastDirectory, "export.png"));
        if (path is null) return;
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) path += ".png";
        try
        {
            ProjectSerializer.ExportPng(_session.Document, path);
            _lastDirectory = Path.GetDirectoryName(path) ?? _lastDirectory;
            SetStatus($"Exported {path}");
        }
        catch (Exception ex) { SetStatus($"Export failed: {ex.Message}"); }
    }

    // --- Dialogs ------------------------------------------------------------

    private async Task<string?> PromptForPathAsync(string title, string defaultPath)
    {
        var box = new TextBox { Text = defaultPath, AcceptsReturn = false };
        var dialog = new ContentDialog
        {
            Title = title,
            Content = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "Full file path:", Opacity = 0.7 },
                    box,
                },
            },
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(box.Text)
            ? box.Text.Trim()
            : null;
    }

    private async Task<(bool ok, int w, int h)> PromptForSizeAsync()
    {
        var wBox = new TextBox { Text = "1280", Header = "Width" };
        var hBox = new TextBox { Text = "800", Header = "Height" };
        var dialog = new ContentDialog
        {
            Title = "New Document",
            Content = new StackPanel { Spacing = 8, Children = { wBox, hBox } },
            PrimaryButtonText = "Create",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary) return (false, 0, 0);
        int w = int.TryParse(wBox.Text, out var pw) ? Math.Clamp(pw, 1, 8192) : 1280;
        int h = int.TryParse(hBox.Text, out var ph) ? Math.Clamp(ph, 1, 8192) : 800;
        return (true, w, h);
    }

    private void SetStatus(string message) => StatusText.Text = message;
}
