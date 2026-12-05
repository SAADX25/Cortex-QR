using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using CortexQR.Helpers;
using CortexQR.Models;
using QRCoder;

namespace CortexQR.Services.Qr;

internal sealed class QrBitmapRenderer
{
    public Bitmap Render(QRCodeData qrCodeData, QrStyleOptions options)
    {
        int pixelsPerModule = Math.Clamp(options.PixelsPerModule, 8, 80);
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

        Bitmap? logo = ImageHelper.LoadGdiBitmapNoLock(options.LogoPath);
        RectangleF logoRect = RectangleF.Empty;
        RectangleF logoCutoutBounds = RectangleF.Empty;

        if (logo != null)
        {
            (logoRect, logoCutoutBounds) = QrGeometryHelper.ComputeLogoBounds(
                size,
                pixelsPerModule,
                logo.Width,
                logo.Height,
                options.LogoSizePercent,
                options.AddLogoBackground);
        }

        var bitmap = new Bitmap(size, size);
        try
        {
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;

            using (var bgBrush = new SolidBrush(bgColor))
                graphics.FillRectangle(bgBrush, 0, 0, size, size);

            using (Brush fgBrush = CreateForegroundBrush(size, fgColor, fg2Color, options.UseGradient))
            {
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

                            DrawLiquidModule(graphics, fgBrush, rectX, rectY, pixelsPerModule, hasTop, hasRight, hasBottom, hasLeft);
                        }
                        else if (isBarsModule)
                        {
                            bool hasRight = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x + 1, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                            bool hasLeft = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x - 1, y, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);

                            DrawBarModule(graphics, fgBrush, rectX, rectY, pixelsPerModule, hasLeft, hasRight);
                        }
                        else if (isVerticalBarsModule)
                        {
                            bool hasTop = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y - 1, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);
                            bool hasBottom = QrGeometryHelper.IsDataModuleVisible(qrCodeData, x, y + 1, numModules, logoCutoutBounds, options.AddLogoBackground, pixelsPerModule);

                            DrawVerticalBarModule(graphics, fgBrush, rectX, rectY, pixelsPerModule, hasTop, hasBottom);
                        }
                        else
                        {
                            DrawModule(graphics, fgBrush, rectX, rectY, pixelsPerModule, normalizedModuleShape);
                        }
                    }
                }
            }

            using (var finderBrush = new SolidBrush(finderColor))
            using (var innerEyeBrush = new SolidBrush(innerEyeColor))
            using (var bgBrush = new SolidBrush(bgColor))
            {
                ClearFinderEyeZone(graphics, bgBrush, topLeftEyeX, topLeftEyeY, pixelsPerModule);
                ClearFinderEyeZone(graphics, bgBrush, topRightEyeX, topRightEyeY, pixelsPerModule);
                ClearFinderEyeZone(graphics, bgBrush, bottomLeftEyeX, bottomLeftEyeY, pixelsPerModule);

                DrawFinderEye(graphics, finderBrush, innerEyeBrush, bgBrush, topLeftEyeX, topLeftEyeY, pixelsPerModule, normalizedEyeShape);
                DrawFinderEye(graphics, finderBrush, innerEyeBrush, bgBrush, topRightEyeX, topRightEyeY, pixelsPerModule, normalizedEyeShape);
                DrawFinderEye(graphics, finderBrush, innerEyeBrush, bgBrush, bottomLeftEyeX, bottomLeftEyeY, pixelsPerModule, normalizedEyeShape);
            }

            if (logo != null)
            {
                if (options.AddLogoBackground)
                {
                    using var bgBrush = new SolidBrush(bgColor);
                    graphics.FillEllipse(bgBrush, logoCutoutBounds);
                }

                graphics.DrawImage(logo, logoRect);
            }
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
        finally
        {
            logo?.Dispose();
        }

        return bitmap;
    }

    private static Brush CreateForegroundBrush(int size, Color fgColor, Color fg2Color, bool useGradient)
    {
        return useGradient
            ? new LinearGradientBrush(new PointF(0, 0), new PointF(size, size), fgColor, fg2Color)
            : new SolidBrush(fgColor);
    }

    private static void DrawModule(Graphics graphics, Brush brush, float x, float y, int pixelsPerModule, string moduleShape)
    {
        if (moduleShape is "stars" or "star" or "sparkle")
        {
            DrawStarModule(graphics, brush, x, y, pixelsPerModule);
            return;
        }

        if (moduleShape is "classy" or "petal" or "classyrounded")
        {
            float pad = pixelsPerModule * 0.04f;
            float size = pixelsPerModule - pad * 2f;
            float r = size * 0.48f;
            var rect = new RectangleF(x + pad, y + pad, size, size);
            using GraphicsPath path = CreateCustomRoundedRectanglePath(rect, r, 0f, r, 0f);
            graphics.FillPath(brush, path);
            return;
        }

        if (moduleShape is "diamonds" or "diamond")
        {
            float cx = x + pixelsPerModule / 2f;
            float cy = y + pixelsPerModule / 2f;
            float half = pixelsPerModule * 0.48f;
            PointF[] pts =
            {
                new(cx, cy - half),
                new(cx + half, cy),
                new(cx, cy + half),
                new(cx - half, cy)
            };
            graphics.FillPolygon(brush, pts);
            return;
        }

        if (moduleShape is "dots" or "dots/circles")
        {
            float diameter = pixelsPerModule * 0.92f;
            float padding = (pixelsPerModule - diameter) / 2f;
            graphics.FillEllipse(brush, x + padding, y + padding, diameter, diameter);
            return;
        }

        if (moduleShape is "roundedsquares" or "rounded")
        {
            float moduleSize = pixelsPerModule * 0.94f;
            float padding = (pixelsPerModule - moduleSize) / 2f;
            var rect = new RectangleF(x + padding, y + padding, moduleSize, moduleSize);

            using GraphicsPath path = CreateRoundedRectanglePath(rect, moduleSize * 0.32f);
            graphics.FillPath(brush, path);
            return;
        }

        graphics.FillRectangle(brush, x, y, pixelsPerModule, pixelsPerModule);
    }

    private static void DrawLiquidModule(
        Graphics graphics,
        Brush brush,
        float x,
        float y,
        int pixelsPerModule,
        bool hasTop,
        bool hasRight,
        bool hasBottom,
        bool hasLeft)
    {
        float radius = pixelsPerModule * 0.5f;
        float rtl = (!hasTop && !hasLeft) ? radius : 0f;
        float rtr = (!hasTop && !hasRight) ? radius : 0f;
        float rbr = (!hasBottom && !hasRight) ? radius : 0f;
        float rbl = (!hasBottom && !hasLeft) ? radius : 0f;

        if (rtl == 0f && rtr == 0f && rbr == 0f && rbl == 0f)
        {
            graphics.FillRectangle(brush, x, y, pixelsPerModule, pixelsPerModule);
            return;
        }

        var rect = new RectangleF(x, y, pixelsPerModule, pixelsPerModule);
        using GraphicsPath path = CreateCustomRoundedRectanglePath(rect, rtl, rtr, rbr, rbl);
        graphics.FillPath(brush, path);
    }

    private static void DrawBarModule(
        Graphics graphics,
        Brush brush,
        float x,
        float y,
        int pixelsPerModule,
        bool hasLeft,
        bool hasRight)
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
            graphics.FillRectangle(brush, rect);
            return;
        }

        using GraphicsPath path = CreateCustomRoundedRectanglePath(rect, rtl, rtr, rbr, rbl);
        graphics.FillPath(brush, path);
    }

    private static void DrawVerticalBarModule(
        Graphics graphics,
        Brush brush,
        float x,
        float y,
        int pixelsPerModule,
        bool hasTop,
        bool hasBottom)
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
            graphics.FillRectangle(brush, rect);
            return;
        }

        using GraphicsPath path = CreateCustomRoundedRectanglePath(rect, rtl, rtr, rbr, rbl);
        graphics.FillPath(brush, path);
    }

    private static void DrawStarModule(Graphics graphics, Brush brush, float x, float y, int pixelsPerModule)
    {
        float cx = x + pixelsPerModule / 2f;
        float cy = y + pixelsPerModule / 2f;
        float outer = pixelsPerModule * 0.49f;
        float inner = pixelsPerModule * 0.25f;

        PointF[] pts =
        {
            new(cx, cy - outer),
            new(cx + inner, cy - inner),
            new(cx + outer, cy),
            new(cx + inner, cy + inner),
            new(cx, cy + outer),
            new(cx - inner, cy + inner),
            new(cx - outer, cy),
            new(cx - inner, cy - inner)
        };
        graphics.FillPolygon(brush, pts);
    }

    private static void ClearFinderEyeZone(Graphics graphics, Brush backgroundBrush, int moduleX, int moduleY, int pixelsPerModule)
    {
        graphics.FillRectangle(
            backgroundBrush,
            moduleX * pixelsPerModule,
            moduleY * pixelsPerModule,
            pixelsPerModule * 7,
            pixelsPerModule * 7);
    }

    private static void DrawFinderEye(
        Graphics graphics,
        Brush outerBrush,
        Brush innerBrush,
        Brush backgroundBrush,
        int moduleX,
        int moduleY,
        int pixelsPerModule,
        string eyeShape)
    {
        float x = moduleX * pixelsPerModule;
        float y = moduleY * pixelsPerModule;
        var outer = new RectangleF(x, y, pixelsPerModule * 7f, pixelsPerModule * 7f);
        var middle = new RectangleF(x + pixelsPerModule, y + pixelsPerModule, pixelsPerModule * 5f, pixelsPerModule * 5f);
        var inner = new RectangleF(x + pixelsPerModule * 2f, y + pixelsPerModule * 2f, pixelsPerModule * 3f, pixelsPerModule * 3f);

        if (eyeShape is "dotframe" or "softdot")
        {
            FillEyeShape(graphics, outerBrush, outer, "rounded", pixelsPerModule * 1.6f);
            FillEyeShape(graphics, backgroundBrush, middle, "rounded", pixelsPerModule * 1.15f);
            graphics.FillEllipse(innerBrush, inner);
            return;
        }

        if (eyeShape is "diamondeye" or "jewel")
        {
            FillEyeShape(graphics, outerBrush, outer, "cut", pixelsPerModule);
            FillEyeShape(graphics, backgroundBrush, middle, "cut", pixelsPerModule);
            FillDiamondPolygon(graphics, innerBrush, inner);
            return;
        }

        FillEyeShape(graphics, outerBrush, outer, eyeShape, pixelsPerModule * 1.25f);
        FillEyeShape(graphics, backgroundBrush, middle, eyeShape, pixelsPerModule);
        FillEyeShape(graphics, innerBrush, inner, eyeShape, pixelsPerModule * 0.8f);
    }

    private static void FillEyeShape(Graphics graphics, Brush brush, RectangleF rect, string eyeShape, float radius)
    {
        switch (eyeShape)
        {
            case "leaf":
                using (GraphicsPath path = CreateLeafEyePath(rect))
                    graphics.FillPath(brush, path);
                break;

            case "teardrop":
            case "drop":
                using (GraphicsPath path = CreateCustomRoundedRectanglePath(rect, radius * 1.45f, radius * 1.45f, 0f, radius * 1.45f))
                    graphics.FillPath(brush, path);
                break;

            case "cut":
            case "techcut":
            case "chamfer":
                using (GraphicsPath path = CreateCutCornerEyePath(rect))
                    graphics.FillPath(brush, path);
                break;

            case "shield":
                using (GraphicsPath path = CreateShieldEyePath(rect))
                    graphics.FillPath(brush, path);
                break;

            case "circular":
                graphics.FillEllipse(brush, rect);
                break;

            case "rounded":
                using (GraphicsPath path = CreateRoundedRectanglePath(rect, radius))
                    graphics.FillPath(brush, path);
                break;

            default:
                graphics.FillRectangle(brush, rect);
                break;
        }
    }

    private static GraphicsPath CreateRoundedRectanglePath(RectangleF rect, float radius)
    {
        float diameter = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        var arc = new RectangleF(rect.Location, new SizeF(diameter, diameter));
        var path = new GraphicsPath();

        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();

        return path;
    }

    private static GraphicsPath CreateLeafEyePath(RectangleF rect)
    {
        float centerX = rect.Left + rect.Width / 2f;
        float centerY = rect.Top + rect.Height / 2f;
        float controlX = rect.Width * 0.35f;
        float controlY = rect.Height * 0.35f;

        var path = new GraphicsPath();
        path.StartFigure();
        path.AddBezier(new PointF(centerX, rect.Top), new PointF(centerX + controlX, rect.Top), new PointF(rect.Right, centerY - controlY), new PointF(rect.Right, centerY));
        path.AddBezier(new PointF(rect.Right, centerY), new PointF(rect.Right, centerY + controlY), new PointF(centerX + controlX, rect.Bottom), new PointF(centerX, rect.Bottom));
        path.AddBezier(new PointF(centerX, rect.Bottom), new PointF(centerX - controlX, rect.Bottom), new PointF(rect.Left, centerY + controlY), new PointF(rect.Left, centerY));
        path.AddBezier(new PointF(rect.Left, centerY), new PointF(rect.Left, centerY - controlY), new PointF(centerX - controlX, rect.Top), new PointF(centerX, rect.Top));
        path.CloseFigure();
        return path;
    }

    private static void FillDiamondPolygon(Graphics graphics, Brush brush, RectangleF rect)
    {
        float cx = rect.Left + rect.Width / 2f;
        float cy = rect.Top + rect.Height / 2f;
        PointF[] pts =
        {
            new(cx, rect.Top),
            new(rect.Right, cy),
            new(cx, rect.Bottom),
            new(rect.Left, cy)
        };
        graphics.FillPolygon(brush, pts);
    }

    private static GraphicsPath CreateCutCornerEyePath(RectangleF rect)
    {
        float cut = Math.Min(rect.Width, rect.Height) * 0.24f;
        PointF[] pts =
        {
            new(rect.Left + cut, rect.Top),
            new(rect.Right - cut, rect.Top),
            new(rect.Right, rect.Top + cut),
            new(rect.Right, rect.Bottom - cut),
            new(rect.Right - cut, rect.Bottom),
            new(rect.Left + cut, rect.Bottom),
            new(rect.Left, rect.Bottom - cut),
            new(rect.Left, rect.Top + cut)
        };
        var path = new GraphicsPath();
        path.AddPolygon(pts);
        return path;
    }

    private static GraphicsPath CreateShieldEyePath(RectangleF rect)
    {
        float radius = Math.Min(rect.Width, rect.Height) * 0.2f;
        float midY = rect.Top + rect.Height * 0.62f;
        float centerX = rect.Left + rect.Width / 2f;

        var path = new GraphicsPath();
        path.StartFigure();
        path.AddArc(rect.Left, rect.Top, radius * 2f, radius * 2f, 180, 90);
        path.AddLine(rect.Left + radius, rect.Top, rect.Right - radius, rect.Top);
        path.AddArc(rect.Right - radius * 2f, rect.Top, radius * 2f, radius * 2f, 270, 90);
        path.AddLine(rect.Right, rect.Top + radius, rect.Right, midY);
        path.AddLine(rect.Right, midY, centerX, rect.Bottom);
        path.AddLine(centerX, rect.Bottom, rect.Left, midY);
        path.AddLine(rect.Left, midY, rect.Left, rect.Top + radius);
        path.CloseFigure();
        return path;
    }

    private static GraphicsPath CreateCustomRoundedRectanglePath(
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

        var path = new GraphicsPath();
        path.StartFigure();

        path.AddLine(rect.Left + rtl, rect.Top, rect.Right - rtr, rect.Top);
        if (rtr > 0f) path.AddArc(rect.Right - rtr * 2f, rect.Top, rtr * 2f, rtr * 2f, 270, 90);
        else path.AddLine(rect.Right, rect.Top, rect.Right, rect.Top);

        path.AddLine(rect.Right, rect.Top + rtr, rect.Right, rect.Bottom - rbr);
        if (rbr > 0f) path.AddArc(rect.Right - rbr * 2f, rect.Bottom - rbr * 2f, rbr * 2f, rbr * 2f, 0, 90);
        else path.AddLine(rect.Right, rect.Bottom, rect.Right, rect.Bottom);

        path.AddLine(rect.Right - rbr, rect.Bottom, rect.Left + rbl, rect.Bottom);
        if (rbl > 0f) path.AddArc(rect.Left, rect.Bottom - rbl * 2f, rbl * 2f, rbl * 2f, 90, 90);
        else path.AddLine(rect.Left, rect.Bottom, rect.Left, rect.Bottom);

        path.AddLine(rect.Left, rect.Bottom - rbl, rect.Left, rect.Top + rtl);
        if (rtl > 0f) path.AddArc(rect.Left, rect.Top, rtl * 2f, rtl * 2f, 180, 90);
        else path.AddLine(rect.Left, rect.Top, rect.Left, rect.Top);

        path.CloseFigure();
        return path;
    }
}
