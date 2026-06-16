using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Paint.Core.Model;
using SkiaSharp;

namespace Paint.Serialization;

/// <summary>
/// Reads/writes the native ".paint" project format and exports flattened PNGs. A .paint file is a
/// ZIP containing manifest.json plus one PNG per layer under layers/.
/// </summary>
public static class ProjectSerializer
{
    public const string Extension = ".paint";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static void Save(PaintDocument document, string path)
    {
        using var stream = File.Create(path);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Create);

        var manifest = new ProjectManifest
        {
            Width = document.Width,
            Height = document.Height,
            ActiveLayerIndex = document.ActiveLayerIndex,
            Layers = document.Layers.Select((l, i) => new LayerManifest
            {
                File = $"layers/{i:D4}.png",
                Name = l.Name,
                Opacity = l.Opacity,
                Visible = l.IsVisible,
                Locked = l.IsLocked,
                BlendMode = l.BlendMode,
            }).ToList(),
        };

        var manifestEntry = zip.CreateEntry("manifest.json", CompressionLevel.Optimal);
        using (var ms = manifestEntry.Open())
            JsonSerializer.Serialize(ms, manifest, JsonOptions);

        for (int i = 0; i < document.Layers.Count; i++)
        {
            var entry = zip.CreateEntry($"layers/{i:D4}.png", CompressionLevel.Optimal);
            using var es = entry.Open();
            using var image = SKImage.FromBitmap(document.Layers[i].Bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            data.SaveTo(es);
        }

        document.FilePath = path;
        document.IsDirty = false;
    }

    public static PaintDocument Load(string path)
    {
        using var stream = File.OpenRead(path);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);

        var manifestEntry = zip.GetEntry("manifest.json")
            ?? throw new InvalidDataException("Not a valid .paint file (missing manifest.json).");

        ProjectManifest manifest;
        using (var ms = manifestEntry.Open())
            manifest = JsonSerializer.Deserialize<ProjectManifest>(ms, JsonOptions)
                ?? throw new InvalidDataException("Corrupt manifest.json.");

        var document = new PaintDocument(manifest.Width, manifest.Height);
        foreach (var lm in manifest.Layers)
        {
            var entry = zip.GetEntry(lm.File);
            var layer = new Layer(manifest.Width, manifest.Height, lm.Name)
            {
                Opacity = lm.Opacity,
                IsVisible = lm.Visible,
                IsLocked = lm.Locked,
                BlendMode = lm.BlendMode,
            };
            if (entry is not null)
            {
                using var es = entry.Open();
                using var ms = new MemoryStream();
                es.CopyTo(ms);
                ms.Position = 0;
                using var decoded = SKBitmap.Decode(ms);
                if (decoded is not null)
                {
                    using var canvas = layer.CreateCanvas();
                    canvas.Clear(SKColors.Transparent);
                    canvas.DrawBitmap(decoded, 0, 0);
                }
            }
            document.Layers.Add(layer);
        }

        document.ActiveLayerIndex = manifest.ActiveLayerIndex;
        document.FilePath = path;
        document.IsDirty = false;
        return document;
    }

    /// <summary>Export the flattened document as a PNG.</summary>
    public static void ExportPng(PaintDocument document, string path)
    {
        using var data = Paint.Core.Rendering.DocumentRenderer.EncodePng(document);
        using var file = File.Create(path);
        data.SaveTo(file);
    }

    private sealed class ProjectManifest
    {
        public int Version { get; set; } = 1;
        public int Width { get; set; }
        public int Height { get; set; }
        public int ActiveLayerIndex { get; set; }
        public List<LayerManifest> Layers { get; set; } = new();
    }

    private sealed class LayerManifest
    {
        public string File { get; set; } = "";
        public string Name { get; set; } = "";
        public float Opacity { get; set; } = 1f;
        public bool Visible { get; set; } = true;
        public bool Locked { get; set; }
        public LayerBlendMode BlendMode { get; set; } = LayerBlendMode.Normal;
    }
}
