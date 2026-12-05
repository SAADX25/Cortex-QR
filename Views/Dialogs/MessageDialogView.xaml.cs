using System.Windows.Controls;
using System.Windows.Media;
using CortexQR.Models;
using MaterialDesignThemes.Wpf;

namespace CortexQR.Views.Dialogs;

public partial class MessageDialogView : UserControl
{
    public MessageDialogView(string title, string message, ToastTone tone)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;

        (Color accent, PackIconKind icon) = tone switch
        {
            ToastTone.Success => (Color.FromRgb(0x10, 0xB9, 0x81), PackIconKind.CheckCircleOutline),
            ToastTone.Warning => (Color.FromRgb(0xF5, 0x9E, 0x0B), PackIconKind.AlertOutline),
            ToastTone.Error => (Color.FromRgb(0xF4, 0x3F, 0x5E), PackIconKind.AlertCircleOutline),
            _ => (Color.FromRgb(0x0A, 0x84, 0xFF), PackIconKind.InformationOutline)
        };

        var accentBrush = new SolidColorBrush(accent);
        AccentTopBar.Background = accentBrush;
        IconBadge.Background = new SolidColorBrush(Color.FromArgb(0x24, accent.R, accent.G, accent.B));
        IconBadge.BorderBrush = new SolidColorBrush(Color.FromArgb(0x99, accent.R, accent.G, accent.B));
        IconGlyph.Kind = icon;
        IconGlyph.Foreground = accentBrush;
    }
}
