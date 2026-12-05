using System.Windows;
using System.Windows.Controls;
using CortexQR.ViewModels;

namespace CortexQR.Views.Panels;

public partial class PreviewStageView : UserControl
{
    public PreviewStageView()
    {
        InitializeComponent();
    }

    private void PreviewDropSurface_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DropOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void PreviewDropSurface_DragLeave(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
    }

    private void PreviewDropSurface_Drop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;

        if (DataContext is GeneratorViewModel vm &&
            e.Data.GetData(DataFormats.FileDrop) is string[] files &&
            files.Length > 0)
        {
            vm.TryApplyDroppedLogo(files[0]);
        }
    }
}
