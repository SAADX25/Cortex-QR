using System;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;
using CortexQR.Core;

namespace CortexQR.Models;

public sealed class QrStylePreset
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Custom";

    public string Foreground { get; set; } = "#FF000000";
    public string Foreground2 { get; set; } = "#FF3F51B5";
    public string Background { get; set; } = "#FFFFFFFF";
    public string Finder { get; set; } = "#FF000000";
    public string InnerEye { get; set; } = "#FF000000";

    public bool UseGradient { get; set; }
    public string ModuleShape { get; set; } = "Squares";
    public string EyeShape { get; set; } = "Square";

    public string LogoPath { get; set; } = string.Empty;
    public int LogoSizePercent { get; set; } = 18;
    public bool AddLogoBackground { get; set; } = true;

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;

    [JsonIgnore]
    public bool IsBuiltIn { get; set; }
}

public sealed class PresetCardItem : ObservableObject
{
    private BitmapImage? _previewImage;
    private bool _isActive;

    public PresetCardItem(string name, string filePath, DateTimeOffset updatedUtc, bool isBuiltIn, QrStylePreset preset)
    {
        Name = name;
        FilePath = filePath;
        UpdatedUtc = updatedUtc;
        IsBuiltIn = isBuiltIn;
        Preset = preset;
    }

    public string Name { get; }
    public string FilePath { get; }
    public DateTimeOffset UpdatedUtc { get; }
    public bool IsBuiltIn { get; }
    public QrStylePreset Preset { get; }

    public string Category => string.IsNullOrWhiteSpace(Preset.Category) ? "Custom" : Preset.Category;

    public string ShortModuleShape => Preset.ModuleShape switch
    {
        "Rounded Squares" => "Rounded",
        "Dots / Circles" => "Dots",
        "Vertical Bars" => "V-Bars",
        _ => Preset.ModuleShape
    };

    public string ShortEyeShape => Preset.EyeShape switch
    {
        "Diamond Eye" => "Jewel",
        "Dot Frame" => "Dot",
        _ => Preset.EyeShape
    };

    public string ShapeTag => $"{ShortModuleShape} · {ShortEyeShape}";

    public string Subtitle => IsBuiltIn
        ? (string.IsNullOrWhiteSpace(Preset.Description) ? ShapeTag : Preset.Description)
        : ShapeTag;

    public string UpdatedLabel => IsBuiltIn
        ? Category
        : UpdatedUtc.ToLocalTime().ToString("MMM d, h:mm tt");

    public string SwatchPrimary => Preset.Foreground;
    public string SwatchSecondary => Preset.UseGradient ? Preset.Foreground2 : Preset.Finder;
    public string SwatchAccent => Preset.InnerEye;
    public string SwatchBackground => Preset.Background;

    public BitmapImage? PreviewImage
    {
        get => _previewImage;
        set => SetProperty(ref _previewImage, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }
}
