using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Extensions; 
public static class StringExtensions {
    /// <summary>
    /// Converts a file extension string to the corresponding ImageFormat
    /// </summary>
    /// <param name="extension">The file extension (with or without the dot)</param>
    /// <returns>The corresponding ImageFormat</returns>
    /// <exception cref="ArgumentException">Thrown when extension is null or empty</exception>
    /// <exception cref="NotSupportedException">Thrown when no codec is found for the extension</exception>
    public static ImageFormat ToImageFormat(this string extension) {
        if (string.IsNullOrEmpty(extension))
            throw new ArgumentException("Extension cannot be null or empty", nameof(extension));

        // Ensure extension starts with a dot
        if (!extension.StartsWith("."))
            extension = "." + extension;

        // Get all available image encoders
        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();

        foreach (ImageCodecInfo codec in codecs) {
            // Check if any of the codec's file extensions match our extension
            string[] extensions = codec.FilenameExtension!.Split(';');
            foreach (string ext in extensions) {
                // Remove the "*" from "*.jpg" format
                string cleanExt = ext.Replace("*", "").ToLowerInvariant();
                if (cleanExt.Equals(extension, StringComparison.OrdinalIgnoreCase)) {
                    // Create ImageFormat directly from the codec's FormatID GUID
                    return new ImageFormat(codec.FormatID);
                }
            }
        }

        throw new NotSupportedException($"No codec found for extension '{extension}'");
    }
}
