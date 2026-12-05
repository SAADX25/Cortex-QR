using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CortexQR.Helpers;
using CortexQR.ViewModels;
using MaterialDesignThemes.Wpf;

namespace CortexQR.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        WindowMaximizeFix.Attach(this);
        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        LoadBrandAssets();
        StateChanged += OnWindowStateChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        StateChanged -= OnWindowStateChanged;
        _viewModel.Dispose();
        base.OnClosed(e);
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        MaximizeIcon.Kind = WindowState == WindowState.Maximized
            ? PackIconKind.WindowRestore
            : PackIconKind.WindowMaximize;
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void LoadBrandAssets()
    {
        try
        {
            string brandDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Brand");
            string? logoPath = FindFirstExisting(brandDirectory, "LOGO.ICO", "logo.ico");
            if (logoPath == null)
                return;

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(logoPath, UriKind.Absolute);
            image.EndInit();
            image.Freeze();

            TitleLogoImage.Source = image;
            TitleLogoImage.Visibility = Visibility.Visible;
            TitleLogoFallback.Visibility = Visibility.Collapsed;
            Icon = image;
        }
        catch
        {
            TitleLogoImage.Visibility = Visibility.Collapsed;
            TitleLogoFallback.Visibility = Visibility.Visible;
        }
    }

    private static string? FindFirstExisting(string directory, params string[] fileNames)
    {
        foreach (string fileName in fileNames)
        {
            string path = Path.Combine(directory, fileName);
            if (File.Exists(path))
                return path;
        }

        return null;
    }
}
