namespace CortexQR.Services.Interfaces;

public interface IFileDialogService
{
    string? OpenFile(string filter, string title);
    string? SaveFile(string filter, string title, string defaultFileName);
    string? OpenFolder(string description);
}
