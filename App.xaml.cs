using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace CortexQR;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            string logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CortexQR");
            Directory.CreateDirectory(logDir);
            string details = e.Exception is System.Windows.Markup.XamlParseException xpe
                ? $"BaseUri: {xpe.BaseUri}\nLine: {xpe.LineNumber}, Pos: {xpe.LinePosition}\n\n{e.Exception}"
                : e.Exception.ToString();
            File.WriteAllText(Path.Combine(logDir, "last-crash.log"), details);
        }
        catch
        {
            // Ignore logging errors
        }
    }
}
