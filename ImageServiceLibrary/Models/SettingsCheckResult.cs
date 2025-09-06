namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents the result of validating <see cref="FilterSettings"/>.
/// </summary>
public readonly record struct SettingsCheckResult(

    /// <summary>
    /// True if all settings are valid; otherwise, false.
    /// </summary>
    bool IsValid,

    /// <summary>
    /// An array of strings describing invalid settings.
    /// Empty if <see cref="IsValid"/> is <c>true</c>.
    /// </summary>
    string[] InvalidSettings
);
