using System.Drawing.Imaging;
namespace ImageServiceLibrary.Extensions;

/// <summary>
/// Provides extension methods for working with strings in the context of image processing.
/// </summary>
public static class StringExtensions {
    /// <summary>
    /// Converts a file extension string to the corresponding ImageFormat
    /// </summary>
    /// <param name="extension">The file extension (with or without the dot)</param>
    /// <returns>The corresponding ImageFormat</returns>
    /// <exception cref="ArgumentException">Thrown when extension is null or empty</exception>
    /// <exception cref="NotSupportedException">Thrown when no codec is found for the extension</exception>
    public static ImageFormat ToImageFormat(this string extension) {
        if (string.IsNullOrWhiteSpace(extension))
            throw new ArgumentException("Extension cannot be null or empty", nameof(extension));

        // Ensure extension starts with a dot
        if (!extension.StartsWith("."))
            extension = "." + extension;

        // Get all available image encoders
        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();

        foreach (ImageCodecInfo codec in codecs) {
            // Check if any of the codec's file extensions match our extension
            var extensions = codec.FilenameExtension!.Split(';');
            foreach (var ext in extensions) {
                // Remove the "*" from "*.jpg" format
                string cleanExt = ext.Replace("*", "").ToLowerInvariant();
                if (cleanExt.Equals(extension, StringComparison.OrdinalIgnoreCase))                    
                    return new ImageFormat(codec.FormatID);  // Create ImageFormat directly from the codec's FormatID GUID

            }
        }

        throw new NotSupportedException($"No codec found for extension '{extension}'");
    }
}
