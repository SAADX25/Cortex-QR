<p align="center">
  <img src="Assets/Brand/LOGO.ICO" alt="Cortex QR Logo" width="96" />
</p>

<h1 align="center">Cortex QR Studio</h1>

<p align="center">
  A modern, local-first Windows desktop studio for generating fully customizable QR codes — built with C#, .NET 10, WPF, MVVM, and Material Design.
</p>

<p align="center">
  <a href="https://github.com/SAADX25/Cortex-QR/releases/latest"><img src="https://img.shields.io/github/v/release/SAADX25/Cortex-QR?style=flat-square&color=0A84FF" alt="GitHub Release" /></a>
  <img src="https://img.shields.io/badge/.NET_10-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/C%23-239120?style=flat-square&logo=csharp&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/WPF-0078D4?style=flat-square&logo=windows&logoColor=white" alt="WPF" />
  <img src="https://img.shields.io/badge/Platform-Windows_x64-0078D6?style=flat-square&logo=windows&logoColor=white" alt="Windows x64" />
  <a href="https://github.com/SAADX25/Cortex-QR/commits/main"><img src="https://img.shields.io/github/last-commit/SAADX25/Cortex-QR?style=flat-square&color=1A2D4A" alt="Last Commit" /></a>
</p>

---

## About

Cortex QR Studio is a local-first QR code designer for Windows that goes far beyond plain black-and-white squares. It gives you real-time visual control over colors, gradients, module & eye geometry, brand logos, scanability health, reusable style presets, and high-speed CSV batch exports — completely offline with zero cloud dependencies.

---

## Features

### Interactive QR Generator
- **5 payload types** — Text / URL (auto-formatted), Wi-Fi (with password show/hide toggle), vCard 3.0 contact cards, Email (`mailto:`), and Phone (`tel:`)
- **Organized tabbed inspector** — Clean `Content`, `Design`, and `Logo` tabs eliminate endless scrolling
- **Real-time debounced preview** — Background rendering keeps typing, sliders, and live color picking smooth
- **Live scanability & contrast meter** — Computes WCAG contrast ratios across foreground, gradient, eyes, and background plus logo safe-size checks (`ECCLevel.H` 30% error correction)
- **Interactive studio stage** — Switch preview backdrops (`Dark`, `Dot Grid`, `Light Print`), shuffle styles, or click quick-fill starter chips

### Styling & Brand Logos
- **One-click Quick Palettes** — 8 curated palettes plus Swap Foreground/Background and Sync Eyes actions
- **Live-preview Color Picker** — Drag HSV/Alpha or pick quick swatches while watching the QR update live; Cancel restores the previous color
- **Visual shape selectors** — Interactive 3×3 tile pickers for 9 Module Patterns (`Squares`, `Rounded Squares`, `Dots / Circles`, `Liquid`, `Diamonds`, `H-Bars`, `V-Bars`, `Classy`, `Stars`) and 9 Finder Eyes (`Square`, `Soft`, `Circle`, `Leaf`, `Shield`, `Tech Cut`, `Teardrop`, `Dot Frame`, `Jewel`)
- **Drag-and-drop Logo import** — Drop any PNG/JPG/BMP onto the Logo card or directly onto the QR Preview stage, with live thumbnail preview, 10–35% scale presets, and cutout padding toggle

### Style Presets
- **32 Built-in Studio Designs** — Curated 2-column gallery with live mini QR previews across `Dark`, `Light`, `Gradient`, `Luxury`, and `Brand` categories
- **Custom saved presets** — Save, search, 1-click apply, overwrite, and delete presets stored in `%LocalAppData%\CortexQR\Presets`
- **Shareable JSON presets** — Import and export preset `.json` files

### Export & Productivity
- **Copy to clipboard** (`Ctrl+Shift+C`) — Paste generated QR codes directly into designs, documents, or chats
- **Multi-resolution raster export** (`Ctrl+S`) — Save PNG or JPEG in `Standard (1x)`, `High HD (2x)`, or `Print Ultra (3x)`
- **Scalable SVG export** (`Ctrl+E`) — Vector output with `<linearGradient>` definitions and embedded base64 logos
- **Non-blocking Toast notifications** — Actionable feedback with one-click **Show File** / **Open Folder**

### Batch Processing
- **Drag-and-drop CSV import** — Drop any CSV with a `data` column and optional `filename` column
- **Pre-flight CSV inspection** — Validates and previews detected row counts before starting
- **One-click Sample CSV generator** — Creates and loads an example CSV template instantly
- **Concurrent export** — Generates up to 4 QR codes in parallel as PNG (selectable resolution) or SVG using your current live style, with live progress and timestamped error logs

---

## Installation

### Download the Installer

1. Go to the [Latest Release](https://github.com/SAADX25/Cortex-QR/releases/latest)
2. Download `CortexQR-Setup-v2.0.0.exe`
3. Run the installer and follow the prompts
4. Launch **Cortex QR** from the Start Menu or optional desktop shortcut

### Build from Source

**Prerequisites:**
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or later)
- Windows x64

```bash
git clone https://github.com/SAADX25/Cortex-QR.git
cd Cortex-QR
dotnet restore
dotnet build
dotnet run
```

To publish a self-contained release and build the installer (requires [Inno Setup 6](https://jrsoftware.org/isdl.php)):

```powershell
cd Installer
.\build-installer.ps1
```

---

## Project Structure

```text
Cortex QR/
├── Assets/Brand/                # Application icon & brand mark
├── Core/                        # MVVM foundation & value converters
│   ├── ObservableObject.cs
│   ├── RelayCommand.cs
│   ├── AsyncRelayCommand.cs
│   └── Converters/
│       └── Converters.cs
├── Helpers/                     # UI behaviors & shared utilities
│   ├── ColorHelper.cs           # Hex parsing & WCAG scanability calculator
│   ├── ComboBoxAssist.cs
│   ├── ImageHelper.cs           # Non-locking image loading & bitmap conversion
│   ├── PasswordBoxAssist.cs
│   └── WindowMaximizeFix.cs     # Taskbar-safe WM_GETMINMAXINFO maximize handler
├── Models/                      # Domain & UI state models
│   ├── AppEnums.cs
│   ├── QrStyleOptions.cs
│   ├── QrStylePreset.cs
│   └── UiModels.cs
├── Resources/Themes/            # Modular WPF Dark & Light design system
│   ├── Colors.Dark.xaml
│   ├── Colors.Light.xaml
│   ├── Typography.xaml
│   ├── Buttons.xaml
│   ├── Inputs.xaml
│   └── Theme.xaml
├── Services/                    # Business logic & platform adapters
│   ├── Interfaces/              # Service abstractions
│   ├── Qr/                      # Split QR rendering & payload engine
│   │   ├── QrGenerationService.cs
│   │   ├── QrBitmapRenderer.cs
│   │   ├── QrSvgRenderer.cs
│   │   ├── QrGeometryHelper.cs
│   │   └── QrPayloadBuilder.cs
│   ├── PresetStorage.cs
│   ├── FileDialogService.cs
│   ├── DialogService.cs
│   ├── ClipboardService.cs
│   ├── ThemeService.cs
│   └── UserConfigService.cs
├── ViewModels/                  # Workspace MVVM state & commands
│   ├── MainViewModel.cs
│   ├── GeneratorViewModel.cs
│   ├── BatchProcessingViewModel.cs
│   └── PresetsViewModel.cs
├── Views/                       # Thin modular WPF views
│   ├── MainWindow.xaml(.cs)
│   ├── Panels/
│   │   ├── GeneratorPanelView.xaml(.cs)
│   │   ├── BatchPanelView.xaml(.cs)
│   │   ├── PresetsPanelView.xaml(.cs)
│   │   └── PreviewStageView.xaml(.cs)
│   ├── Controls/
│   │   ├── ColorRow.xaml(.cs)
│   │   ├── ColorPickerPopup.xaml(.cs)
│   │   └── ToastBanner.xaml(.cs)
│   └── Dialogs/
│       ├── MessageDialogView.xaml(.cs)
│       ├── ConfirmDialogView.xaml(.cs)
│       └── InputPromptDialogView.xaml(.cs)
├── Installer/                   # Inno Setup packaging scripts
├── App.xaml(.cs)
└── CortexQR.csproj
```

---

## Tech Stack

| Component | Technology |
|---|---|
| Language | C# (.NET 10) |
| UI Framework | WPF (Windows Presentation Foundation) |
| Architecture | Clean MVVM with Dependency Injection-ready Service Interfaces |
| Design System | Modular WPF Theme Dictionaries + [Material Design In XAML Toolkit](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit) |
| QR Engine | [QRCoder](https://github.com/codebude/QRCoder) 1.8.0 |
| Rendering | Split GDI+ Bitmap Renderer & Custom SVG Vector Builder |
| Installer | [Inno Setup 6](https://jrsoftware.org/isinfo.php) |

---

## Roadmap

- [x] Copy QR code to clipboard
- [x] Drag-and-drop logo import
- [x] Custom QR export resolutions (1x / 2x / 3x)
- [x] Preset import/export (share presets as JSON files)
- [x] Live contrast & scanability indicator
- [x] Light/Dark UI theme toggle
- [ ] Additional export formats (PDF, EPS)
- [ ] QR code scanning / decoding
- [ ] Automated unit test suite

---

## Privacy

Cortex QR Studio is 100% local-first. All QR generation, rendering, preset storage, and file I/O run locally on your machine. User settings and presets are stored under `%LocalAppData%\CortexQR`.
