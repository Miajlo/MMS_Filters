namespace ImageServiceLibrary.Models;
public readonly record struct SettingsCheckResult(
    bool IsValid,
    string[] InvalidSettings
);
