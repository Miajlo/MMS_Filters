using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.CustomFormats;
using System.Diagnostics.CodeAnalysis;

namespace ImageServiceLibrary.Utils;

/// <summary>
/// Provides management for custom image formats, including registration, lookup, and supported format queries.
/// </summary>
public static class FormatManager {
    private static readonly Dictionary<string, CustomImageFormat> _formats = [];

    static FormatManager() {
        // Register all supported formats
        RegisterFormat(new FWCA());
        RegisterFormat(new TTST());
    }

    /// <summary>
    /// Determines whether a custom image format with the specified extension is supported.
    /// </summary>
    /// <param name="extension">The file extension to check (e.g., "fwca").</param>
    /// <returns><c>true</c> if the extension is registered and supported; otherwise, <c>false</c>.</returns>
    public static bool IsSupportedCustomExtension(string extension) {
        return _formats.ContainsKey(extension);
    }

    /// <summary>
    /// Registers a new custom image format for use in the system.
    /// </summary>
    /// <param name="format">The custom image format to register.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="format"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">Thrown if the <see cref="CustomImageFormat.Extension"/> is null, empty, or whitespace.</exception>
    public static void RegisterFormat(CustomImageFormat format) {
        ArgumentNullException.ThrowIfNull(format);

        if (string.IsNullOrWhiteSpace(format.Extension)) 
            throw new ArgumentException("Extension cannot be empty");
        _formats[format.Extension.ToLowerInvariant()] = format;
    }

    /// <summary>
    /// Attempts to retrieve the registered <see cref="CustomImageFormat"/> for the specified extension.
    /// </summary>
    /// <param name="extension">The file extension to look up.</param>
    /// <param name="format">When this method returns, contains the corresponding format if found; otherwise, <c>null</c>.</param>
    /// <returns><c>true</c> if a format is registered for the extension; otherwise, <c>false</c>.</returns>
    public static bool TryGetFormat(string extension,
                                    [NotNullWhen(true)] out CustomImageFormat? format) 
    {
        return _formats.TryGetValue(extension.ToLowerInvariant(), out format);
    }

    /// <summary>
    /// Gets the registered <see cref="CustomImageFormat"/> for the specified extension, or <c>null</c> if none exists.
    /// </summary>
    /// <param name="extension">The file extension to look up.</param>
    /// <returns>The format registered for the extension, or <c>null</c> if the extension is not registered or invalid.</returns>
    public static CustomImageFormat? GetFormat(string extension) {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        return _formats.TryGetValue(extension, out var format) ? format : null;
    }

    /// <summary>
    /// Returns all currently registered custom image format extensions.
    /// </summary>
    /// <returns>An <see cref="IEnumerable{T}"/> containing all registered extensions.</returns>
    public static IEnumerable<string> GetAllCustomFormats()
        => _formats.Keys.ToList();
    
}
