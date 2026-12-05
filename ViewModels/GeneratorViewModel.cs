using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CortexQR.Core;
using CortexQR.Helpers;
using CortexQR.Models;
using CortexQR.Services.Interfaces;
using MediaColor = System.Windows.Media.Color;

namespace CortexQR.ViewModels;

public sealed class GeneratorViewModel : ObservableObject, IDisposable
{
    private readonly IQrGenerationService _qrService;
    private readonly IQrPayloadBuilder _payloadBuilder;
    private readonly IFileDialogService _fileDialogService;
    private readonly IDialogService _dialogService;
    private readonly IClipboardService _clipboardService;
    private readonly IUserConfigService _configService;

    private readonly RelayCommand _saveImageCommand;
    private readonly RelayCommand _exportSvgCommand;
    private readonly RelayCommand _copyQrCommand;
    private readonly RelayCommand _clearLogoCommand;

    private CancellationTokenSource? _renderCts;
    private Bitmap? _currentBitmap;
    private bool _suppressRender;
    private int _randomPaletteIndex;

    // Navigation & UI state
    private GeneratorInspectorTab _activeInspectorTab = GeneratorInspectorTab.Content;
    private PreviewBackdropMode _previewBackdrop = PreviewBackdropMode.Dark;
    private bool _isWifiPasswordVisible;
    private int _previewZoomPercent = 100;
    private bool _isAppDarkMode = true;

    // Payload state
    private QrPayloadType _payloadType = QrPayloadType.TextUrl;
    private string _textContent = string.Empty;
    private string _wifiSsid = string.Empty;
    private string _wifiPassword = string.Empty;
    private string _wifiAuthMode = "WPA2";
    private bool _wifiHidden;
    private string _vCardFullName = string.Empty;
    private string _vCardPhone = string.Empty;
    private string _vCardEmail = string.Empty;
    private string _vCardCompany = string.Empty;
    private string _vCardWebsite = string.Empty;
    private string _emailAddress = string.Empty;
    private string _emailSubject = string.Empty;
    private string _emailBody = string.Empty;
    private string _phoneNumber = string.Empty;

    // Style state
    private MediaColor _foregroundColor = Colors.Black;
    private MediaColor _foreground2Color = MediaColor.FromRgb(0x25, 0x63, 0xEB);
    private bool _useGradient;
    private MediaColor _backgroundColor = Colors.White;
    private MediaColor _finderColor = Colors.Black;
    private MediaColor _innerEyeColor = Colors.Black;
    private string _moduleShape = "Squares";
    private string _eyeShape = "Square";

    // Logo state
    private string _logoPath = string.Empty;
    private BitmapImage? _logoThumbnail;
    private int _logoSizePercent = 18;
    private bool _addLogoBackground = true;

    // Output & Preview state
    private BitmapImage? _qrPreviewImage;
    private bool _hasQrCode;
    private int _payloadLength;
    private string _payloadTypeBadge = "URL / Text";
    private ScanabilityReport _scanability = ColorHelper.EvaluateScanability(QrStyleOptions.Default);
    private ExportScaleOption _selectedExportScale;

    public GeneratorViewModel(
        IQrGenerationService qrService,
        IQrPayloadBuilder payloadBuilder,
        IFileDialogService fileDialogService,
        IDialogService dialogService,
        IClipboardService clipboardService,
        IUserConfigService configService)
    {
        _qrService = qrService;
        _payloadBuilder = payloadBuilder;
        _fileDialogService = fileDialogService;
        _dialogService = dialogService;
        _clipboardService = clipboardService;
        _configService = configService;

        ExportScaleOptions = new[]
        {
            new ExportScaleOption("Standard (1x)", "~740 px · Web & screen", 20),
            new ExportScaleOption("High HD (2x)", "~1480 px · Crisp sharing", 40),
            new ExportScaleOption("Print Ultra (3x)", "~2220 px · Print ready", 60),
        };
        _selectedExportScale = ExportScaleOptions[1];

        QuickPalettes = CreateQuickPalettes();
        WifiAuthModes = new[] { "WPA2", "WPA", "WEP", "No Password" };

        _saveImageCommand = new RelayCommand(SaveImage, () => HasQrCode);
        _exportSvgCommand = new RelayCommand(ExportSvg, () => HasQrCode);
        _copyQrCommand = new RelayCommand(CopyQrToClipboard, () => HasQrCode);
        _clearLogoCommand = new RelayCommand(ClearLogo, () => HasLogo);

        BrowseLogoCommand = new RelayCommand(BrowseLogo);
        SetLogoSizeCommand = new RelayCommand(p =>
        {
            if (p != null && int.TryParse(p.ToString(), out int pct))
                LogoSizePercent = Math.Clamp(pct, 10, 35);
        });

        ApplyQuickPaletteCommand = new RelayCommand(p =>
        {
            if (p is QuickPalette palette)
                ApplyQuickPalette(palette);
        });

        SwapColorsCommand = new RelayCommand(SwapForegroundBackground);
        SyncEyesCommand = new RelayCommand(SyncEyesToForeground);
        RandomizeStyleCommand = new RelayCommand(RandomizeStyle);
        ResetAllCommand = new RelayCommand(ResetAll);
        PasteContentCommand = new RelayCommand(PasteIntoActiveInput);
        ClearContentCommand = new RelayCommand(ClearCurrentPayload);
        TrySampleCommand = new RelayCommand(p => LoadSample(p?.ToString()));
        ToggleWifiPasswordVisibilityCommand = new RelayCommand(() => IsWifiPasswordVisible = !IsWifiPasswordVisible);
        SetBackdropCommand = new RelayCommand(p =>
        {
            if (p is string s && Enum.TryParse<PreviewBackdropMode>(s, true, out var mode))
                PreviewBackdrop = mode;
        });

        ZoomInCommand = new RelayCommand(() => PreviewZoomPercent += 15, () => PreviewZoomPercent < 130);
        ZoomOutCommand = new RelayCommand(() => PreviewZoomPercent -= 15, () => PreviewZoomPercent > 70);
        ResetZoomCommand = new RelayCommand(() => PreviewZoomPercent = 100);

        LoadUserSettings();
        UpdateScanability();
    }

    // ── Events ─────────────────────────────────────────────────────────────
    public event EventHandler? StyleChanged;

    // ── Collections ────────────────────────────────────────────────────────
    public IReadOnlyList<ExportScaleOption> ExportScaleOptions { get; }
    public IReadOnlyList<QuickPalette> QuickPalettes { get; }
    public IReadOnlyList<string> WifiAuthModes { get; }

    // ── Commands ───────────────────────────────────────────────────────────
    public ICommand SaveImageCommand => _saveImageCommand;
    public ICommand ExportSvgCommand => _exportSvgCommand;
    public ICommand CopyQrCommand => _copyQrCommand;
    public ICommand BrowseLogoCommand { get; }
    public ICommand ClearLogoCommand => _clearLogoCommand;
    public ICommand SetLogoSizeCommand { get; }
    public ICommand ApplyQuickPaletteCommand { get; }
    public ICommand SwapColorsCommand { get; }
    public ICommand SyncEyesCommand { get; }
    public ICommand RandomizeStyleCommand { get; }
    public ICommand ResetAllCommand { get; }
    public ICommand PasteContentCommand { get; }
    public ICommand ClearContentCommand { get; }
    public ICommand TrySampleCommand { get; }
    public ICommand ToggleWifiPasswordVisibilityCommand { get; }
    public ICommand SetBackdropCommand { get; }
    public ICommand ZoomInCommand { get; }
    public ICommand ZoomOutCommand { get; }
    public ICommand ResetZoomCommand { get; }

    // ── Inspector & Preview Controls ───────────────────────────────────────
    public GeneratorInspectorTab ActiveInspectorTab
    {
        get => _activeInspectorTab;
        set => SetProperty(ref _activeInspectorTab, value);
    }

    public PreviewBackdropMode PreviewBackdrop
    {
        get => _previewBackdrop;
        set
        {
            if (SetProperty(ref _previewBackdrop, value))
                SaveUserSettings();
        }
    }

    public int PreviewZoomPercent
    {
        get => _previewZoomPercent;
        set
        {
            int clamped = Math.Clamp(value, 70, 130);
            if (SetProperty(ref _previewZoomPercent, clamped))
            {
                OnPropertyChanged(nameof(PreviewDisplaySize));
                (ZoomInCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (ZoomOutCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public double PreviewDisplaySize => Math.Round(320.0 * (PreviewZoomPercent / 100.0));

    public string ExportScaleBadge => SelectedExportScale.PixelsPerModule switch
    {
        >= 60 => "Print 3x",
        >= 40 => "HD 2x",
        _ => "1x"
    };

    public void SyncAppThemePreference(bool isDarkMode)
    {
        _isAppDarkMode = isDarkMode;
        SaveUserSettings();
    }

    public ExportScaleOption SelectedExportScale
    {
        get => _selectedExportScale;
        set
        {
            if (SetProperty(ref _selectedExportScale, value))
            {
                OnPropertyChanged(nameof(ExportScaleBadge));
                SaveUserSettings();
            }
        }
    }

    public bool IsWifiPasswordVisible
    {
        get => _isWifiPasswordVisible;
        set => SetProperty(ref _isWifiPasswordVisible, value);
    }

    // ── Payload Properties ─────────────────────────────────────────────────
    public QrPayloadType PayloadType
    {
        get => _payloadType;
        set
        {
            if (SetProperty(ref _payloadType, value))
            {
                PayloadTypeBadge = value switch
                {
                    QrPayloadType.WiFi => "Wi-Fi Network",
                    QrPayloadType.VCard => "Contact vCard",
                    QrPayloadType.Email => "Email Message",
                    QrPayloadType.Phone => "Phone Call",
                    _ => "URL / Text"
                };
                ScheduleRender();
            }
        }
    }

    public string TextContent
    {
        get => _textContent;
        set { if (SetProperty(ref _textContent, value)) ScheduleRender(); }
    }

    public string WifiSsid
    {
        get => _wifiSsid;
        set { if (SetProperty(ref _wifiSsid, value)) ScheduleRender(); }
    }

    public string WifiPassword
    {
        get => _wifiPassword;
        set { if (SetProperty(ref _wifiPassword, value)) ScheduleRender(); }
    }

    public string WifiAuthMode
    {
        get => _wifiAuthMode;
        set
        {
            if (SetProperty(ref _wifiAuthMode, value))
            {
                OnPropertyChanged(nameof(IsWifiPasswordEnabled));
                ScheduleRender();
            }
        }
    }

    public bool IsWifiPasswordEnabled => !string.Equals(WifiAuthMode, "No Password", StringComparison.OrdinalIgnoreCase);

    public bool WifiHidden
    {
        get => _wifiHidden;
        set { if (SetProperty(ref _wifiHidden, value)) ScheduleRender(); }
    }

    public string VCardFullName
    {
        get => _vCardFullName;
        set { if (SetProperty(ref _vCardFullName, value)) ScheduleRender(); }
    }

    public string VCardPhone
    {
        get => _vCardPhone;
        set { if (SetProperty(ref _vCardPhone, value)) ScheduleRender(); }
    }

    public string VCardEmail
    {
        get => _vCardEmail;
        set { if (SetProperty(ref _vCardEmail, value)) ScheduleRender(); }
    }

    public string VCardCompany
    {
        get => _vCardCompany;
        set { if (SetProperty(ref _vCardCompany, value)) ScheduleRender(); }
    }

    public string VCardWebsite
    {
        get => _vCardWebsite;
        set { if (SetProperty(ref _vCardWebsite, value)) ScheduleRender(); }
    }

    public string EmailAddress
    {
        get => _emailAddress;
        set { if (SetProperty(ref _emailAddress, value)) ScheduleRender(); }
    }

    public string EmailSubject
    {
        get => _emailSubject;
        set { if (SetProperty(ref _emailSubject, value)) ScheduleRender(); }
    }

    public string EmailBody
    {
        get => _emailBody;
        set { if (SetProperty(ref _emailBody, value)) ScheduleRender(); }
    }

    public string PhoneNumber
    {
        get => _phoneNumber;
        set { if (SetProperty(ref _phoneNumber, value)) ScheduleRender(); }
    }

    // ── Styling Properties ─────────────────────────────────────────────────
    public MediaColor ForegroundColor
    {
        get => _foregroundColor;
        set { if (SetProperty(ref _foregroundColor, value)) OnStylePropertyChanged(); }
    }

    public MediaColor Foreground2Color
    {
        get => _foreground2Color;
        set { if (SetProperty(ref _foreground2Color, value)) OnStylePropertyChanged(); }
    }

    public bool UseGradient
    {
        get => _useGradient;
        set { if (SetProperty(ref _useGradient, value)) OnStylePropertyChanged(); }
    }

    public MediaColor BackgroundColor
    {
        get => _backgroundColor;
        set { if (SetProperty(ref _backgroundColor, value)) OnStylePropertyChanged(); }
    }

    public MediaColor FinderColor
    {
        get => _finderColor;
        set { if (SetProperty(ref _finderColor, value)) OnStylePropertyChanged(); }
    }

    public MediaColor InnerEyeColor
    {
        get => _innerEyeColor;
        set { if (SetProperty(ref _innerEyeColor, value)) OnStylePropertyChanged(); }
    }

    public string ModuleShape
    {
        get => _moduleShape;
        set { if (SetProperty(ref _moduleShape, value)) OnStylePropertyChanged(); }
    }

    public string EyeShape
    {
        get => _eyeShape;
        set { if (SetProperty(ref _eyeShape, value)) OnStylePropertyChanged(); }
    }

    // ── Logo Properties ────────────────────────────────────────────────────
    public string LogoPath
    {
        get => _logoPath;
        set
        {
            if (SetProperty(ref _logoPath, value))
            {
                bool exists = !string.IsNullOrWhiteSpace(value) && File.Exists(value);
                LogoThumbnail = exists ? ImageHelper.LoadImageNoLock(value, decodePixelWidth: 96) : null;
                OnPropertyChanged(nameof(HasLogo));
                OnPropertyChanged(nameof(LogoFileName));
                _clearLogoCommand.RaiseCanExecuteChanged();
                SaveUserSettings();
                OnStylePropertyChanged();
            }
        }
    }

    public bool HasLogo => !string.IsNullOrWhiteSpace(LogoPath) && File.Exists(LogoPath);

    public string LogoFileName => HasLogo ? Path.GetFileName(LogoPath) : "Drop PNG / JPG or browse";

    public BitmapImage? LogoThumbnail
    {
        get => _logoThumbnail;
        private set => SetProperty(ref _logoThumbnail, value);
    }

    public int LogoSizePercent
    {
        get => _logoSizePercent;
        set { if (SetProperty(ref _logoSizePercent, Math.Clamp(value, 10, 35))) OnStylePropertyChanged(); }
    }

    public bool AddLogoBackground
    {
        get => _addLogoBackground;
        set { if (SetProperty(ref _addLogoBackground, value)) OnStylePropertyChanged(); }
    }

    // ── Live Preview & Health Properties ───────────────────────────────────
    public BitmapImage? QrPreviewImage
    {
        get => _qrPreviewImage;
        private set => SetProperty(ref _qrPreviewImage, value);
    }

    public bool HasQrCode
    {
        get => _hasQrCode;
        private set
        {
            if (SetProperty(ref _hasQrCode, value))
            {
                _saveImageCommand.RaiseCanExecuteChanged();
                _exportSvgCommand.RaiseCanExecuteChanged();
                _copyQrCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int PayloadLength
    {
        get => _payloadLength;
        private set => SetProperty(ref _payloadLength, value);
    }

    public string PayloadTypeBadge
    {
        get => _payloadTypeBadge;
        private set => SetProperty(ref _payloadTypeBadge, value);
    }

    public ScanabilityReport Scanability
    {
        get => _scanability;
        private set => SetProperty(ref _scanability, value);
    }

    public string ActiveStyleSummary
    {
        get
        {
            string grad = UseGradient ? "Gradient" : "Solid";
            string logo = HasLogo ? $" · Logo ({LogoSizePercent}%)" : string.Empty;
            return $"{ModuleShape} · {EyeShape} Eyes · {grad}{logo}";
        }
    }

    // ── Public Methods ─────────────────────────────────────────────────────
    public QrStyleOptions CaptureStyleOptions(int? pixelsPerModuleOverride = null)
    {
        return new QrStyleOptions(
            Foreground: ForegroundColor,
            Foreground2: Foreground2Color,
            UseGradient: UseGradient,
            Background: BackgroundColor,
            Finder: FinderColor,
            InnerEye: InnerEyeColor,
            ModuleShape: ModuleShape,
            EyeShape: EyeShape,
            LogoPath: LogoPath,
            LogoSizePercent: LogoSizePercent,
            AddLogoBackground: AddLogoBackground,
            PixelsPerModule: pixelsPerModuleOverride ?? 20);
    }

    public QrStylePreset CreatePresetSnapshot(string name)
    {
        return new QrStylePreset
        {
            Name = name,
            Foreground = ColorHelper.ToHex(ForegroundColor),
            Foreground2 = ColorHelper.ToHex(Foreground2Color),
            Background = ColorHelper.ToHex(BackgroundColor),
            Finder = ColorHelper.ToHex(FinderColor),
            InnerEye = ColorHelper.ToHex(InnerEyeColor),
            UseGradient = UseGradient,
            ModuleShape = ModuleShape,
            EyeShape = EyeShape,
            LogoPath = LogoPath,
            LogoSizePercent = LogoSizePercent,
            AddLogoBackground = AddLogoBackground
        };
    }

    public void ApplyPreset(QrStylePreset preset)
    {
        _suppressRender = true;
        try
        {
            UseGradient = preset.UseGradient;
            ForegroundColor = ColorHelper.ParseOrDefault(preset.Foreground, ForegroundColor);
            Foreground2Color = ColorHelper.ParseOrDefault(preset.Foreground2, Foreground2Color);
            BackgroundColor = ColorHelper.ParseOrDefault(preset.Background, BackgroundColor);
            FinderColor = ColorHelper.ParseOrDefault(preset.Finder, FinderColor);
            InnerEyeColor = ColorHelper.ParseOrDefault(preset.InnerEye, InnerEyeColor);

            if (!string.IsNullOrWhiteSpace(preset.ModuleShape))
                ModuleShape = preset.ModuleShape;

            if (!string.IsNullOrWhiteSpace(preset.EyeShape))
                EyeShape = preset.EyeShape;

            if (preset.LogoSizePercent is >= 10 and <= 35)
                LogoSizePercent = preset.LogoSizePercent;

            AddLogoBackground = preset.AddLogoBackground;

            if (!preset.IsBuiltIn)
                LogoPath = preset.LogoPath ?? string.Empty;
        }
        finally
        {
            _suppressRender = false;
        }

        OnStylePropertyChanged();
    }

    public bool TryApplyDroppedLogo(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp"))
        {
            _dialogService.ShowToast("Unsupported image format. Drop a PNG, JPG, or BMP file.", ToastTone.Warning);
            return false;
        }

        LogoPath = filePath;
        _dialogService.ShowToast($"Logo applied: {Path.GetFileName(filePath)}", ToastTone.Success);
        return true;
    }

    public string BuildCurrentPayload()
    {
        return PayloadType switch
        {
            QrPayloadType.WiFi => _payloadBuilder.BuildWifi(WifiSsid, WifiPassword, WifiAuthMode, WifiHidden),
            QrPayloadType.VCard => _payloadBuilder.BuildVCard(VCardFullName, VCardPhone, VCardEmail, VCardCompany, VCardWebsite),
            QrPayloadType.Email => _payloadBuilder.BuildEmail(EmailAddress, EmailSubject, EmailBody),
            QrPayloadType.Phone => _payloadBuilder.BuildPhone(PhoneNumber),
            _ => _payloadBuilder.BuildTextOrUrl(TextContent)
        };
    }

    public void Dispose()
    {
        CancelAndDisposeRenderCts();
        DisposeCurrentBitmap();
    }

    // ── Private Helpers ────────────────────────────────────────────────────
    private void CancelAndDisposeRenderCts()
    {
        CancellationTokenSource? cts = _renderCts;
        _renderCts = null;
        if (cts == null)
            return;

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed
        }
        finally
        {
            cts.Dispose();
        }
    }
    private void OnStylePropertyChanged()
    {
        UpdateScanability();
        OnPropertyChanged(nameof(ActiveStyleSummary));
        StyleChanged?.Invoke(this, EventArgs.Empty);
        ScheduleRender();
    }

    private void UpdateScanability()
    {
        Scanability = ColorHelper.EvaluateScanability(CaptureStyleOptions());
    }

    private void ScheduleRender()
    {
        if (_suppressRender)
            return;

        string payload = BuildCurrentPayload();
        PayloadLength = payload.Length;

        CancelAndDisposeRenderCts();

        if (string.IsNullOrWhiteSpace(payload))
        {
            QrPreviewImage = null;
            HasQrCode = false;
            DisposeCurrentBitmap();
            return;
        }

        var cts = new CancellationTokenSource();
        _renderCts = cts;
        QrStyleOptions options = CaptureStyleOptions(pixelsPerModuleOverride: 20);

        _ = RenderAsync(payload, options, cts.Token);
    }

    private async Task RenderAsync(string payload, QrStyleOptions options, CancellationToken token)
    {
        try
        {
            await Task.Delay(35, token);

            (Bitmap? bitmap, BitmapImage? preview) = await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                Bitmap? bmp = _qrService.GenerateBitmap(payload, options);
                BitmapImage? img = bmp != null ? ImageHelper.ConvertBitmapToBitmapSource(bmp) : null;
                return (bmp, img);
            }, token);

            if (token.IsCancellationRequested)
            {
                bitmap?.Dispose();
                return;
            }

            DisposeCurrentBitmap();
            _currentBitmap = bitmap;
            QrPreviewImage = preview;
            HasQrCode = preview != null;
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer input
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"QR Render error: {ex.Message}");
        }
    }

    private void BrowseLogo()
    {
        string? path = _fileDialogService.OpenFile("Image Files|*.png;*.jpg;*.jpeg;*.bmp|All Files|*.*", "Select Logo Image");
        if (!string.IsNullOrWhiteSpace(path))
        {
            LogoPath = path;
            _dialogService.ShowToast($"Logo added: {Path.GetFileName(path)}", ToastTone.Success);
        }
    }

    private void ClearLogo()
    {
        LogoPath = string.Empty;
        _dialogService.ShowToast("Logo removed", ToastTone.Info);
    }

    private void ApplyQuickPalette(QuickPalette palette)
    {
        _suppressRender = true;
        try
        {
            ForegroundColor = palette.Foreground;
            Foreground2Color = palette.Foreground2;
            UseGradient = palette.UseGradient;
            BackgroundColor = palette.Background;
            FinderColor = palette.Finder;
            InnerEyeColor = palette.InnerEye;
        }
        finally
        {
            _suppressRender = false;
        }

        OnStylePropertyChanged();
        _dialogService.ShowToast($"Applied palette: {palette.Name}", ToastTone.Info);
    }

    private void SwapForegroundBackground()
    {
        _suppressRender = true;
        try
        {
            MediaColor oldFg = ForegroundColor;
            MediaColor oldBg = BackgroundColor;
            ForegroundColor = oldBg;
            BackgroundColor = oldFg;
            FinderColor = oldBg;
            InnerEyeColor = oldBg;
        }
        finally
        {
            _suppressRender = false;
        }

        OnStylePropertyChanged();
        _dialogService.ShowToast("Swapped foreground & background colors", ToastTone.Info);
    }

    private void SyncEyesToForeground()
    {
        _suppressRender = true;
        try
        {
            FinderColor = ForegroundColor;
            InnerEyeColor = UseGradient ? Foreground2Color : ForegroundColor;
        }
        finally
        {
            _suppressRender = false;
        }

        OnStylePropertyChanged();
        _dialogService.ShowToast("Synced eye colors with foreground", ToastTone.Info);
    }

    private void RandomizeStyle()
    {
        string[] modules = { "Squares", "Rounded Squares", "Dots / Circles", "Liquid", "Diamonds", "Bars", "Vertical Bars", "Classy", "Stars" };
        string[] eyes = { "Square", "Rounded", "Circular", "Leaf", "Shield", "Cut", "Teardrop", "Dot Frame", "Diamond Eye" };

        _randomPaletteIndex = (_randomPaletteIndex + 1) % QuickPalettes.Count;
        QuickPalette palette = QuickPalettes[_randomPaletteIndex];

        _suppressRender = true;
        try
        {
            ForegroundColor = palette.Foreground;
            Foreground2Color = palette.Foreground2;
            UseGradient = palette.UseGradient;
            BackgroundColor = palette.Background;
            FinderColor = palette.Finder;
            InnerEyeColor = palette.InnerEye;
            ModuleShape = modules[Random.Shared.Next(modules.Length)];
            EyeShape = eyes[Random.Shared.Next(eyes.Length)];
        }
        finally
        {
            _suppressRender = false;
        }

        OnStylePropertyChanged();
        _dialogService.ShowToast($"Styled with {palette.Name} ({ModuleShape})", ToastTone.Info);
    }

    private void ResetAll()
    {
        _suppressRender = true;
        try
        {
            PayloadType = QrPayloadType.TextUrl;
            TextContent = string.Empty;
            WifiSsid = string.Empty;
            WifiPassword = string.Empty;
            WifiAuthMode = "WPA2";
            WifiHidden = false;
            VCardFullName = string.Empty;
            VCardPhone = string.Empty;
            VCardEmail = string.Empty;
            VCardCompany = string.Empty;
            VCardWebsite = string.Empty;
            EmailAddress = string.Empty;
            EmailSubject = string.Empty;
            EmailBody = string.Empty;
            PhoneNumber = string.Empty;

            ForegroundColor = Colors.Black;
            Foreground2Color = MediaColor.FromRgb(0x25, 0x63, 0xEB);
            UseGradient = false;
            BackgroundColor = Colors.White;
            FinderColor = Colors.Black;
            InnerEyeColor = Colors.Black;
            ModuleShape = "Squares";
            EyeShape = "Square";
            LogoPath = string.Empty;
            LogoSizePercent = 18;
            AddLogoBackground = true;
            PreviewZoomPercent = 100;
        }
        finally
        {
            _suppressRender = false;
        }

        OnStylePropertyChanged();
        _dialogService.ShowToast("Workspace reset to defaults", ToastTone.Info);
    }

    private void PasteIntoActiveInput()
    {
        string clip = _clipboardService.GetText().Trim();
        if (string.IsNullOrWhiteSpace(clip))
        {
            _dialogService.ShowToast("Clipboard does not contain text", ToastTone.Warning);
            return;
        }

        switch (PayloadType)
        {
            case QrPayloadType.WiFi:
                WifiSsid = clip;
                break;
            case QrPayloadType.VCard:
                VCardFullName = clip;
                break;
            case QrPayloadType.Email:
                EmailAddress = clip;
                break;
            case QrPayloadType.Phone:
                PhoneNumber = clip;
                break;
            default:
                TextContent = clip;
                break;
        }

        _dialogService.ShowToast("Pasted from clipboard", ToastTone.Info);
    }

    private void ClearCurrentPayload()
    {
        _suppressRender = true;
        try
        {
            switch (PayloadType)
            {
                case QrPayloadType.WiFi:
                    WifiSsid = string.Empty;
                    WifiPassword = string.Empty;
                    WifiHidden = false;
                    break;
                case QrPayloadType.VCard:
                    VCardFullName = string.Empty;
                    VCardPhone = string.Empty;
                    VCardEmail = string.Empty;
                    VCardCompany = string.Empty;
                    VCardWebsite = string.Empty;
                    break;
                case QrPayloadType.Email:
                    EmailAddress = string.Empty;
                    EmailSubject = string.Empty;
                    EmailBody = string.Empty;
                    break;
                case QrPayloadType.Phone:
                    PhoneNumber = string.Empty;
                    break;
                default:
                    TextContent = string.Empty;
                    break;
            }
        }
        finally
        {
            _suppressRender = false;
        }

        ScheduleRender();
    }

    private void LoadSample(string? kind)
    {
        ActiveInspectorTab = GeneratorInspectorTab.Content;
        _suppressRender = true;
        try
        {
            switch (kind?.ToLowerInvariant())
            {
                case "wifi":
                    PayloadType = QrPayloadType.WiFi;
                    WifiSsid = "Cortex-Studio-5G";
                    WifiPassword = "StudioAccess2026";
                    WifiAuthMode = "WPA2";
                    WifiHidden = false;
                    break;

                case "vcard":
                    PayloadType = QrPayloadType.VCard;
                    VCardFullName = "Alex Carter";
                    VCardPhone = "+1 555 019 4820";
                    VCardEmail = "alex@cortexqr.app";
                    VCardCompany = "Cortex Studio";
                    VCardWebsite = "https://cortexqr.app";
                    break;

                case "email":
                    PayloadType = QrPayloadType.Email;
                    EmailAddress = "hello@cortexqr.app";
                    EmailSubject = "Hello from Cortex QR";
                    EmailBody = "Scanned via Cortex QR Studio.";
                    break;

                default:
                    PayloadType = QrPayloadType.TextUrl;
                    TextContent = "https://cortexqr.app";
                    break;
            }
        }
        finally
        {
            _suppressRender = false;
        }

        ScheduleRender();
    }

    private void CopyQrToClipboard()
    {
        string payload = BuildCurrentPayload();
        if (string.IsNullOrWhiteSpace(payload))
            return;

        try
        {
            QrStyleOptions options = CaptureStyleOptions(SelectedExportScale.PixelsPerModule);
            using Bitmap? highRes = _qrService.GenerateBitmap(payload, options);
            if (highRes == null)
                return;

            _clipboardService.SetImage(highRes);
            _dialogService.ShowToast($"QR copied to clipboard ({highRes.Width}×{highRes.Height}px)", ToastTone.Success);
        }
        catch (Exception ex)
        {
            _dialogService.ShowToast($"Failed to copy: {ex.Message}", ToastTone.Error);
        }
    }

    private void SaveImage()
    {
        string payload = BuildCurrentPayload();
        if (string.IsNullOrWhiteSpace(payload))
            return;

        string? destination = _fileDialogService.SaveFile(
            "PNG Image (*.png)|*.png|JPEG Image (*.jpg)|*.jpg",
            "Save QR Code Image",
            "CortexQR");

        if (string.IsNullOrWhiteSpace(destination))
            return;

        try
        {
            QrStyleOptions options = CaptureStyleOptions(SelectedExportScale.PixelsPerModule);
            using Bitmap? highRes = _qrService.GenerateBitmap(payload, options);
            if (highRes == null)
                return;

            bool isJpeg = Path.GetExtension(destination).Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                          Path.GetExtension(destination).Equals(".jpeg", StringComparison.OrdinalIgnoreCase);

            highRes.Save(destination, isJpeg ? ImageFormat.Jpeg : ImageFormat.Png);

            string savedPath = destination;
            _dialogService.ShowToast(
                $"Saved {Path.GetFileName(savedPath)} ({highRes.Width}×{highRes.Height}px)",
                ToastTone.Success,
                actionLabel: "Show File",
                onAction: () => RevealInExplorer(savedPath));
        }
        catch (Exception ex)
        {
            _ = _dialogService.ShowMessageAsync("Save Failed", $"Error saving image: {ex.Message}", ToastTone.Error);
        }
    }

    private void ExportSvg()
    {
        string payload = BuildCurrentPayload();
        if (string.IsNullOrWhiteSpace(payload))
            return;

        string? destination = _fileDialogService.SaveFile(
            "SVG Vector (*.svg)|*.svg",
            "Export QR Code as SVG",
            "CortexQR");

        if (string.IsNullOrWhiteSpace(destination))
            return;

        try
        {
            string svg = _qrService.GenerateSvg(payload, CaptureStyleOptions());
            File.WriteAllText(destination, svg);

            string savedPath = destination;
            _dialogService.ShowToast(
                $"Exported vector {Path.GetFileName(savedPath)}",
                ToastTone.Success,
                actionLabel: "Show File",
                onAction: () => RevealInExplorer(savedPath));
        }
        catch (Exception ex)
        {
            _ = _dialogService.ShowMessageAsync("Export Failed", $"Error exporting SVG: {ex.Message}", ToastTone.Error);
        }
    }

    private void LoadUserSettings()
    {
        _suppressRender = true;
        try
        {
            UserSettings settings = _configService.Load();
            _isAppDarkMode = settings.IsDarkMode;
            if (!string.IsNullOrWhiteSpace(settings.LastLogoPath) && File.Exists(settings.LastLogoPath))
                LogoPath = settings.LastLogoPath;

            if (settings.ExportScaleIndex >= 0 && settings.ExportScaleIndex < ExportScaleOptions.Count)
                _selectedExportScale = ExportScaleOptions[settings.ExportScaleIndex];

            if (Enum.TryParse<PreviewBackdropMode>(settings.PreviewBackdrop, true, out var mode))
                _previewBackdrop = mode;
        }
        finally
        {
            _suppressRender = false;
        }
    }

    private void SaveUserSettings()
    {
        int scaleIdx = 1;
        for (int i = 0; i < ExportScaleOptions.Count; i++)
        {
            if (ExportScaleOptions[i] == SelectedExportScale)
            {
                scaleIdx = i;
                break;
            }
        }

        _configService.Save(new UserSettings(LogoPath, scaleIdx, PreviewBackdrop.ToString(), _isAppDarkMode));
    }

    private void DisposeCurrentBitmap()
    {
        _currentBitmap?.Dispose();
        _currentBitmap = null;
    }

    private static void RevealInExplorer(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{filePath}\"") { UseShellExecute = true });
        }
        catch
        {
            // Ignore shell launch errors
        }
    }

    private static IReadOnlyList<QuickPalette> CreateQuickPalettes()
    {
        static MediaColor Hex(string h) => ColorHelper.ParseOrDefault(h, Colors.Black);

        return new[]
        {
            new QuickPalette("Classic",      Hex("#000000"), Hex("#000000"), false, Hex("#FFFFFF"), Hex("#000000"), Hex("#000000")),
            new QuickPalette("Cortex Blue",  Hex("#0F172A"), Hex("#2563EB"), true,  Hex("#FFFFFF"), Hex("#1D4ED8"), Hex("#0F172A")),
            new QuickPalette("Ocean Cyan",   Hex("#0C4A6E"), Hex("#06B6D4"), true,  Hex("#F8FAFC"), Hex("#0284C7"), Hex("#0F172A")),
            new QuickPalette("Emerald",      Hex("#064E3B"), Hex("#10B981"), true,  Hex("#FFFFFF"), Hex("#047857"), Hex("#064E3B")),
            new QuickPalette("Royal Violet", Hex("#312E81"), Hex("#7C3AED"), true,  Hex("#FFFFFF"), Hex("#5B21B6"), Hex("#1E1B4B")),
            new QuickPalette("Sunset Coral", Hex("#9A3412"), Hex("#E11D48"), true,  Hex("#FFFBF7"), Hex("#BE123C"), Hex("#7C2D12")),
            new QuickPalette("Dark Glow",    Hex("#E0F2FE"), Hex("#38BDF8"), true,  Hex("#0B1120"), Hex("#0EA5E9"), Hex("#F8FAFC")),
            new QuickPalette("Cyber Matrix", Hex("#34D399"), Hex("#22D3EE"), true,  Hex("#071311"), Hex("#10B981"), Hex("#ECFDF5")),
            new QuickPalette("Midnight Gold",Hex("#FDE68A"), Hex("#F59E0B"), true,  Hex("#111116"), Hex("#D97706"), Hex("#FFFBEB")),
            new QuickPalette("Synthwave",    Hex("#F472B6"), Hex("#38BDF8"), true,  Hex("#0F0A1F"), Hex("#EC4899"), Hex("#E0F2FE")),
            new QuickPalette("Espresso",     Hex("#3B1F0E"), Hex("#78350F"), true,  Hex("#FDF8F2"), Hex("#451A03"), Hex("#92400E")),
            new QuickPalette("Rose Quartz",  Hex("#581C87"), Hex("#DB2777"), true,  Hex("#FFF7FA"), Hex("#86198F"), Hex("#500724")),
        };
    }
}
