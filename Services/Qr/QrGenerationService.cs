using System.Drawing;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CortexQR.Helpers;
using CortexQR.Models;
using CortexQR.Services.Interfaces;
using QRCoder;

namespace CortexQR.Services.Qr;

public sealed class QrGenerationService : IQrGenerationService
{
    private readonly QrBitmapRenderer _bitmapRenderer = new();
    private readonly QrSvgRenderer _svgRenderer = new();

    public Bitmap? GenerateBitmap(string data, QrStyleOptions options)
    {
        if (string.IsNullOrWhiteSpace(data))
            return null;

        using var generator = new QRCodeGenerator();
        using QRCodeData qrCodeData = generator.CreateQrCode(data, QRCodeGenerator.ECCLevel.H);
        return _bitmapRenderer.Render(qrCodeData, options);
    }

    public string GenerateSvg(string data, QrStyleOptions options)
    {
        if (string.IsNullOrWhiteSpace(data))
            return string.Empty;

        using var generator = new QRCodeGenerator();
        using QRCodeData qrCodeData = generator.CreateQrCode(data, QRCodeGenerator.ECCLevel.H);
        return _svgRenderer.Render(qrCodeData, options);
    }

    public BitmapImage? GeneratePresetThumbnail(QrStylePreset preset)
    {
        var options = new QrStyleOptions(
            Foreground: ColorHelper.ParseOrDefault(preset.Foreground, Colors.Black),
            Foreground2: ColorHelper.ParseOrDefault(preset.Foreground2, Colors.Blue),
            UseGradient: preset.UseGradient,
            Background: ColorHelper.ParseOrDefault(preset.Background, Colors.White),
            Finder: ColorHelper.ParseOrDefault(preset.Finder, Colors.Black),
            InnerEye: ColorHelper.ParseOrDefault(preset.InnerEye, Colors.Black),
            ModuleShape: string.IsNullOrWhiteSpace(preset.ModuleShape) ? "Squares" : preset.ModuleShape,
            EyeShape: string.IsNullOrWhiteSpace(preset.EyeShape) ? "Square" : preset.EyeShape,
            LogoPath: string.Empty,
            LogoSizePercent: 18,
            AddLogoBackground: true,
            PixelsPerModule: 8);

        using var generator = new QRCodeGenerator();
        using QRCodeData qrCodeData = generator.CreateQrCode("CORTEX", QRCodeGenerator.ECCLevel.M);
        using Bitmap bmp = _bitmapRenderer.Render(qrCodeData, options);
        return ImageHelper.ConvertBitmapToBitmapSource(bmp);
    }
}
