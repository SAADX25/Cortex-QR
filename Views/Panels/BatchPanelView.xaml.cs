using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CortexQR.ViewModels;

namespace CortexQR.Views.Panels;

public partial class BatchPanelView : UserControl
{
    public BatchPanelView()
    {
        InitializeComponent();
    }

    private void CsvDropCard_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            CsvDropCard.BorderBrush = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void CsvDropCard_DragLeave(object sender, DragEventArgs e)
    {
        CsvDropCard.BorderBrush = TryFindResource("BorderSubtleBrush") as Brush;
    }

    private void CsvDropCard_Drop(object sender, DragEventArgs e)
    {
        CsvDropCard.BorderBrush = TryFindResource("BorderSubtleBrush") as Brush;

        if (DataContext is BatchProcessingViewModel vm &&
            e.Data.GetData(DataFormats.FileDrop) is string[] files &&
            files.Length > 0)
        {
            vm.TryApplyDroppedCsv(files[0]);
        }
    }
}
