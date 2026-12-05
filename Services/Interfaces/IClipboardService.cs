using System.Drawing;

namespace CortexQR.Services.Interfaces;

public interface IClipboardService
{
    void SetImage(Bitmap bitmap);
    void SetText(string text);
    string GetText();
}
