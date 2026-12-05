using System;
using System.Reflection;
using System.Windows.Input;
using System.Windows.Threading;
using CortexQR.Core;
using CortexQR.Models;
using CortexQR.Services;
using CortexQR.Services.Interfaces;
using CortexQR.Services.Qr;

namespace CortexQR.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly IDialogService _dialogService;
    private readonly IThemeService _themeService;
    private readonly DispatcherTimer _toastTimer;

    private WorkspaceSection _activeSection = WorkspaceSection.Generator;
    private ToastMessage? _activeToast;
    private bool _isToastVisible;
    private bool _isDarkMode = true;

    public MainViewModel()
        : this(
            new QrGenerationService(),
            new QrPayloadBuilder(),
            new PresetStorage(),
            new FileDialogService(),
            new DialogService(),
            new ClipboardService(),
            new UserConfigService(),
            new ThemeService())
    {
    }

    public MainViewModel(
        IQrGenerationService qrService,
        IQrPayloadBuilder payloadBuilder,
        IPresetStorage presetStorage,
        IFileDialogService fileDialogService,
        IDialogService dialogService,
        IClipboardService clipboardService,
        IUserConfigService configService,
        IThemeService themeService)
    {
        _dialogService = dialogService;
        _themeService = themeService;
        _dialogService.ToastRequested += OnToastRequested;

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.2) };
        _toastTimer.Tick += (_, _) => DismissToast();

        UserSettings savedSettings = configService.Load();
        _isDarkMode = savedSettings.IsDarkMode;
        _themeService.ApplyTheme(_isDarkMode);

        Generator = new GeneratorViewModel(
            qrService,
            payloadBuilder,
            fileDialogService,
            dialogService,
            clipboardService,
            configService);

        Batch = new BatchProcessingViewModel(
            qrService,
            fileDialogService,
            dialogService,
            () => Generator.CaptureStyleOptions(),
            () => Generator.ActiveStyleSummary,
            () =>
            {
                ActiveSection = WorkspaceSection.Generator;
                Generator.ActiveInspectorTab = GeneratorInspectorTab.Design;
            });

        Presets = new PresetsViewModel(
            presetStorage,
            qrService,
            fileDialogService,
            dialogService,
            Generator.CreatePresetSnapshot,
            Generator.ApplyPreset);

        Generator.StyleChanged += (_, _) => Batch.NotifyStyleChanged();

        DismissToastCommand = new RelayCommand(DismissToast);
        ExecuteToastActionCommand = new RelayCommand(ExecuteToastAction);
        ToggleThemeCommand = new RelayCommand(() => IsDarkMode = !IsDarkMode);
        NavigateCommand = new RelayCommand(p =>
        {
            if (p is string name && Enum.TryParse<WorkspaceSection>(name, true, out var section))
                ActiveSection = section;
        });

        Version? ver = Assembly.GetExecutingAssembly().GetName().Version;
        AppVersion = ver != null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v2.0.0";
    }

    public GeneratorViewModel Generator { get; }
    public BatchProcessingViewModel Batch { get; }
    public PresetsViewModel Presets { get; }

    public string AppVersion { get; }

    public ICommand DismissToastCommand { get; }
    public ICommand ExecuteToastActionCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand NavigateCommand { get; }

    public bool IsDarkMode
    {
        get => _isDarkMode;
        set
        {
            if (SetProperty(ref _isDarkMode, value))
            {
                OnPropertyChanged(nameof(IsLightMode));
                _themeService.ApplyTheme(value);
                Generator.SyncAppThemePreference(value);
                _dialogService.ShowToast(value ? "Switched to Dark Studio theme" : "Switched to Light Studio theme", ToastTone.Info);
            }
        }
    }

    public bool IsLightMode
    {
        get => !_isDarkMode;
        set
        {
            if (value == _isDarkMode)
                IsDarkMode = !value;
        }
    }

    public WorkspaceSection ActiveSection
    {
        get => _activeSection;
        set => SetProperty(ref _activeSection, value);
    }

    public ToastMessage? ActiveToast
    {
        get => _activeToast;
        private set => SetProperty(ref _activeToast, value);
    }

    public bool IsToastVisible
    {
        get => _isToastVisible;
        private set => SetProperty(ref _isToastVisible, value);
    }

    private void OnToastRequested(object? sender, ToastMessage toast)
    {
        ActiveToast = toast;
        IsToastVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void DismissToast()
    {
        _toastTimer.Stop();
        IsToastVisible = false;
    }

    private void ExecuteToastAction()
    {
        Action? action = ActiveToast?.OnAction;
        DismissToast();
        action?.Invoke();
    }

    public void Dispose()
    {
        _dialogService.ToastRequested -= OnToastRequested;
        _toastTimer.Stop();
        Generator.Dispose();
    }
}
