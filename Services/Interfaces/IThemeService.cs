namespace CortexQR.Services.Interfaces;

public interface IThemeService
{
    bool IsDarkMode { get; }
    void ApplyTheme(bool isDarkMode);
}
