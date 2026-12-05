using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CortexQR.ViewModels;

namespace CortexQR.Views.Panels;

public partial class GeneratorPanelView : UserControl
{
    public GeneratorPanelView()
    {
        InitializeComponent();
    }

    private void LogoDropZone_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            LogoDropZone.BorderBrush = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
            LogoDropZone.Background = TryFindResource("AccentSubtleBrush") as Brush ?? LogoDropZone.Background;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void LogoDropZone_DragLeave(object sender, DragEventArgs e)
    {
        ResetDropZoneStyle();
    }

    private void LogoDropZone_Drop(object sender, DragEventArgs e)
    {
        ResetDropZoneStyle();

        if (DataContext is GeneratorViewModel vm &&
            e.Data.GetData(DataFormats.FileDrop) is string[] files &&
            files.Length > 0)
        {
            vm.TryApplyDroppedLogo(files[0]);
        }
    }

    private void ResetDropZoneStyle()
    {
        LogoDropZone.BorderBrush = TryFindResource("BorderMidBrush") as Brush;
        LogoDropZone.Background = TryFindResource("InputBackgroundBrush") as Brush;
    }
}
