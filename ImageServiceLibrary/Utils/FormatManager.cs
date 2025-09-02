using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.CustomFormats;
using System.Diagnostics.CodeAnalysis;

namespace ImageServiceLibrary.Utils;


public static class FormatManager {
    private static readonly Dictionary<string, ICustomImageFormat> _formats = [];

    static FormatManager() {
        // Register all supported formats
        RegisterFormat(new FWCA());
        RegisterFormat(new TTST());
    }

    public static bool IsSupportedCustomExtension(string extension) 
        =>_formats.ContainsKey(extension);
    

    public static void RegisterFormat(ICustomImageFormat format) {
        if (format == null) throw new ArgumentNullException(nameof(format));
        if (string.IsNullOrWhiteSpace(format.Extension)) throw new ArgumentException("Extension cannot be empty");
        _formats[format.Extension.ToLowerInvariant()] = format;
    }

    public static bool TryGetFormat(string extension,
                                    [NotNullWhen(true)] out ICustomImageFormat? format) 
    {
        return _formats.TryGetValue(extension.ToLowerInvariant(), out format);
    }

    public static ICustomImageFormat? GetFormat(string extension) {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        return _formats.TryGetValue(extension, out var format) ? format : null;
    }

    public static IEnumerable<string> GetAllCustomFormats()
        => _formats.Keys.ToList();
    
}
