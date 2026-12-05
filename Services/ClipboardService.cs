using System.Drawing;
using System.Windows;
using System.Windows.Media.Imaging;
using CortexQR.Helpers;
using CortexQR.Services.Interfaces;

namespace CortexQR.Services;

public sealed class ClipboardService : IClipboardService
{
    public void SetImage(Bitmap bitmap)
    {
        BitmapImage source = ImageHelper.ConvertBitmapToBitmapSource(bitmap);
        Clipboard.SetImage(source);
    }

    public void SetText(string text)
    {
        if (!string.IsNullOrEmpty(text))
            Clipboard.SetText(text);
    }

    public string GetText()
    {
        return Clipboard.ContainsText() ? Clipboard.GetText() : string.Empty;
    }
}
