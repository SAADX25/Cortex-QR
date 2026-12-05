using CortexQR.Services.Interfaces;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace CortexQR.Services;

public sealed class FileDialogService : IFileDialogService
{
    public string? OpenFile(string filter, string title)
    {
        var dlg = new OpenFileDialog
        {
            Filter = filter,
            Title = title,
            CheckFileExists = true,
            CheckPathExists = true
        };

        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? SaveFile(string filter, string title, string defaultFileName)
    {
        var dlg = new SaveFileDialog
        {
            Filter = filter,
            Title = title,
            FileName = defaultFileName,
            OverwritePrompt = true
        };

        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? OpenFolder(string description)
    {
        using var dlg = new WinForms.FolderBrowserDialog
        {
            Description = description,
            ShowNewFolderButton = true
        };

        return dlg.ShowDialog() == WinForms.DialogResult.OK ? dlg.SelectedPath : null;
    }
}
