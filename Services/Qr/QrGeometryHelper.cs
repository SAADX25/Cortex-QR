using System;
using System.Drawing;
using QRCoder;

namespace CortexQR.Services.Qr;

internal static class QrGeometryHelper
{
    public const int QuietZone = 4;
    public const int FinderSize = 7;

    public static string NormalizeShape(string? shape)
    {
        return string.IsNullOrWhiteSpace(shape)
            ? string.Empty
            : shape.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase).ToLowerInvariant();
    }

    public static bool IsLiquidShape(string normalizedShape)
    {
        return normalizedShape is "liquid" or "liquidblobs";
    }

    public static bool IsBarsShape(string normalizedShape)
    {
        return normalizedShape is "bars" or "horizontalbars" or "pills";
    }

    public static bool IsVerticalBarsShape(string normalizedShape)
    {
        return normalizedShape is "verticalbars" or "vbars" or "columns";
    }

    public static (RectangleF LogoRect, RectangleF CutoutBounds) ComputeLogoBounds(
        int canvasSize,
        int pixelsPerModule,
        int logoPixelWidth,
        int logoPixelHeight,
        int logoSizePercent,
        bool addLogoBackground)
    {
        float logoDestWidth = canvasSize * (logoSizePercent / 100f);
        float logoDestHeight = logoDestWidth;
        float aspect = (float)logoPixelWidth / Math.Max(1, logoPixelHeight);

        if (aspect > 1f)
            logoDestHeight = logoDestWidth / aspect;
        else
            logoDestWidth = logoDestHeight * aspect;

        float logoX = (canvasSize - logoDestWidth) / 2f;
        float logoY = (canvasSize - logoDestHeight) / 2f;
        var logoRect = new RectangleF(logoX, logoY, logoDestWidth, logoDestHeight);

        float cutoutPadding = addLogoBackground ? pixelsPerModule * 1.25f : 0f;
        float cutoutDiameter = Math.Max(logoDestWidth, logoDestHeight) + cutoutPadding * 2f;
        var cutoutBounds = new RectangleF(
            (canvasSize - cutoutDiameter) / 2f,
            (canvasSize - cutoutDiameter) / 2f,
            cutoutDiameter,
            cutoutDiameter);

        return (logoRect, cutoutBounds);
    }

    public static bool IsFinderPatternZone(int x, int y, int numModules)
    {
        bool inTopLeft = x >= QuietZone && x < QuietZone + FinderSize &&
                         y >= QuietZone && y < QuietZone + FinderSize;

        bool inTopRight = x >= numModules - QuietZone - FinderSize && x < numModules - QuietZone &&
                          y >= QuietZone && y < QuietZone + FinderSize;

        bool inBottomLeft = x >= QuietZone && x < QuietZone + FinderSize &&
                            y >= numModules - QuietZone - FinderSize && y < numModules - QuietZone;

        return inTopLeft || inTopRight || inBottomLeft;
    }

    public static bool IsDataModuleVisible(
        QRCodeData qrCodeData,
        int x,
        int y,
        int numModules,
        RectangleF logoCutoutBounds,
        bool addLogoBackground,
        int pixelsPerModule)
    {
        if (x < 0 || y < 0 || x >= numModules || y >= numModules)
            return false;

        if (IsFinderPatternZone(x, y, numModules))
            return false;

        if (!qrCodeData.ModuleMatrix[y][x])
            return false;

        if (addLogoBackground && !logoCutoutBounds.IsEmpty)
        {
            float rectX = x * pixelsPerModule;
            float rectY = y * pixelsPerModule;
            if (IsModuleCenterInsideEllipse(rectX, rectY, pixelsPerModule, logoCutoutBounds))
                return false;
        }

        return true;
    }

    public static bool IsModuleCenterInsideEllipse(float moduleX, float moduleY, int moduleSize, RectangleF ellipseBounds)
    {
        float centerX = moduleX + moduleSize / 2f;
        float centerY = moduleY + moduleSize / 2f;
        float radiusX = ellipseBounds.Width / 2f;
        float radiusY = ellipseBounds.Height / 2f;

        if (radiusX <= 0 || radiusY <= 0)
            return false;

        float normalizedX = (centerX - (ellipseBounds.Left + radiusX)) / radiusX;
        float normalizedY = (centerY - (ellipseBounds.Top + radiusY)) / radiusY;
        return normalizedX * normalizedX + normalizedY * normalizedY <= 1f;
    }
}
