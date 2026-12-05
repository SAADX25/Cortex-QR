using System.Drawing;
using System.Windows.Media.Imaging;
using CortexQR.Models;

namespace CortexQR.Services.Interfaces;

public interface IQrGenerationService
{
    Bitmap? GenerateBitmap(string data, QrStyleOptions options);
    string GenerateSvg(string data, QrStyleOptions options);
    BitmapImage? GeneratePresetThumbnail(QrStylePreset preset);
}
