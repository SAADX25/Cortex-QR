using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using CortexQR.Core;
using CortexQR.Models;
using CortexQR.Services.Interfaces;

namespace CortexQR.ViewModels;

public sealed class PresetsViewModel : ObservableObject
{
    private readonly IPresetStorage _presetStorage;
    private readonly IQrGenerationService _qrService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IDialogService _dialogService;
    private readonly Func<string, QrStylePreset> _captureCurrentPreset;
    private readonly Action<QrStylePreset> _applyPresetToGenerator;

    private List<PresetCardItem> _allBuiltInPresets = new();
    private List<PresetCardItem> _allUserPresets = new();
    private string _searchQuery = string.Empty;
    private string _selectedCategory = "All";
    private string _activePresetName = string.Empty;

    public PresetsViewModel(
        IPresetStorage presetStorage,
        IQrGenerationService qrService,
        IFileDialogService fileDialogService,
        IDialogService dialogService,
        Func<string, QrStylePreset> captureCurrentPreset,
        Action<QrStylePreset> applyPresetToGenerator)
    {
        _presetStorage = presetStorage;
        _qrService = qrService;
        _fileDialogService = fileDialogService;
        _dialogService = dialogService;
        _captureCurrentPreset = captureCurrentPreset;
        _applyPresetToGenerator = applyPresetToGenerator;

        Categories = new[] { "All", "Dark", "Light", "Gradient", "Luxury", "Brand" };

        SaveCurrentPresetCommand = new AsyncRelayCommand(SaveCurrentPresetAsync);
        ApplyPresetCommand = new RelayCommand(p => { if (p is PresetCardItem item) ApplyPreset(item); });
        DeletePresetCommand = new AsyncRelayCommand(p => p is PresetCardItem item ? DeletePresetAsync(item) : Task.CompletedTask);
        ExportPresetCommand = new RelayCommand(p => { if (p is PresetCardItem item) ExportPreset(item); });
        ImportPresetCommand = new RelayCommand(ImportPreset);
        SelectCategoryCommand = new RelayCommand(p =>
        {
            if (p is string cat)
                SelectedCategory = cat;
        });

        LoadPresets();
    }

    public IReadOnlyList<string> Categories { get; }
    public ObservableCollection<PresetCardItem> FilteredBuiltInPresets { get; } = new();
    public ObservableCollection<PresetCardItem> FilteredUserPresets { get; } = new();

    public ICommand SaveCurrentPresetCommand { get; }
    public ICommand ApplyPresetCommand { get; }
    public ICommand DeletePresetCommand { get; }
    public ICommand ExportPresetCommand { get; }
    public ICommand ImportPresetCommand { get; }
    public ICommand SelectCategoryCommand { get; }

    public int SavedPresetCount => _allUserPresets.Count;
    public int FilteredBuiltInCount => FilteredBuiltInPresets.Count;

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
                ApplyFilter();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                ApplyFilter();
        }
    }

    public string ActivePresetName
    {
        get => _activePresetName;
        private set
        {
            if (SetProperty(ref _activePresetName, value))
                UpdateActiveHighlight();
        }
    }

    public void LoadPresets()
    {
        _allBuiltInPresets = _presetStorage.GetBuiltInPresets().ToList();
        _allUserPresets = _presetStorage.ListUserPresets().ToList();
        OnPropertyChanged(nameof(SavedPresetCount));
        ApplyFilter();
        UpdateActiveHighlight();
        _ = PopulateThumbnailsAsync(_allBuiltInPresets.Concat(_allUserPresets).ToList());
    }

    private async Task PopulateThumbnailsAsync(IReadOnlyList<PresetCardItem> items)
    {
        var missing = items.Where(i => i.PreviewImage == null).ToList();
        if (missing.Count == 0)
            return;

        await Task.Run(() =>
        {
            foreach (PresetCardItem item in missing)
            {
                try
                {
                    BitmapImage? thumb = _qrService.GeneratePresetThumbnail(item.Preset);
                    if (thumb == null) continue;

                    var dispatcher = Application.Current?.Dispatcher;
                    if (dispatcher == null || dispatcher.CheckAccess())
                        item.PreviewImage = thumb;
                    else
                        dispatcher.BeginInvoke(() => item.PreviewImage = thumb);
                }
                catch
                {
                    // Non-fatal thumbnail error
                }
            }
        });
    }

    private void ApplyFilter()
    {
        string query = SearchQuery.Trim();
        bool allCategories = string.Equals(SelectedCategory, "All", StringComparison.OrdinalIgnoreCase);

        FilteredBuiltInPresets.Clear();
        foreach (PresetCardItem item in _allBuiltInPresets)
        {
            bool catMatch = allCategories || string.Equals(item.Category, SelectedCategory, StringComparison.OrdinalIgnoreCase);
            if (catMatch && Matches(item, query))
                FilteredBuiltInPresets.Add(item);
        }

        FilteredUserPresets.Clear();
        foreach (PresetCardItem item in _allUserPresets)
        {
            if (Matches(item, query))
                FilteredUserPresets.Add(item);
        }

        OnPropertyChanged(nameof(FilteredBuiltInCount));
    }

    private void UpdateActiveHighlight()
    {
        foreach (PresetCardItem item in _allBuiltInPresets.Concat(_allUserPresets))
            item.IsActive = string.Equals(item.Name, ActivePresetName, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Matches(PresetCardItem item, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        return item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               item.Subtitle.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               item.ShapeTag.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               item.Category.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyPreset(PresetCardItem item)
    {
        try
        {
            QrStylePreset preset = item.IsBuiltIn
                ? item.Preset
                : _presetStorage.LoadPreset(item.FilePath);

            _applyPresetToGenerator(preset);
            ActivePresetName = item.Name;
            _dialogService.ShowToast($"Applied \"{item.Name}\"", ToastTone.Success);
        }
        catch (Exception ex)
        {
            _dialogService.ShowToast($"Unable to load preset: {ex.Message}", ToastTone.Error);
        }
    }

    private async Task SaveCurrentPresetAsync()
    {
        string? name = await _dialogService.PromptTextAsync(
            title: "Save Style Preset",
            label: "Preset Name",
            placeholder: "e.g., Brand Gradient Blue",
            defaultValue: string.IsNullOrWhiteSpace(ActivePresetName) ? null : ActivePresetName,
            confirmLabel: "Save Preset");

        if (string.IsNullOrWhiteSpace(name))
            return;

        try
        {
            if (_presetStorage.PresetExists(name))
            {
                bool overwrite = await _dialogService.ConfirmAsync(
                    title: "Overwrite Existing Preset?",
                    message: "A saved preset with this name already exists. Replacing it will update its saved colors and shapes.",
                    confirmLabel: "Overwrite",
                    isDanger: false,
                    highlightItem: name);

                if (!overwrite)
                    return;
            }

            QrStylePreset preset = _captureCurrentPreset(name);
            _presetStorage.SavePreset(preset);
            ActivePresetName = name;
            LoadPresets();
            _dialogService.ShowToast($"Saved preset \"{name}\"", ToastTone.Success);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync("Save Preset", $"Unable to save preset: {ex.Message}", ToastTone.Error);
        }
    }

    private async Task DeletePresetAsync(PresetCardItem item)
    {
        if (item.IsBuiltIn)
            return;

        bool confirmed = await _dialogService.ConfirmAsync(
            title: "Delete Saved Preset?",
            message: "This permanently removes the preset from your saved collection. Your active QR design will stay untouched.",
            confirmLabel: "Delete",
            isDanger: true,
            highlightItem: item.Name);

        if (!confirmed)
            return;

        try
        {
            _presetStorage.DeletePreset(item.FilePath);
            if (string.Equals(ActivePresetName, item.Name, StringComparison.OrdinalIgnoreCase))
                ActivePresetName = string.Empty;

            LoadPresets();
            _dialogService.ShowToast($"Deleted \"{item.Name}\"", ToastTone.Info);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync("Delete Preset", $"Unable to delete preset: {ex.Message}", ToastTone.Error);
        }
    }

    private void ExportPreset(PresetCardItem item)
    {
        string? destination = _fileDialogService.SaveFile(
            "Cortex QR Preset (*.json)|*.json",
            "Export Style Preset",
            $"{item.Name}.json");

        if (string.IsNullOrWhiteSpace(destination))
            return;

        try
        {
            _presetStorage.ExportPresetToFile(item.Preset, destination);
            _dialogService.ShowToast($"Exported \"{item.Name}\"", ToastTone.Success);
        }
        catch (Exception ex)
        {
            _dialogService.ShowToast($"Export failed: {ex.Message}", ToastTone.Error);
        }
    }

    private void ImportPreset()
    {
        string? source = _fileDialogService.OpenFile(
            "Cortex QR Preset (*.json)|*.json",
            "Import Style Preset");

        if (string.IsNullOrWhiteSpace(source))
            return;

        try
        {
            QrStylePreset imported = _presetStorage.ImportPresetFromFile(source);
            LoadPresets();
            _applyPresetToGenerator(imported);
            ActivePresetName = imported.Name;
            _dialogService.ShowToast($"Imported & applied \"{imported.Name}\"", ToastTone.Success);
        }
        catch (Exception ex)
        {
            _dialogService.ShowToast($"Invalid preset file: {ex.Message}", ToastTone.Error);
        }
    }
}
