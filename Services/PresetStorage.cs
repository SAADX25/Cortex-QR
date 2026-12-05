using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using CortexQR.Models;
using CortexQR.Services.Interfaces;

namespace CortexQR.Services;

public sealed class PresetStorage : IPresetStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly IReadOnlyList<PresetCardItem> BuiltInPresets = CreateBuiltInPresets();

    public string PresetsDirectory { get; }

    public PresetStorage(string? presetsDirectory = null)
    {
        PresetsDirectory = string.IsNullOrWhiteSpace(presetsDirectory)
            ? GetDefaultPresetsDirectory()
            : presetsDirectory;
    }

    public static string GetDefaultPresetsDirectory()
    {
        string basePath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(basePath, "CortexQR", "Presets");
    }

    public IReadOnlyList<PresetCardItem> GetBuiltInPresets() => BuiltInPresets;

    public IReadOnlyList<PresetCardItem> ListUserPresets()
    {
        Directory.CreateDirectory(PresetsDirectory);

        var list = new List<PresetCardItem>();
        foreach (string file in Directory.EnumerateFiles(PresetsDirectory, "*.json", SearchOption.TopDirectoryOnly))
        {
            try
            {
                QrStylePreset preset = LoadPreset(file);
                string displayName = string.IsNullOrWhiteSpace(preset.Name)
                    ? Path.GetFileNameWithoutExtension(file)
                    : preset.Name;

                list.Add(new PresetCardItem(displayName, file, preset.UpdatedUtc, isBuiltIn: false, preset));
            }
            catch
            {
                DateTime lastWrite = File.GetLastWriteTimeUtc(file);
                var fallback = new QrStylePreset
                {
                    Name = Path.GetFileNameWithoutExtension(file),
                    UpdatedUtc = new DateTimeOffset(lastWrite, TimeSpan.Zero)
                };
                list.Add(new PresetCardItem(fallback.Name, file, fallback.UpdatedUtc, isBuiltIn: false, fallback));
            }
        }

        return list
            .OrderByDescending(info => info.UpdatedUtc)
            .ToList();
    }

    public bool PresetExists(string presetName)
    {
        string filePath = GetPresetFilePath(presetName);
        return File.Exists(filePath);
    }

    public string SavePreset(QrStylePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        if (string.IsNullOrWhiteSpace(preset.Name))
            throw new ArgumentException("Preset name is required.", nameof(preset));

        Directory.CreateDirectory(PresetsDirectory);

        preset.Version = QrStylePreset.CurrentVersion;
        if (preset.CreatedUtc == default)
            preset.CreatedUtc = DateTimeOffset.UtcNow;
        preset.UpdatedUtc = DateTimeOffset.UtcNow;
        preset.IsBuiltIn = false;

        string filePath = GetPresetFilePath(preset.Name);
        string json = JsonSerializer.Serialize(preset, JsonOptions);
        File.WriteAllText(filePath, json, Encoding.UTF8);
        return filePath;
    }

    public QrStylePreset LoadPreset(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Preset file path is required.", nameof(filePath));

        string json = File.ReadAllText(filePath, Encoding.UTF8);
        QrStylePreset? preset = JsonSerializer.Deserialize<QrStylePreset>(json, JsonOptions);

        if (preset == null)
            throw new InvalidOperationException("Preset file could not be parsed.");

        if (string.IsNullOrWhiteSpace(preset.Name))
            preset.Name = Path.GetFileNameWithoutExtension(filePath);

        preset.IsBuiltIn = false;
        return preset;
    }

    public void DeletePreset(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Preset file path is required.", nameof(filePath));

        if (File.Exists(filePath))
            File.Delete(filePath);
    }

    public void ExportPresetToFile(QrStylePreset preset, string destinationPath)
    {
        ArgumentNullException.ThrowIfNull(preset);
        string json = JsonSerializer.Serialize(preset, JsonOptions);
        File.WriteAllText(destinationPath, json, Encoding.UTF8);
    }

    public QrStylePreset ImportPresetFromFile(string sourcePath)
    {
        QrStylePreset imported = LoadPreset(sourcePath);
        SavePreset(imported);
        return imported;
    }

    private string GetPresetFilePath(string presetName)
    {
        string fileName = SanitizeFileName(presetName);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Preset name produces an empty file name.", nameof(presetName));

        return Path.Combine(PresetsDirectory, fileName + ".json");
    }

    private static string SanitizeFileName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(name.Length);

        foreach (char c in name)
            builder.Append(invalid.Contains(c) ? '_' : c);

        return builder.ToString().Trim();
    }

    private static IReadOnlyList<PresetCardItem> CreateBuiltInPresets()
    {
        var items = new QrStylePreset[]
        {
            new()
            {
                Name = "Cortex Electric",
                Category = "Gradient",
                Description = "Signature navy-to-blue gradient with soft eyes",
                Foreground = "#FF0F172A",
                Foreground2 = "#FF2563EB",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FF1D4ED8",
                InnerEye = "#FF0F172A",
                ModuleShape = "Rounded Squares",
                EyeShape = "Rounded",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Dark Mode Glow",
                Category = "Dark",
                Description = "Ice-cyan dots glowing on deep midnight",
                Foreground = "#FFE0F2FE",
                Foreground2 = "#FF38BDF8",
                UseGradient = true,
                Background = "#FF0B1120",
                Finder = "#FF0EA5E9",
                InnerEye = "#FFF8FAFC",
                ModuleShape = "Dots / Circles",
                EyeShape = "Rounded",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Cyber Matrix",
                Category = "Dark",
                Description = "Neon emerald bars with tech-cut corners",
                Foreground = "#FF34D399",
                Foreground2 = "#FF22D3EE",
                UseGradient = true,
                Background = "#FF071311",
                Finder = "#FF10B981",
                InnerEye = "#FFECFDF5",
                ModuleShape = "Bars",
                EyeShape = "Cut",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Midnight Gold",
                Category = "Dark",
                Description = "Luxury champagne-gold diamonds on charcoal",
                Foreground = "#FFFDE68A",
                Foreground2 = "#FFF59E0B",
                UseGradient = true,
                Background = "#FF111116",
                Finder = "#FFD97706",
                InnerEye = "#FFFFFBEB",
                ModuleShape = "Diamonds",
                EyeShape = "Cut",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Ocean Liquid",
                Category = "Gradient",
                Description = "Flowing liquid pattern in deep marine & teal",
                Foreground = "#FF0C4A6E",
                Foreground2 = "#FF0891B2",
                UseGradient = true,
                Background = "#FFF8FAFC",
                Finder = "#FF0369A1",
                InnerEye = "#FF0F172A",
                ModuleShape = "Liquid",
                EyeShape = "Leaf",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Royal Violet",
                Category = "Gradient",
                Description = "Bold indigo-to-violet gradient with shield eyes",
                Foreground = "#FF312E81",
                Foreground2 = "#FF7C3AED",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FF5B21B6",
                InnerEye = "#FF1E1B4B",
                ModuleShape = "Rounded Squares",
                EyeShape = "Shield",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Sunset Coral",
                Category = "Gradient",
                Description = "Warm crimson-to-orange liquid style",
                Foreground = "#FF9A3412",
                Foreground2 = "#FFE11D48",
                UseGradient = true,
                Background = "#FFFFFBF7",
                Finder = "#FFBE123C",
                InnerEye = "#FF7C2D12",
                ModuleShape = "Liquid",
                EyeShape = "Leaf",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Neon Synthwave",
                Category = "Dark",
                Description = "Electric magenta & cyan on deep space",
                Foreground = "#FFF472B6",
                Foreground2 = "#FF38BDF8",
                UseGradient = true,
                Background = "#FF0F0A1F",
                Finder = "#FFEC4899",
                InnerEye = "#FFE0F2FE",
                ModuleShape = "Rounded Squares",
                EyeShape = "Shield",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Classic Print",
                Category = "Light",
                Description = "Maximum 21:1 monochrome for business & print",
                Foreground = "#FF000000",
                Foreground2 = "#FF000000",
                UseGradient = false,
                Background = "#FFFFFFFF",
                Finder = "#FF000000",
                InnerEye = "#FF000000",
                ModuleShape = "Squares",
                EyeShape = "Square",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Emerald Tech",
                Category = "Gradient",
                Description = "Organic forest-to-emerald dot matrix",
                Foreground = "#FF064E3B",
                Foreground2 = "#FF059669",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FF047857",
                InnerEye = "#FF064E3B",
                ModuleShape = "Dots / Circles",
                EyeShape = "Circular",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Nordic Slate",
                Category = "Light",
                Description = "Sleek horizontal pill bars in cool slate",
                Foreground = "#FF1E293B",
                Foreground2 = "#FF334155",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FF0F172A",
                InnerEye = "#FF2563EB",
                ModuleShape = "Bars",
                EyeShape = "Rounded",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Arctic Diamonds",
                Category = "Light",
                Description = "Crisp geometric cobalt diamonds on ice tint",
                Foreground = "#FF1E3A8A",
                Foreground2 = "#FF0284C7",
                UseGradient = true,
                Background = "#FFF0F7FF",
                Finder = "#FF1D4ED8",
                InnerEye = "#FF0F172A",
                ModuleShape = "Diamonds",
                EyeShape = "Circular",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Obsidian Pulse",
                Category = "Dark",
                Description = "High-contrast white bars with blue tech eyes",
                Foreground = "#FFF8FAFC",
                Foreground2 = "#FFBAE6FD",
                UseGradient = true,
                Background = "#FF0D1117",
                Finder = "#FF38BDF8",
                InnerEye = "#FFFFFFFF",
                ModuleShape = "Bars",
                EyeShape = "Cut",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Espresso Cafe",
                Category = "Light",
                Description = "Warm dark roast tones for menus & hospitality",
                Foreground = "#FF3B1F0E",
                Foreground2 = "#FF78350F",
                UseGradient = true,
                Background = "#FFFDF8F2",
                Finder = "#FF451A03",
                InnerEye = "#FF92400E",
                ModuleShape = "Rounded Squares",
                EyeShape = "Leaf",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Crimson Shield",
                Category = "Light",
                Description = "Authoritative ruby red with sharp shield frames",
                Foreground = "#FF881337",
                Foreground2 = "#FFBE123C",
                UseGradient = false,
                Background = "#FFFFFFFF",
                Finder = "#FF9F1239",
                InnerEye = "#FF1F2937",
                ModuleShape = "Squares",
                EyeShape = "Shield",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Rose Quartz",
                Category = "Light",
                Description = "Deep plum-to-rose dots on soft blush canvas",
                Foreground = "#FF581C87",
                Foreground2 = "#FFDB2777",
                UseGradient = true,
                Background = "#FFFFF7FA",
                Finder = "#FF86198F",
                InnerEye = "#FF500724",
                ModuleShape = "Dots / Circles",
                EyeShape = "Leaf",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Obsidian Gold",
                Category = "Luxury",
                Description = "Brushed champagne gold petals on matte obsidian",
                Foreground = "#FFF6D365",
                Foreground2 = "#FFD97706",
                UseGradient = true,
                Background = "#FF0A0A0D",
                Finder = "#FFF59E0B",
                InnerEye = "#FFFFFBEB",
                ModuleShape = "Classy",
                EyeShape = "Diamond Eye",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Pearl & Brass",
                Category = "Luxury",
                Description = "Warm alabaster ivory with deep antique bronze",
                Foreground = "#FF3F2B1A",
                Foreground2 = "#FF92662B",
                UseGradient = true,
                Background = "#FFFAF7F2",
                Finder = "#FF5C3D22",
                InnerEye = "#FF291B10",
                ModuleShape = "Classy",
                EyeShape = "Teardrop",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Velvet Noir",
                Category = "Luxury",
                Description = "Rose-gold starbursts on deep velvet plum",
                Foreground = "#FFFBCFE8",
                Foreground2 = "#FFE879F9",
                UseGradient = true,
                Background = "#FF120B18",
                Finder = "#FFD946EF",
                InnerEye = "#FFFDF4FF",
                ModuleShape = "Stars",
                EyeShape = "Diamond Eye",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Champagne Ivory",
                Category = "Luxury",
                Description = "Refined dark espresso & amber jewel diamonds",
                Foreground = "#FF291D12",
                Foreground2 = "#FF854D0E",
                UseGradient = true,
                Background = "#FFFFFCF5",
                Finder = "#FF713F12",
                InnerEye = "#FF1C130B",
                ModuleShape = "Diamonds",
                EyeShape = "Diamond Eye",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Social Sunset",
                Category = "Brand",
                Description = "Vibrant violet-to-coral gradient for social profiles",
                Foreground = "#FF6D28D9",
                Foreground2 = "#FFE11D48",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FFDB2777",
                InnerEye = "#FFEA580C",
                ModuleShape = "Rounded Squares",
                EyeShape = "Dot Frame",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Spotify Pulse",
                Category = "Brand",
                Description = "Vivid neon green vertical audio bars on charcoal",
                Foreground = "#FF22C55E",
                Foreground2 = "#FF4ADE80",
                UseGradient = true,
                Background = "#FF0C100E",
                Finder = "#FF16A34A",
                InnerEye = "#FFF0FDF4",
                ModuleShape = "Vertical Bars",
                EyeShape = "Dot Frame",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Stripe Fintech",
                Category = "Brand",
                Description = "Clean indigo-to-sky modern SaaS brand style",
                Foreground = "#FF3730A3",
                Foreground2 = "#FF0284C7",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FF4338CA",
                InnerEye = "#FF0F172A",
                ModuleShape = "Classy",
                EyeShape = "Dot Frame",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Cyber Split",
                Category = "Brand",
                Description = "Electric cyan & neon crimson vertical cyber bars",
                Foreground = "#FF22D3EE",
                Foreground2 = "#FFFB7185",
                UseGradient = true,
                Background = "#FF09090F",
                Finder = "#FF06B6D4",
                InnerEye = "#FFF43F5E",
                ModuleShape = "Vertical Bars",
                EyeShape = "Cut",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Aurora Borealis",
                Category = "Dark",
                Description = "Northern lights teal-to-indigo flowing liquid",
                Foreground = "#FF2DD4BF",
                Foreground2 = "#FF818CF8",
                UseGradient = true,
                Background = "#FF07131D",
                Finder = "#FF14B8A6",
                InnerEye = "#FFE0E7FF",
                ModuleShape = "Liquid",
                EyeShape = "Teardrop",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Lava Ember",
                Category = "Dark",
                Description = "Glowing ember orange & crimson stars on obsidian",
                Foreground = "#FFFB923C",
                Foreground2 = "#FFF43F5E",
                UseGradient = true,
                Background = "#FF140B0C",
                Finder = "#FFF97316",
                InnerEye = "#FFFFF7ED",
                ModuleShape = "Stars",
                EyeShape = "Cut",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Deep Space",
                Category = "Dark",
                Description = "Starlight blue constellations on cosmic midnight",
                Foreground = "#FF93C5FD",
                Foreground2 = "#FF38BDF8",
                UseGradient = true,
                Background = "#FF060A18",
                Finder = "#FF60A5FA",
                InnerEye = "#FFF8FAFC",
                ModuleShape = "Stars",
                EyeShape = "Circular",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Matcha Studio",
                Category = "Light",
                Description = "Deep organic botanical green on soft sage mist",
                Foreground = "#FF14532D",
                Foreground2 = "#FF3F6212",
                UseGradient = true,
                Background = "#FFF4FAF5",
                Finder = "#FF166534",
                InnerEye = "#FF052E16",
                ModuleShape = "Classy",
                EyeShape = "Leaf",
                LogoSizePercent = 20,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Swiss Editorial",
                Category = "Light",
                Description = "Architectural vertical bars with Swiss red accents",
                Foreground = "#FF111827",
                Foreground2 = "#FF111827",
                UseGradient = false,
                Background = "#FFFFFFFF",
                Finder = "#FF111827",
                InnerEye = "#FFDC2626",
                ModuleShape = "Vertical Bars",
                EyeShape = "Square",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Cobalt Blueprint",
                Category = "Gradient",
                Description = "Engineering blueprint white-cyan lines on cobalt",
                Foreground = "#FFFFFFFF",
                Foreground2 = "#FF7DD3FC",
                UseGradient = true,
                Background = "#FF0F274D",
                Finder = "#FF38BDF8",
                InnerEye = "#FFFFFFFF",
                ModuleShape = "Vertical Bars",
                EyeShape = "Cut",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Tropical Lagoon",
                Category = "Gradient",
                Description = "Crystal turquoise-to-azure liquid with teardrop eyes",
                Foreground = "#FF0F766E",
                Foreground2 = "#FF0284C7",
                UseGradient = true,
                Background = "#FFF0FDFA",
                Finder = "#FF0D9488",
                InnerEye = "#FF134E4A",
                ModuleShape = "Liquid",
                EyeShape = "Teardrop",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            },
            new()
            {
                Name = "Berry Spark",
                Category = "Gradient",
                Description = "Playful magenta-berry stars with soft dot eyes",
                Foreground = "#FF701A75",
                Foreground2 = "#FFE11D48",
                UseGradient = true,
                Background = "#FFFFFFFF",
                Finder = "#FF9D174D",
                InnerEye = "#FF4A044E",
                ModuleShape = "Stars",
                EyeShape = "Dot Frame",
                LogoSizePercent = 18,
                AddLogoBackground = true,
                IsBuiltIn = true
            }
        };

        return items
            .Select(p => new PresetCardItem(p.Name, string.Empty, DateTimeOffset.MinValue, isBuiltIn: true, p))
            .ToList();
    }
}
