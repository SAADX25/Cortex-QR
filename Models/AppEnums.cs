namespace CortexQR.Models;

public enum QrPayloadType
{
    TextUrl,
    WiFi,
    VCard,
    Email,
    Phone
}

public enum WorkspaceSection
{
    Generator,
    Batch,
    Presets
}

public enum GeneratorInspectorTab
{
    Content,
    Design,
    Logo
}

public enum PreviewBackdropMode
{
    Dark,
    Grid,
    Light
}
