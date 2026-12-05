using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CortexQR.Helpers;

namespace CortexQR.Views.Controls;

public partial class ColorPickerPopup : UserControl
{
    public static readonly DependencyProperty SelectedColorProperty =
        DependencyProperty.Register(nameof(SelectedColor), typeof(Color), typeof(ColorPickerPopup),
            new PropertyMetadata(Colors.Black, OnSelectedColorChanged));

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public event EventHandler<Color>? ColorLiveChanged;
    public event EventHandler<Color>? ColorApplied;
    public event EventHandler? Cancelled;

    private double _hue;
    private double _saturation = 1;
    private double _value = 0.5;
    private bool _suppressUpdate;
    private bool _isDraggingSv;

    public ColorPickerPopup()
    {
        InitializeComponent();
        Loaded += (_, _) => SyncFromColor(SelectedColor, emitLive: false);
    }

    private static void OnSelectedColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerPopup cp && !cp._suppressUpdate)
            cp.SyncFromColor((Color)e.NewValue, emitLive: false);
    }

    private void SyncFromColor(Color c, bool emitLive)
    {
        _suppressUpdate = true;
        RgbToHsv(c.R, c.G, c.B, out _hue, out _saturation, out _value);
        HueSlider.Value = _hue;
        AlphaSlider.Value = c.A;
        UpdateHueGradient();
        UpdateSvCrosshair();
        UpdatePreview();
        UpdateHexBox();
        _suppressUpdate = false;

        if (emitLive)
        {
            _suppressUpdate = true;
            SelectedColor = c;
            _suppressUpdate = false;
            ColorLiveChanged?.Invoke(this, c);
        }
    }

    private void UpdateAll()
    {
        if (_suppressUpdate) return;
        Color c = GetCurrentColor();
        _suppressUpdate = true;
        SelectedColor = c;
        UpdatePreview();
        UpdateHexBox();
        _suppressUpdate = false;
        ColorLiveChanged?.Invoke(this, c);
    }

    private Color GetCurrentColor()
    {
        Color c = HsvToRgb(_hue, _saturation, _value);
        c.A = (byte)AlphaSlider.Value;
        return c;
    }

    private void UpdatePreview()
    {
        if (PreviewEllipse == null || AlphaGradientRect == null || AlphaSlider == null)
            return;

        Color c = GetCurrentColor();
        PreviewEllipse.Fill = new SolidColorBrush(c);

        var alphaStart = Color.FromArgb(0, c.R, c.G, c.B);
        var alphaEnd = Color.FromArgb(255, c.R, c.G, c.B);
        AlphaGradientRect.Fill = new LinearGradientBrush(alphaStart, alphaEnd, 0);
    }

    private void UpdateHexBox()
    {
        if (AlphaSlider == null || HexTextBox == null)
            return;

        Color c = GetCurrentColor();
        HexTextBox.Text = ColorHelper.ToHex(c, includeAlpha: c.A < 255);
    }

    private void UpdateHueGradient()
    {
        if (HueGradientStop == null) return;
        HueGradientStop.Color = HsvToRgb(_hue, 1.0, 1.0);
    }

    private void UpdateSvCrosshair()
    {
        if (SvCanvas.ActualWidth <= 0 || SvCanvas.ActualHeight <= 0) return;
        double cx = _saturation * SvCanvas.ActualWidth - 7;
        double cy = (1.0 - _value) * SvCanvas.ActualHeight - 7;
        Canvas.SetLeft(SvCrosshair, cx);
        Canvas.SetTop(SvCrosshair, cy);
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            Window.GetWindow(this)?.DragMove();
    }

    private void SvCanvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _isDraggingSv = true;
        SvCanvas.CaptureMouse();
        UpdateSvFromMouse(e.GetPosition(SvCanvas));
    }

    private void SvCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDraggingSv && e.LeftButton == MouseButtonState.Pressed)
            UpdateSvFromMouse(e.GetPosition(SvCanvas));
    }

    private void SvCanvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        _isDraggingSv = false;
        SvCanvas.ReleaseMouseCapture();
    }

    private void UpdateSvFromMouse(Point p)
    {
        if (SvCanvas.ActualWidth <= 0 || SvCanvas.ActualHeight <= 0) return;
        _saturation = Math.Clamp(p.X / SvCanvas.ActualWidth, 0, 1);
        _value = Math.Clamp(1.0 - p.Y / SvCanvas.ActualHeight, 0, 1);
        UpdateSvCrosshair();
        UpdateAll();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        UpdateSvCrosshair();
    }

    private void HueSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUpdate) return;
        _hue = HueSlider.Value;
        UpdateHueGradient();
        UpdateAll();
    }

    private void AlphaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUpdate) return;
        UpdateAll();
    }

    private void QuickSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string hex } && ColorHelper.TryParse(hex, out Color c))
            SyncFromColor(c, emitLive: true);
    }

    private void HexTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) ApplyHexInput();
    }

    private void HexTextBox_LostFocus(object sender, RoutedEventArgs e) => ApplyHexInput();

    private void ApplyHexInput()
    {
        if (_suppressUpdate) return;
        if (ColorHelper.TryParse(HexTextBox.Text, out Color c))
            SyncFromColor(c, emitLive: true);
        else
            UpdateHexBox();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        Color c = GetCurrentColor();
        SelectedColor = c;
        ColorApplied?.Invoke(this, c);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Cancelled?.Invoke(this, EventArgs.Empty);

    private static Color HsvToRgb(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
        double m = v - c;
        double r = 0, g = 0, b = 0;

        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }

        return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }

    private static void RgbToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
    {
        double rd = r / 255.0, gd = g / 255.0, bd = b / 255.0;
        double max = Math.Max(rd, Math.Max(gd, bd));
        double min = Math.Min(rd, Math.Min(gd, bd));
        double delta = max - min;
        v = max;
        s = max == 0 ? 0 : delta / max;

        if (delta == 0) { h = 0; return; }
        if (max == rd) h = 60 * (((gd - bd) / delta) % 6);
        else if (max == gd) h = 60 * (((bd - rd) / delta) + 2);
        else h = 60 * (((rd - gd) / delta) + 4);
        if (h < 0) h += 360;
    }
}
