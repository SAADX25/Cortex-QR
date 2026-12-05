using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CortexQR.Helpers;

namespace CortexQR.Views.Controls;

public partial class ColorRow : UserControl
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(ColorRow),
            new PropertyMetadata("Color"));

    public static readonly DependencyProperty SelectedColorProperty =
        DependencyProperty.Register(nameof(SelectedColor), typeof(Color), typeof(ColorRow),
            new FrameworkPropertyMetadata(Colors.Black, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedColorChanged));

    public static readonly DependencyProperty SelectedBrushProperty =
        DependencyProperty.Register(nameof(SelectedBrush), typeof(SolidColorBrush), typeof(ColorRow),
            new PropertyMetadata(new SolidColorBrush(Colors.Black)));

    private static double _savedLeft = double.NaN;
    private static double _savedTop = double.NaN;

    public ColorRow()
    {
        InitializeComponent();
        Loaded += (_, _) => SyncVisuals(SelectedColor);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public SolidColorBrush SelectedBrush
    {
        get => (SolidColorBrush)GetValue(SelectedBrushProperty);
        private set => SetValue(SelectedBrushProperty, value);
    }

    private static void OnSelectedColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorRow row)
            row.SyncVisuals((Color)e.NewValue);
    }

    private void SyncVisuals(Color color)
    {
        SelectedBrush = new SolidColorBrush(color);
        if (HexBox != null)
            HexBox.Text = ColorHelper.ToHex(color, includeAlpha: color.A < 255);
    }

    private void SwatchBtn_Click(object sender, RoutedEventArgs e)
    {
        Color originalColor = SelectedColor;
        var picker = new ColorPickerPopup { SelectedColor = originalColor };

        var win = new Window
        {
            Content = picker,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            Topmost = true,
            ShowInTaskbar = false,
            Owner = Window.GetWindow(this),
            WindowStartupLocation = double.IsNaN(_savedLeft)
                ? WindowStartupLocation.CenterOwner
                : WindowStartupLocation.Manual
        };

        if (!double.IsNaN(_savedLeft))
        {
            win.Left = _savedLeft;
            win.Top = _savedTop;
        }

        // Live preview updates QR in real time as user drags!
        picker.ColorLiveChanged += (_, liveColor) => SelectedColor = liveColor;

        picker.ColorApplied += (_, color) =>
        {
            _savedLeft = win.Left;
            _savedTop = win.Top;
            SelectedColor = color;
            win.Close();
        };

        picker.Cancelled += (_, _) =>
        {
            _savedLeft = win.Left;
            _savedTop = win.Top;
            SelectedColor = originalColor;
            win.Close();
        };

        win.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                _savedLeft = win.Left;
                _savedTop = win.Top;
                SelectedColor = originalColor;
                win.Close();
                args.Handled = true;
            }
        };

        win.ShowDialog();
    }

    private void HexBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyHexInput();
            Keyboard.ClearFocus();
        }
    }

    private void HexBox_LostFocus(object sender, RoutedEventArgs e) => ApplyHexInput();

    private void ApplyHexInput()
    {
        if (ColorHelper.TryParse(HexBox.Text, out Color parsed))
            SelectedColor = parsed;
        else
            SyncVisuals(SelectedColor);
    }
}
