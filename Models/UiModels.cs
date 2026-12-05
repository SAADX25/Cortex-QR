using System;
using System.Windows.Media;

namespace CortexQR.Models;

public sealed record QuickPalette(
    string Name,
    Color Foreground,
    Color Foreground2,
    bool UseGradient,
    Color Background,
    Color Finder,
    Color InnerEye);

public enum ScanabilityLevel
{
    Excellent,
    Good,
    Caution,
    Poor
}

public sealed record ScanabilityReport(
    ScanabilityLevel Level,
    double ContrastRatio,
    string Label,
    string Tip);

public sealed record ExportScaleOption(
    string Label,
    string Description,
    int PixelsPerModule);

public enum ToastTone
{
    Info,
    Success,
    Warning,
    Error
}

public sealed record ToastMessage(
    string Message,
    ToastTone Tone = ToastTone.Info,
    string? ActionLabel = null,
    Action? OnAction = null);

public sealed record UserSettings(
    string LastLogoPath,
    int ExportScaleIndex,
    string PreviewBackdrop,
    bool IsDarkMode = true);
