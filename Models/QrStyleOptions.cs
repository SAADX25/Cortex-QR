using System.Windows.Media;

namespace CortexQR.Models;

public sealed record QrStyleOptions(
    Color Foreground,
    Color Foreground2,
    bool UseGradient,
    Color Background,
    Color Finder,
    Color InnerEye,
    string ModuleShape,
    string EyeShape,
    string LogoPath,
    int LogoSizePercent,
    bool AddLogoBackground,
    int PixelsPerModule = 20)
{
    public static QrStyleOptions Default => new(
        Foreground: Colors.Black,
        Foreground2: Color.FromRgb(0x3F, 0x51, 0xB5),
        UseGradient: false,
        Background: Colors.White,
        Finder: Colors.Black,
        InnerEye: Colors.Black,
        ModuleShape: "Squares",
        EyeShape: "Square",
        LogoPath: string.Empty,
        LogoSizePercent: 18,
        AddLogoBackground: true,
        PixelsPerModule: 20);
}
