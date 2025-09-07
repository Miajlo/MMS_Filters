namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents the result of validating <see cref="FilterSettings"/>.
/// <para>
/// Properties:
/// <list type="bullet">
/// <item><c>IsValid</c>: True if all settings are valid; otherwise, false.</item>
/// <item><c>InvalidSettings</c>: Array of invalid setting descriptions. Empty if <c>IsValid</c> is true.</item>
/// </list>
/// </para>
/// </summary>
public readonly record struct SettingsCheckResult(
    bool IsValid,
    string[] InvalidSettings
);