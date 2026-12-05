using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CortexQR.Core;
using CortexQR.Models;
using CortexQR.Services.Interfaces;

namespace CortexQR.ViewModels;

public sealed class BatchProcessingViewModel : ObservableObject
{
    private static readonly HashSet<string> DataHeaderNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "data", "payload", "text", "content", "url", "qr", "qrdata", "qrcode", "qrcontent", "message"
    };

    private static readonly HashSet<string> FileHeaderNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "filename", "file", "name", "title", "id"
    };

    private readonly IQrGenerationService _qrService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IDialogService _dialogService;
    private readonly Func<QrStyleOptions> _getRenderSettings;
    private readonly Func<string> _getStyleSummary;
    private readonly Action _navigateToStyleAction;

    private readonly AsyncRelayCommand _startBatchCommand;
    private readonly RelayCommand _cancelBatchCommand;
    private readonly RelayCommand _openOutputFolderCommand;

    private CancellationTokenSource? _cts;
    private string _csvPath = string.Empty;
    private string _outputFolder = string.Empty;
    private string _selectedOutputFormat = "PNG";
    private ExportScaleOption _selectedScale;
    private double _progress;
    private string _statusText = "Ready to start";
    private bool _isRunning;
    private string _csvPreviewSummary = "Drop a CSV file here or browse to inspect rows.";
    private bool _isCsvValid;
    private int _detectedRowCount;

    public BatchProcessingViewModel(
        IQrGenerationService qrService,
        IFileDialogService fileDialogService,
        IDialogService dialogService,
        Func<QrStyleOptions> getRenderSettings,
        Func<string> getStyleSummary,
        Action navigateToStyleAction)
    {
        _qrService = qrService;
        _fileDialogService = fileDialogService;
        _dialogService = dialogService;
        _getRenderSettings = getRenderSettings;
        _getStyleSummary = getStyleSummary;
        _navigateToStyleAction = navigateToStyleAction;

        ScaleOptions = new[]
        {
            new ExportScaleOption("Standard (1x)", "~740 px", 20),
            new ExportScaleOption("High HD (2x)", "~1480 px", 40),
            new ExportScaleOption("Print Ultra (3x)", "~2220 px", 60),
        };
        _selectedScale = ScaleOptions[0];

        _startBatchCommand = new AsyncRelayCommand(StartBatchAsync, CanStartBatch);
        _cancelBatchCommand = new RelayCommand(CancelBatch, () => IsRunning);
        _openOutputFolderCommand = new RelayCommand(OpenOutputFolder, () => !string.IsNullOrWhiteSpace(OutputFolder) && Directory.Exists(OutputFolder));

        BrowseCsvCommand = new RelayCommand(BrowseCsv);
        BrowseOutputFolderCommand = new RelayCommand(BrowseOutputFolder);
        CreateSampleCsvCommand = new RelayCommand(CreateSampleCsv);
        EditStyleCommand = new RelayCommand(_navigateToStyleAction);
    }

    public ICommand StartBatchCommand => _startBatchCommand;
    public ICommand CancelBatchCommand => _cancelBatchCommand;
    public ICommand BrowseCsvCommand { get; }
    public ICommand BrowseOutputFolderCommand { get; }
    public ICommand CreateSampleCsvCommand { get; }
    public ICommand OpenOutputFolderCommand => _openOutputFolderCommand;
    public ICommand EditStyleCommand { get; }

    public IReadOnlyList<string> OutputFormats { get; } = new[] { "PNG", "SVG" };
    public IReadOnlyList<ExportScaleOption> ScaleOptions { get; }

    public string ActiveStyleSummary => _getStyleSummary();

    public void NotifyStyleChanged() => OnPropertyChanged(nameof(ActiveStyleSummary));

    public string CsvPath
    {
        get => _csvPath;
        set
        {
            if (SetProperty(ref _csvPath, value))
            {
                InspectCsvFile();
                _startBatchCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string OutputFolder
    {
        get => _outputFolder;
        set
        {
            if (SetProperty(ref _outputFolder, value))
            {
                _startBatchCommand.RaiseCanExecuteChanged();
                _openOutputFolderCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string SelectedOutputFormat
    {
        get => _selectedOutputFormat;
        set
        {
            if (SetProperty(ref _selectedOutputFormat, value))
            {
                OnPropertyChanged(nameof(IsRasterFormat));
                _startBatchCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsRasterFormat => !string.Equals(SelectedOutputFormat, "SVG", StringComparison.OrdinalIgnoreCase);

    public ExportScaleOption SelectedScale
    {
        get => _selectedScale;
        set => SetProperty(ref _selectedScale, value);
    }

    public double Progress
    {
        get => _progress;
        private set
        {
            if (SetProperty(ref _progress, value))
                OnPropertyChanged(nameof(ProgressPercentText));
        }
    }

    public string ProgressPercentText => $"{Progress:0}%";

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                _startBatchCommand.RaiseCanExecuteChanged();
                _cancelBatchCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string CsvPreviewSummary
    {
        get => _csvPreviewSummary;
        private set => SetProperty(ref _csvPreviewSummary, value);
    }

    public bool IsCsvValid
    {
        get => _isCsvValid;
        private set => SetProperty(ref _isCsvValid, value);
    }

    public int DetectedRowCount
    {
        get => _detectedRowCount;
        private set => SetProperty(ref _detectedRowCount, value);
    }

    public bool TryApplyDroppedCsv(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        if (!Path.GetExtension(filePath).Equals(".csv", StringComparison.OrdinalIgnoreCase) &&
            !Path.GetExtension(filePath).Equals(".txt", StringComparison.OrdinalIgnoreCase))
        {
            _dialogService.ShowToast("Drop a .csv file for batch processing.", ToastTone.Warning);
            return false;
        }

        CsvPath = filePath;
        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                OutputFolder = Path.Combine(dir, "CortexQR-Batch");
        }

        _dialogService.ShowToast($"Loaded CSV: {Path.GetFileName(filePath)}", ToastTone.Info);
        return true;
    }

    private void BrowseCsv()
    {
        string? path = _fileDialogService.OpenFile("CSV Files (*.csv)|*.csv|All Files|*.*", "Select CSV File");
        if (!string.IsNullOrWhiteSpace(path))
        {
            CsvPath = path;
            if (string.IsNullOrWhiteSpace(OutputFolder))
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                    OutputFolder = Path.Combine(dir, "CortexQR-Batch");
            }
        }
    }

    private void BrowseOutputFolder()
    {
        string? folder = _fileDialogService.OpenFolder("Select Output Folder for Generated QR Codes");
        if (!string.IsNullOrWhiteSpace(folder))
            OutputFolder = folder;
    }

    private void CreateSampleCsv()
    {
        string? path = _fileDialogService.SaveFile("CSV File (*.csv)|*.csv", "Save Sample CSV Template", "cortex-batch-sample.csv");
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            string sampleContent = string.Join(Environment.NewLine, new[]
            {
                "data,filename",
                "https://cortexqr.app,website-home",
                "https://cortexqr.app/docs,documentation",
                "WIFI:T:WPA;S:GuestWiFi;P:Welcome2026;;,office-wifi",
                "mailto:hello@cortexqr.app,contact-email"
            });

            File.WriteAllText(path, sampleContent, Encoding.UTF8);
            CsvPath = path;
            if (string.IsNullOrWhiteSpace(OutputFolder))
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                    OutputFolder = Path.Combine(dir, "CortexQR-Batch");
            }

            _dialogService.ShowToast("Sample CSV created and loaded!", ToastTone.Success);
        }
        catch (Exception ex)
        {
            _dialogService.ShowToast($"Failed to create sample CSV: {ex.Message}", ToastTone.Error);
        }
    }

    private void OpenOutputFolder()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(OutputFolder) && Directory.Exists(OutputFolder))
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{OutputFolder}\"") { UseShellExecute = true });
        }
        catch
        {
            // Ignore shell errors
        }
    }

    private void InspectCsvFile()
    {
        if (string.IsNullOrWhiteSpace(CsvPath))
        {
            IsCsvValid = false;
            DetectedRowCount = 0;
            CsvPreviewSummary = "Drop a CSV file here or browse to inspect rows.";
            return;
        }

        if (!File.Exists(CsvPath))
        {
            IsCsvValid = false;
            DetectedRowCount = 0;
            CsvPreviewSummary = "File not found.";
            return;
        }

        try
        {
            List<BatchItem> items = BuildBatchItems(CsvPath, out int skippedRows);
            DetectedRowCount = items.Count;
            IsCsvValid = items.Count > 0;
            CsvPreviewSummary = items.Count > 0
                ? $"Ready: {items.Count} QR code(s) detected" + (skippedRows > 0 ? $" ({skippedRows} empty skipped)" : string.Empty)
                : "No valid data rows found in this CSV.";
        }
        catch (Exception ex)
        {
            IsCsvValid = false;
            DetectedRowCount = 0;
            CsvPreviewSummary = $"Parse error: {ex.Message}";
        }
    }

    private bool CanStartBatch() => !IsRunning;

    private void CancelBatch()
    {
        try
        {
            _cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already finished
        }
    }

    private async Task StartBatchAsync()
    {
        if (IsRunning)
            return;

        if (string.IsNullOrWhiteSpace(CsvPath) || !File.Exists(CsvPath))
        {
            _dialogService.ShowToast("Choose a valid CSV file first.", ToastTone.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            _dialogService.ShowToast("Choose an output folder first.", ToastTone.Warning);
            return;
        }

        try
        {
            Directory.CreateDirectory(OutputFolder);
            _openOutputFolderCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync("Batch Processing", $"Unable to create output folder: {ex.Message}", ToastTone.Error);
            return;
        }

        List<BatchItem> items;
        int skippedRows;
        try
        {
            items = BuildBatchItems(CsvPath, out skippedRows);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowMessageAsync("CSV Error", $"Unable to parse CSV file: {ex.Message}", ToastTone.Error);
            return;
        }

        if (items.Count == 0)
        {
            _dialogService.ShowToast("No valid data rows found in the CSV.", ToastTone.Warning);
            return;
        }

        QrStyleOptions style = _getRenderSettings() with { PixelsPerModule = SelectedScale.PixelsPerModule };
        bool outputSvg = string.Equals(SelectedOutputFormat, "SVG", StringComparison.OrdinalIgnoreCase);

        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;
        IsRunning = true;
        Progress = 0;
        StatusText = $"0 / {items.Count}";

        var errors = new List<string>();
        int completed = 0;
        int errorCount = 0;
        int maxConcurrency = Math.Max(1, Math.Min(Environment.ProcessorCount, 4));
        using var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        var tasks = new List<Task>(items.Count);
        IProgress<BatchProgress> progress = new Progress<BatchProgress>(UpdateProgress);

        try
        {
            foreach (BatchItem item in items)
            {
                await semaphore.WaitAsync(token);

                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        GenerateAndSaveBatchItem(item, style, OutputFolder, outputSvg, token);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        lock (errors)
                            errors.Add($"Row {item.RowNumber}: {item.FileName} - {ex.Message}");
                        Interlocked.Increment(ref errorCount);
                    }
                    finally
                    {
                        int done = Interlocked.Increment(ref completed);
                        progress.Report(new BatchProgress(done, items.Count, errorCount));
                        semaphore.Release();
                    }
                }, token));
            }

            await Task.WhenAll(tasks);
        }
        catch (OperationCanceledException)
        {
            StatusText = "Cancelled";
            _dialogService.ShowToast("Batch processing cancelled", ToastTone.Warning);
            return;
        }
        finally
        {
            CancellationTokenSource? cts = _cts;
            _cts = null;
            cts?.Dispose();
            IsRunning = false;
        }

        if (errors.Count > 0)
        {
            string logPath = Path.Combine(OutputFolder, $"batch-errors-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            File.WriteAllLines(logPath, errors);
            StatusText = $"Finished with {errors.Count} error(s)";
            await _dialogService.ShowMessageAsync("Batch Complete with Errors", $"Generated {items.Count - errors.Count} of {items.Count} files.\nError log saved to:\n{logPath}", ToastTone.Warning);
        }
        else
        {
            StatusText = $"Completed · {items.Count} file(s)";
            string skippedNote = skippedRows > 0 ? $" ({skippedRows} empty skipped)" : string.Empty;
            _dialogService.ShowToast(
                $"Batch complete: {items.Count} {SelectedOutputFormat} file(s) created{skippedNote}",
                ToastTone.Success,
                actionLabel: "Open Folder",
                onAction: OpenOutputFolder);
        }
    }

    private void UpdateProgress(BatchProgress progress)
    {
        if (progress.Total <= 0)
            return;

        Progress = progress.Completed * 100d / progress.Total;
        StatusText = progress.Errors > 0
            ? $"{progress.Completed} / {progress.Total} ({progress.Errors} errors)"
            : $"{progress.Completed} / {progress.Total}";
    }

    private void GenerateAndSaveBatchItem(BatchItem item, QrStyleOptions style, string outputFolder, bool outputSvg, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        string extension = outputSvg ? ".svg" : ".png";
        string outputPath = Path.Combine(outputFolder, item.FileName + extension);

        if (outputSvg)
        {
            string svg = _qrService.GenerateSvg(item.Data, style);
            File.WriteAllText(outputPath, svg);
            return;
        }

        using Bitmap? bitmap = _qrService.GenerateBitmap(item.Data, style);
        if (bitmap == null)
            throw new InvalidOperationException("QR generation returned an empty image.");

        using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        bitmap.Save(fileStream, ImageFormat.Png);
    }

    private static List<BatchItem> BuildBatchItems(string csvPath, out int skippedRows)
    {
        string csvText = File.ReadAllText(csvPath);
        List<string[]> records = ParseCsvRecords(csvText);
        skippedRows = 0;

        if (records.Count == 0)
            return new List<BatchItem>();

        string[] firstRow = records[0];
        bool hasHeader = LooksLikeHeader(firstRow);
        int maxColumns = records.Max(r => r.Length);
        string[] headers = hasHeader ? firstRow : BuildDefaultHeaders(maxColumns);
        int dataIndex = FindColumnIndex(headers, DataHeaderNames);
        int nameIndex = FindColumnIndex(headers, FileHeaderNames);
        int startRow = hasHeader ? 1 : 0;

        if (dataIndex < 0)
            dataIndex = 0;

        var items = new List<BatchItem>();
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = startRow; i < records.Count; i++)
        {
            string[] row = records[i];
            string data = GetField(row, dataIndex).Trim();
            if (string.IsNullOrWhiteSpace(data))
            {
                skippedRows++;
                continue;
            }

            string rawName = nameIndex >= 0 ? GetField(row, nameIndex).Trim() : string.Empty;
            string fileName = BuildUniqueFileName(rawName, i + 1, usedNames);
            items.Add(new BatchItem(data, fileName, i + 1));
        }

        return items;
    }

    private static List<string[]> ParseCsvRecords(string csvText)
    {
        var records = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < csvText.Length; i++)
        {
            char c = csvText[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csvText.Length && csvText[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            if (c == '"') { inQuotes = true; continue; }

            if (c == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
                continue;
            }

            if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < csvText.Length && csvText[i + 1] == '\n')
                    i++;

                fields.Add(field.ToString());
                field.Clear();

                if (fields.Count > 1 || !string.IsNullOrWhiteSpace(fields[0]))
                    records.Add(fields.ToArray());

                fields.Clear();
                continue;
            }

            field.Append(c);
        }

        fields.Add(field.ToString());
        if (fields.Count > 1 || !string.IsNullOrWhiteSpace(fields[0]))
            records.Add(fields.ToArray());

        return records;
    }

    private static bool LooksLikeHeader(IReadOnlyList<string> row)
        => row.Any(cell =>
        {
            string normalized = NormalizeHeader(cell);
            return DataHeaderNames.Contains(normalized) || FileHeaderNames.Contains(normalized);
        });

    private static int FindColumnIndex(IReadOnlyList<string> headers, HashSet<string> candidates)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            if (candidates.Contains(NormalizeHeader(headers[i])))
                return i;
        }
        return -1;
    }

    private static string[] BuildDefaultHeaders(int count)
    {
        int columns = Math.Max(1, count);
        var headers = new string[columns];
        for (int i = 0; i < columns; i++)
            headers[i] = $"Column{i + 1}";
        return headers;
    }

    private static string GetField(IReadOnlyList<string> row, int index)
        => index >= 0 && index < row.Count ? row[index] ?? string.Empty : string.Empty;

    private static string BuildUniqueFileName(string rawName, int rowNumber, HashSet<string> usedNames)
    {
        string baseName = string.IsNullOrWhiteSpace(rawName) ? $"qr_{rowNumber:0000}" : SanitizeFileName(rawName);
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = $"qr_{rowNumber:0000}";

        string candidate = baseName;
        int suffix = 2;
        while (!usedNames.Add(candidate))
            candidate = $"{baseName}-{suffix++}";

        return candidate;
    }

    private static string SanitizeFileName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(name.Length);
        foreach (char c in name)
            builder.Append(invalid.Contains(c) ? '_' : c);
        return builder.ToString().Trim();
    }

    private static string NormalizeHeader(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
            return string.Empty;

        return header.Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
    }

    private sealed record BatchItem(string Data, string FileName, int RowNumber);
    private sealed record BatchProgress(int Completed, int Total, int Errors);
}
