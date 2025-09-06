using System.Drawing.Imaging;

namespace ImageServiceLibrary.Utils;

/// <summary>
/// Provides utility methods for working with image file extensions and formats.
/// Includes methods to retrieve built-in extensions, all supported extensions
/// (including custom formats), and generate file dialog filters.
/// </summary>
public static class ImageUtils {

    /// <summary>
    /// Retrieves a list of all image file extensions supported by the built-in .NET
    /// <see cref="ImageCodecInfo"/> encoders, such as PNG, JPEG, BMP, etc.
    /// </summary>
    /// <returns>
    /// A <see cref="List{T}"/> of file extensions (including the leading dot, e.g., <c>.png</c>),
    /// sorted alphabetically. Comparisons are case-insensitive.
    /// </returns>
    public static List<string> GetBuiltinImageExtensions() {
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();

        foreach (ImageCodecInfo codec in codecs) {
            string[] codecExtensions = codec!.FilenameExtension!.Split(';');
            foreach (string ext in codecExtensions) {
                string cleanExt = ext.Replace("*", "").ToLowerInvariant().Trim();
                if (!string.IsNullOrEmpty(cleanExt)) {
                    extensions.Add(cleanExt);
                }
            }
        }

        var result = extensions.ToList();
        result.Sort();
        return result;
    }

    /// <summary>
    /// Retrieves a list of all supported image file extensions, including
    /// both built-in formats and custom formats registered via <see cref="FormatManager"/>.
    /// </summary>
    /// <returns>
    /// A <see cref="List{T}"/> containing all supported extensions (including the leading dot),
    /// with no guaranteed order.
    /// </returns>
    public static List<string> GetAllSupportedExtensions() {
        var list = new List<string>(GetBuiltinImageExtensions());
        list.AddRange(FormatManager.GetAllCustomFormats());
        return list;
    }
}
