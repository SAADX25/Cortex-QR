using System;
using System.Windows.Media;
using CortexQR.Models;
using DrawingColor = System.Drawing.Color;

namespace CortexQR.Helpers;

public static class ColorHelper
{
    public static string ToHex(Color color, bool includeAlpha = true)
    {
        if (includeAlpha || color.A < 255)
            return $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    public static bool TryParse(string? input, out Color color)
    {
        color = Colors.Black;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        try
        {
            string raw = input.Trim();
            if (!raw.StartsWith('#'))
                raw = '#' + raw;

            object? converted = ColorConverter.ConvertFromString(raw);
            if (converted is Color parsed)
            {
                color = parsed;
                return true;
            }
        }
        catch
        {
            // Invalid color format
        }

        return false;
    }

    public static Color ParseOrDefault(string? value, Color fallback)
    {
        return TryParse(value, out Color parsed) ? parsed : fallback;
    }

    public static DrawingColor ToDrawingColor(Color color)
    {
        return DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
    }

    /// <summary>
    /// Computes the WCAG 2.1 contrast ratio (1.0 to 21.0) between two colors.
    /// Semi-transparent foregrounds are alpha-composited over the background first.
    /// </summary>
    public static double CalculateContrastRatio(Color foreground, Color background)
    {
        Color compositeBg = background.A < 255
            ? AlphaComposite(background, Colors.White)
            : background;

        Color compositeFg = foreground.A < 255
            ? AlphaComposite(foreground, compositeBg)
            : foreground;

        double l1 = RelativeLuminance(compositeFg);
        double l2 = RelativeLuminance(compositeBg);
        double lighter = Math.Max(l1, l2);
        double darker = Math.Min(l1, l2);

        return (lighter + 0.05) / (darker + 0.05);
    }

    public static ScanabilityReport EvaluateScanability(QrStyleOptions style)
    {
        double fgContrast = CalculateContrastRatio(style.Foreground, style.Background);
        double minContrast = fgContrast;

        if (style.UseGradient)
        {
            double fg2Contrast = CalculateContrastRatio(style.Foreground2, style.Background);
            minContrast = Math.Min(minContrast, fg2Contrast);
        }

        double finderContrast = CalculateContrastRatio(style.Finder, style.Background);
        minContrast = Math.Min(minContrast, finderContrast);

        bool hasLogo = !string.IsNullOrWhiteSpace(style.LogoPath);
        bool largeLogo = hasLogo && style.LogoSizePercent >= 29;

        if (minContrast < 2.6)
        {
            return new ScanabilityReport(
                ScanabilityLevel.Poor,
                minContrast,
                $"Low Contrast ({minContrast:0.0}:1)",
                "Most cameras will fail to read this QR code. Increase contrast between foreground and background.");
        }

        if (minContrast < 4.5 || largeLogo)
        {
            string tip = largeLogo
                ? $"Logo size ({style.LogoSizePercent}%) is near the error-correction limit. Keep logos ≤ 25% for reliable scanning."
                : "Moderate contrast. Test scanning under dim lighting before printing.";

            return new ScanabilityReport(
                ScanabilityLevel.Caution,
                minContrast,
                largeLogo ? $"Large Logo ({style.LogoSizePercent}%)" : $"Fair Contrast ({minContrast:0.0}:1)",
                tip);
        }

        if (minContrast >= 7.0)
        {
            return new ScanabilityReport(
                ScanabilityLevel.Excellent,
                minContrast,
                $"High Scanability ({minContrast:0.0}:1)",
                "Crisp contrast with ECC-H error correction — ideal for screens and print.");
        }

        return new ScanabilityReport(
            ScanabilityLevel.Good,
            minContrast,
            $"Good Scanability ({minContrast:0.0}:1)",
            "Readable by modern smartphone cameras.");
    }

    private static Color AlphaComposite(Color fg, Color bg)
    {
        double a = fg.A / 255.0;
        byte r = (byte)Math.Round(fg.R * a + bg.R * (1 - a));
        byte g = (byte)Math.Round(fg.G * a + bg.G * (1 - a));
        byte b = (byte)Math.Round(fg.B * a + bg.B * (1 - a));
        return Color.FromRgb(r, g, b);
    }

    private static double RelativeLuminance(Color c)
    {
        static double Linearize(byte channel)
        {
            double s = channel / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linearize(c.R) + 0.7152 * Linearize(c.G) + 0.0722 * Linearize(c.B);
    }
}
