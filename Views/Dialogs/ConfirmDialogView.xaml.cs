using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace CortexQR.Views.Dialogs;

public partial class ConfirmDialogView : UserControl
{
    public ConfirmDialogView(string title, string message, string confirmLabel, bool isDanger, string? highlightItem)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmLabel;

        if (!string.IsNullOrWhiteSpace(highlightItem))
        {
            HighlightText.Text = highlightItem;
            HighlightChip.Visibility = Visibility.Visible;
        }

        if (isDanger)
        {
            var danger = Color.FromRgb(0xF4, 0x3F, 0x5E);
            AccentTopBar.Background = new SolidColorBrush(danger);
            IconBadge.Background = new SolidColorBrush(Color.FromArgb(0x28, danger.R, danger.G, danger.B));
            IconGlyph.Kind = PackIconKind.AlertOutline;
            IconGlyph.Foreground = new SolidColorBrush(danger);
            ConfirmButton.Style = TryFindResource("DangerButtonStyle") as Style;
        }
    }
}
