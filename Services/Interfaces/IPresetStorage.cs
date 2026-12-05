using System.Collections.Generic;
using CortexQR.Models;

namespace CortexQR.Services.Interfaces;

public interface IPresetStorage
{
    string PresetsDirectory { get; }
    IReadOnlyList<PresetCardItem> GetBuiltInPresets();
    IReadOnlyList<PresetCardItem> ListUserPresets();
    bool PresetExists(string presetName);
    string SavePreset(QrStylePreset preset);
    QrStylePreset LoadPreset(string filePath);
    void DeletePreset(string filePath);
    void ExportPresetToFile(QrStylePreset preset, string destinationPath);
    QrStylePreset ImportPresetFromFile(string sourcePath);
}
