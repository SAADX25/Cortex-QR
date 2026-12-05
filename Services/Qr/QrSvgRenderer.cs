using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using CortexQR.Helpers;
using CortexQR.Models;
using QRCoder;

namespace CortexQR.Services.Qr;

internal sealed class QrSvgRenderer
{
    public string Render(QRCodeData qrCodeData, QrStyleOptions options)
    {
        const int pixelsPerModule = 20;
        int numModules = qrCodeData.ModuleMatrix.Count;
        int size = numModules * pixelsPerModule;

        int topLeftEyeX = QrGeometryHelper.QuietZone;
        int topLeftEyeY = QrGeometryHelper.QuietZone;
        int topRightEyeX = numModules - QrGeometryHelper.QuietZone - QrGeometryHelper.FinderSize;
        int topRightEyeY = QrGeometryHelper.QuietZone;
        int bottomLeftEyeX = QrGeometryHelper.QuietZone;
        int bottomLeftEyeY = numModules - QrGeometryHelper.QuietZone - QrGeometryHelper.FinderSize;

        string normalizedModuleShape = QrGeometryHelper.NormalizeShape(options.ModuleShape);
        string normalizedEyeShape = QrGeometryHelper.NormalizeShape(options.EyeShape);
        bool isLiquidModule = QrGeometryHelper.IsLiquidShape(normalizedModuleShape);
        bool isBarsModule = QrGeometryHelper.IsBarsShape(normalizedModuleShape);
        bool isVerticalBarsModule = QrGeometryHelper.IsVerticalBarsShape(normalizedModuleShape);

        Color fgColor = ColorHelper.ToDrawingColor(options.Foreground);
        Color fg2Color = ColorHelper.ToDrawingColor(options.Foreground2);
        Color bgColor = ColorHelper.ToDrawingColor(options.Background);
        Color finderColor = ColorHelper.ToDrawingColor(options.Finder);
        Color innerEyeColor = ColorHelper.ToDrawingColor(options.InnerEye);

        RectangleF logoRect = RectangleF.Empty;
        RectangleF logoCutoutBounds = RectangleF.Empty;
        string? logoDataUri = null;

        using (Bitmap? logo = ImageHelper.LoadGdiBitmapNoLock(options.LogoPath))
        {
            if (logo != null)
            {
                (logoRect, logoCutoutBounds) = QrGeometryHelper.ComputeLogoBounds(
                    size,
                    pixelsPerModule,
                    logo.Width,
                    logo.Height,
                    options.LogoSizePercent,
                    options.AddLogoBackground);

                logoDataUri = BuildImageDataUri(options.LogoPath);
            }
        }

        string dataFill = options.UseGradient ? "url(#dataGradient)" : ToSvgColor(fgColor);

        var svg = new StringBuilder(16_384);
        svg.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" viewBox="0 0 {size} {size}" shape-rendering="geometricPrecision">"""));

        if (options.UseGradient)
        {
            svg.AppendLine("  <defs>");
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""    <linearGradient id="dataGradient" x1="0" y1="0" x2="{size}" y2="{size}" gradientUnits="userSpaceOnUse">"""));
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""      <stop offset="0%" stop-color="{ToSvgColor(fgColor)}" stop-opacity="{ToSvgOpacity(fgColor)}" />"""));
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""      <stop offset="100%" stop-color="{ToSvgColor(fg2Color)}" stop-opacity="{ToSvgOpacity(fg2Color)}" />"""));
            svg.AppendLine("    </linearGradient>");
            svg.AppendLine("  </defs>");
        }

        AppendRect(svg, 0, 0, size, size, bgColor);

        for (int y = 0; y < numModules; y++)
        {
            for (int x = 0; x < numModules; x++)
            {
                if (!QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule))
                    continue;

                float rectX = x * pixelsPerModule;
                float rectY = y * pixelsPerModule;

                if (isLiquidModule)
                {
                    bool hasTop = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y - 1, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                    bool hasRight = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x + 1, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                    bool hasBottom = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y + 1, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                    bool hasLeft = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x - 1, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);

                    AppendLiquidModule(svg, rectX, rectY, pixelsPerModule, hasTop, hasRight, hasBottom, hasLeft, dataFill, options.UseGradient ? null : fgColor);
                }
                else if (isBarsModule)
                {
                    bool hasRight = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x + 1, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                    bool hasLeft = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x - 1, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);

                    AppendBarModule(svg, rectX, rectY, pixelsPerModule, hasLeft, hasRight, dataFill, options.UseGradient ? null : fgColor);
                }
                else if (isVerticalBarsModule)
                {
                    bool hasTop = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y - 1, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                    bool hasBottom = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y + 1, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);

                    AppendVerticalBarModule(svg, rectX, rectY, pixelsPerModule, hasTop, hasBottom, dataFill, options.UseGradient ? null : fgColor);
                }
                else
                {
                    AppendModule(svg, rectX, rectY, pixelsPerModule, normalizedModuleShape, dataFill, options.UseGradient ? null : fgColor);
                }
            }
        }

        AppendRect(svg, topLeftEyeX * pixelsPerModule, topLeftEyeY * pixelsPerModule, pixelsPerModule * 7, pixelsPerModule * 7, bgColor);
        AppendRect(svg, topRightEyeX * pixelsPerModule, topRightEyeY * pixelsPerModule, pixelsPerModule * 7, pixelsPerModule * 7, bgColor);
        AppendRect(svg, bottomLeftEyeX * pixelsPerModule, bottomLeftEyeY * pixelsPerModule, pixelsPerModule * 7, pixelsPerModule * 7, bgColor);

        AppendFinderEye(svg, finderColor, innerEyeColor, bgColor, topLeftEyeX, topLeftEyeY, pixelsPerModule, normalizedEyeShape);
        AppendFinderEye(svg, finderColor, innerEyeColor, bgColor, topRightEyeX, topRightEyeY, pixelsPerModule, normalizedEyeShape);
        AppendFinderEye(svg, finderColor, innerEyeColor, bgColor, bottomLeftEyeX, bottomLeftEyeY, pixelsPerModule, normalizedEyeShape);

        if (logoDataUri != null)
        {
            if (options.AddLogoBackground)
            {
                AppendEllipse(
                    svg,
                    logoCutoutBounds.Left + logoCutoutBounds.Width / 2f,
                    logoCutoutBounds.Top + logoCutoutBounds.Height / 2f,
                    logoCutoutBounds.Width / 2f,
                    logoCutoutBounds.Height / 2f,
                    bgColor);
            }

            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <image href="{XmlEscape(logoDataUri)}" x="{F(logoRect.X)}" y="{F(logoRect.Y)}" width="{F(logoRect.Width)}" height="{F(logoRect.Height)}" preserveAspectRatio="xMidYMid meet" />"""));
        }

        svg.AppendLine("</svg>");
        return svg.ToString();
    }

    private static void AppendModule(StringBuilder svg, float x, float y, int pixelsPerModule, string moduleShape, string fill, Color? solidColor)
    {
        if (moduleShape is "stars" or "star" or "sparkle")
        {
            float cx = x + pixelsPerModule / 2f;
            float cy = y + pixelsPerModule / 2f;
            float o = pixelsPerModule * 0.49f;
            float i = pixelsPerModule * 0.25f;
            svg.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"""  <polygon points="{F(cx)},{F(cy - o)} {F(cx + i)},{F(cy - i)} {F(cx + o)},{F(cy)} {F(cx + i)},{F(cy + i)} {F(cx)},{F(cy + o)} {F(cx - i)},{F(cy + i)} {F(cx - o)},{F(cy)} {F(cx - i)},{F(cy - i)}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        if (moduleShape is "classy" or "petal" or "classyrounded")
        {
            float pad = pixelsPerModule * 0.04f;
            float size = pixelsPerModule - pad * 2f;
            float r = size * 0.48f;
            string path = CreateCustomRoundedRectangleSvgPath(new RectangleF(x + pad, y + pad, size, size), r, 0f, r, 0f);
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{path}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        if (moduleShape is "diamonds" or "diamond")
        {
            float cx = x + pixelsPerModule / 2f;
            float cy = y + pixelsPerModule / 2f;
            float half = pixelsPerModule * 0.48f;
            svg.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"""  <polygon points="{F(cx)},{F(cy - half)} {F(cx + half)},{F(cy)} {F(cx)},{F(cy + half)} {F(cx - half)},{F(cy)}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        if (moduleShape is "dots" or "dots/circles")
        {
            float diameter = pixelsPerModule * 0.92f;
            float padding = (pixelsPerModule - diameter) / 2f;
            AppendCircle(svg, x + padding + diameter / 2f, y + padding + diameter / 2f, diameter / 2f, fill, solidColor);
            return;
        }

        if (moduleShape is "roundedsquares" or "rounded")
        {
            float moduleSize = pixelsPerModule * 0.94f;
            float padding = (pixelsPerModule - moduleSize) / 2f;
            float radius = moduleSize * 0.32f;
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <rect x="{F(x + padding)}" y="{F(y + padding)}" width="{F(moduleSize)}" height="{F(moduleSize)}" rx="{F(radius)}" ry="{F(radius)}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <rect x="{F(x)}" y="{F(y)}" width="{pixelsPerModule}" height="{pixelsPerModule}" {SvgFill(fill, solidColor)} />"""));
    }

    private static void AppendLiquidModule(
        StringBuilder svg,
        float x,
        float y,
        int pixelsPerModule,
        bool hasTop,
        bool hasRight,
        bool hasBottom,
        bool hasLeft,
        string fill,
        Color? solidColor)
    {
        float radius = pixelsPerModule * 0.5f;
        float rtl = (!hasTop && !hasLeft) ? radius : 0f;
        float rtr = (!hasTop && !hasRight) ? radius : 0f;
        float rbr = (!hasBottom && !hasRight) ? radius : 0f;
        float rbl = (!hasBottom && !hasLeft) ? radius : 0f;

        if (rtl == 0f && rtr == 0f && rbr == 0f && rbl == 0f)
        {
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <rect x="{F(x)}" y="{F(y)}" width="{pixelsPerModule}" height="{pixelsPerModule}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        string path = CreateCustomRoundedRectangleSvgPath(new RectangleF(x, y, pixelsPerModule, pixelsPerModule), rtl, rtr, rbr, rbl);
        svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{path}" {SvgFill(fill, solidColor)} />"""));
    }

    private static void AppendBarModule(
        StringBuilder svg,
        float x,
        float y,
        int pixelsPerModule,
        bool hasLeft,
        bool hasRight,
        string fill,
        Color? solidColor)
    {
        float vPad = pixelsPerModule * 0.11f;
        float barHeight = pixelsPerModule - vPad * 2f;
        float radius = barHeight / 2f;
        float leftPad = hasLeft ? 0f : pixelsPerModule * 0.06f;
        float rightPad = hasRight ? 0f : pixelsPerModule * 0.06f;
        float rtl = hasLeft ? 0f : radius;
        float rbl = hasLeft ? 0f : radius;
        float rtr = hasRight ? 0f : radius;
        float rbr = hasRight ? 0f : radius;

        var rect = new RectangleF(x + leftPad, y + vPad, pixelsPerModule - leftPad - rightPad, barHeight);
        if (rtl == 0f && rtr == 0f)
        {
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <rect x="{F(rect.X)}" y="{F(rect.Y)}" width="{F(rect.Width)}" height="{F(rect.Height)}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        string path = CreateCustomRoundedRectangleSvgPath(rect, rtl, rtr, rbr, rbl);
        svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{path}" {SvgFill(fill, solidColor)} />"""));
    }

    private static void AppendVerticalBarModule(
        StringBuilder svg,
        float x,
        float y,
        int pixelsPerModule,
        bool hasTop,
        bool hasBottom,
        string fill,
        Color? solidColor)
    {
        float hPad = pixelsPerModule * 0.11f;
        float barWidth = pixelsPerModule - hPad * 2f;
        float radius = barWidth / 2f;
        float topPad = hasTop ? 0f : pixelsPerModule * 0.06f;
        float bottomPad = hasBottom ? 0f : pixelsPerModule * 0.06f;
        float rtl = hasTop ? 0f : radius;
        float rtr = hasTop ? 0f : radius;
        float rbl = hasBottom ? 0f : radius;
        float rbr = hasBottom ? 0f : radius;

        var rect = new RectangleF(x + hPad, y + topPad, barWidth, pixelsPerModule - topPad - bottomPad);
        if (rtl == 0f && rbl == 0f)
        {
            svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <rect x="{F(rect.X)}" y="{F(rect.Y)}" width="{F(rect.Width)}" height="{F(rect.Height)}" {SvgFill(fill, solidColor)} />"""));
            return;
        }

        string path = CreateCustomRoundedRectangleSvgPath(rect, rtl, rtr, rbr, rbl);
        svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{path}" {SvgFill(fill, solidColor)} />"""));
    }

    private static void AppendFinderEye(StringBuilder svg, Color outerColor, Color innerColor, Color bgColor, int moduleX, int moduleY, int pixelsPerModule, string eyeShape)
    {
        float x = moduleX * pixelsPerModule;
        float y = moduleY * pixelsPerModule;
        var outer = new RectangleF(x, y, pixelsPerModule * 7f, pixelsPerModule * 7f);
        var middle = new RectangleF(x + pixelsPerModule, y + pixelsPerModule, pixelsPerModule * 5f, pixelsPerModule * 5f);
        var inner = new RectangleF(x + pixelsPerModule * 2f, y + pixelsPerModule * 2f, pixelsPerModule * 3f, pixelsPerModule * 3f);

        if (eyeShape is "dotframe" or "softdot")
        {
            AppendEyeShape(svg, outer, "rounded", pixelsPerModule * 1.6f, outerColor);
            AppendEyeShape(svg, middle, "rounded", pixelsPerModule * 1.15f, bgColor);
            AppendEllipse(svg, inner.Left + inner.Width / 2f, inner.Top + inner.Height / 2f, inner.Width / 2f, inner.Height / 2f, innerColor);
            return;
        }

        if (eyeShape is "diamondeye" or "jewel")
        {
            AppendEyeShape(svg, outer, "cut", pixelsPerModule, outerColor);
            AppendEyeShape(svg, middle, "cut", pixelsPerModule, bgColor);
            float cx = inner.Left + inner.Width / 2f;
            float cy = inner.Top + inner.Height / 2f;
            svg.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"""  <polygon points="{F(cx)},{F(inner.Top)} {F(inner.Right)},{F(cy)} {F(cx)},{F(inner.Bottom)} {F(inner.Left)},{F(cy)}" {SvgFill(ToSvgColor(innerColor), innerColor)} />"""));
            return;
        }

        AppendEyeShape(svg, outer, eyeShape, pixelsPerModule * 1.25f, outerColor);
        AppendEyeShape(svg, middle, eyeShape, pixelsPerModule, bgColor);
        AppendEyeShape(svg, inner, eyeShape, pixelsPerModule * 0.8f, innerColor);
    }

    private static void AppendEyeShape(StringBuilder svg, RectangleF rect, string eyeShape, float radius, Color color)
    {
        switch (eyeShape)
        {
            case "leaf":
                svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{CreateLeafEyeSvgPath(rect)}" {SvgFill(ToSvgColor(color), color)} />"""));
                break;

            case "teardrop":
            case "drop":
                svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{CreateCustomRoundedRectangleSvgPath(rect, radius * 1.45f, radius * 1.45f, 0f, radius * 1.45f)}" {SvgFill(ToSvgColor(color), color)} />"""));
                break;

            case "cut":
            case "techcut":
            case "chamfer":
                svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{CreateCutCornerEyeSvgPath(rect)}" {SvgFill(ToSvgColor(color), color)} />"""));
                break;

            case "shield":
                svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{CreateShieldEyeSvgPath(rect)}" {SvgFill(ToSvgColor(color), color)} />"""));
                break;

            case "circular":
                AppendEllipse(svg, rect.Left + rect.Width / 2f, rect.Top + rect.Height / 2f, rect.Width / 2f, rect.Height / 2f, color);
                break;

            case "rounded":
                svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <path d="{CreateRoundedRectangleSvgPath(rect, radius)}" {SvgFill(ToSvgColor(color), color)} />"""));
                break;

            default:
                AppendRect(svg, rect.X, rect.Y, rect.Width, rect.Height, color);
                break;
        }
    }

    private static void AppendRect(StringBuilder svg, float x, float y, float width, float height, Color color)
        => svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <rect x="{F(x)}" y="{F(y)}" width="{F(width)}" height="{F(height)}" {SvgFill(ToSvgColor(color), color)} />"""));

    private static void AppendCircle(StringBuilder svg, float cx, float cy, float r, string fill, Color? solidColor)
        => svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <circle cx="{F(cx)}" cy="{F(cy)}" r="{F(r)}" {SvgFill(fill, solidColor)} />"""));

    private static void AppendEllipse(StringBuilder svg, float cx, float cy, float rx, float ry, Color color)
        => svg.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""  <ellipse cx="{F(cx)}" cy="{F(cy)}" rx="{F(rx)}" ry="{F(ry)}" {SvgFill(ToSvgColor(color), color)} />"""));

    private static string CreateRoundedRectangleSvgPath(RectangleF rect, float radius)
    {
        float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"""M {F(rect.Left + r)} {F(rect.Top)} H {F(rect.Right - r)} A {F(r)} {F(r)} 0 0 1 {F(rect.Right)} {F(rect.Top + r)} V {F(rect.Bottom - r)} A {F(r)} {F(r)} 0 0 1 {F(rect.Right - r)} {F(rect.Bottom)} H {F(rect.Left + r)} A {F(r)} {F(r)} 0 0 1 {F(rect.Left)} {F(rect.Bottom - r)} V {F(rect.Top + r)} A {F(r)} {F(r)} 0 0 1 {F(rect.Left + r)} {F(rect.Top)} Z""");
    }

    private static string CreateLeafEyeSvgPath(RectangleF rect)
    {
        float centerX = rect.Left + rect.Width / 2f;
        float centerY = rect.Top + rect.Height / 2f;
        float controlX = rect.Width * 0.35f;
        float controlY = rect.Height * 0.35f;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"""M {F(centerX)} {F(rect.Top)} C {F(centerX + controlX)} {F(rect.Top)} {F(rect.Right)} {F(centerY - controlY)} {F(rect.Right)} {F(centerY)} C {F(rect.Right)} {F(centerY + controlY)} {F(centerX + controlX)} {F(rect.Bottom)} {F(centerX)} {F(rect.Bottom)} C {F(centerX - controlX)} {F(rect.Bottom)} {F(rect.Left)} {F(centerY + controlY)} {F(rect.Left)} {F(centerY)} C {F(rect.Left)} {F(centerY - controlY)} {F(centerX - controlX)} {F(rect.Top)} {F(centerX)} {F(rect.Top)} Z""");
    }

    private static string CreateCutCornerEyeSvgPath(RectangleF rect)
    {
        float cut = Math.Min(rect.Width, rect.Height) * 0.24f;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"""M {F(rect.Left + cut)} {F(rect.Top)} H {F(rect.Right - cut)} L {F(rect.Right)} {F(rect.Top + cut)} V {F(rect.Bottom - cut)} L {F(rect.Right - cut)} {F(rect.Bottom)} H {F(rect.Left + cut)} L {F(rect.Left)} {F(rect.Bottom - cut)} V {F(rect.Top + cut)} Z""");
    }

    private static string CreateShieldEyeSvgPath(RectangleF rect)
    {
        float radius = Math.Min(rect.Width, rect.Height) * 0.2f;
        float midY = rect.Top + rect.Height * 0.62f;
        float centerX = rect.Left + rect.Width / 2f;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"""M {F(rect.Left + radius)} {F(rect.Top)} H {F(rect.Right - radius)} A {F(radius)} {F(radius)} 0 0 1 {F(rect.Right)} {F(rect.Top + radius)} V {F(midY)} L {F(centerX)} {F(rect.Bottom)} L {F(rect.Left)} {F(midY)} V {F(rect.Top + radius)} A {F(radius)} {F(radius)} 0 0 1 {F(rect.Left + radius)} {F(rect.Top)} Z""");
    }

    private static string CreateCustomRoundedRectangleSvgPath(
        RectangleF rect,
        float radiusTopLeft,
        float radiusTopRight,
        float radiusBottomRight,
        float radiusBottomLeft)
    {
        float maxRadius = Math.Min(rect.Width, rect.Height) / 2f;
        float rtl = Math.Min(radiusTopLeft, maxRadius);
        float rtr = Math.Min(radiusTopRight, maxRadius);
        float rbr = Math.Min(radiusBottomRight, maxRadius);
        float rbl = Math.Min(radiusBottomLeft, maxRadius);

        var path = new StringBuilder();
        path.Append(string.Create(CultureInfo.InvariantCulture, $"""M {F(rect.Left + rtl)} {F(rect.Top)} H {F(rect.Right - rtr)} """));
        path.Append(rtr > 0f
            ? string.Create(CultureInfo.InvariantCulture, $"""A {F(rtr)} {F(rtr)} 0 0 1 {F(rect.Right)} {F(rect.Top + rtr)} """)
            : string.Create(CultureInfo.InvariantCulture, $"""L {F(rect.Right)} {F(rect.Top)} """));

        path.Append(string.Create(CultureInfo.InvariantCulture, $"""V {F(rect.Bottom - rbr)} """));
        path.Append(rbr > 0f
            ? string.Create(CultureInfo.InvariantCulture, $"""A {F(rbr)} {F(rbr)} 0 0 1 {F(rect.Right - rbr)} {F(rect.Bottom)} """)
            : string.Create(CultureInfo.InvariantCulture, $"""L {F(rect.Right)} {F(rect.Bottom)} """));

        path.Append(string.Create(CultureInfo.InvariantCulture, $"""H {F(rect.Left + rbl)} """));
        path.Append(rbl > 0f
            ? string.Create(CultureInfo.InvariantCulture, $"""A {F(rbl)} {F(rbl)} 0 0 1 {F(rect.Left)} {F(rect.Bottom - rbl)} """)
            : string.Create(CultureInfo.InvariantCulture, $"""L {F(rect.Left)} {F(rect.Bottom)} """));

        path.Append(string.Create(CultureInfo.InvariantCulture, $"""V {F(rect.Top + rtl)} """));
        path.Append(rtl > 0f
            ? string.Create(CultureInfo.InvariantCulture, $"""A {F(rtl)} {F(rtl)} 0 0 1 {F(rect.Left + rtl)} {F(rect.Top)} """)
            : string.Create(CultureInfo.InvariantCulture, $"""L {F(rect.Left)} {F(rect.Top)} """));

        path.Append('Z');
        return path.ToString();
    }

    private static string SvgFill(string fill, Color? solidColor)
    {
        if (solidColor is not Color color || color.A == 255)
            return string.Create(CultureInfo.InvariantCulture, $"""fill="{fill}" """);

        return string.Create(CultureInfo.InvariantCulture, $"""fill="{fill}" fill-opacity="{ToSvgOpacity(color)}" """);
    }

    private static string ToSvgColor(Color color)
        => string.Create(CultureInfo.InvariantCulture, $"#{color.R:X2}{color.G:X2}{color.B:X2}");

    private static string ToSvgOpacity(Color color)
        => (color.A / 255d).ToString("0.###", CultureInfo.InvariantCulture);

    private static string F(float value)
        => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string BuildImageDataUri(string logoPath)
    {
        string mimeType = Path.GetExtension(logoPath).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            _ => "image/png"
        };

        return $"data:{mimeType};base64,{Convert.ToBase64String(File.ReadAllBytes(logoPath))}";
    }

    private static string XmlEscape(string value)
    {
        return value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);
    }
}
