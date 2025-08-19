using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Extensions; 
public static class BitmapExtensions {
    private static readonly string[] CustomExtensions = { ".fwca", ".owca" };

    //public static void SaveWithFormat(this Bitmap bitmap, string filePath) {
    //    if (bitmap == null)
    //        throw new ArgumentNullException(nameof(bitmap));

    //    if (string.IsNullOrEmpty(filePath))
    //        throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

    //    string ext = Path.GetExtension(filePath).ToLower();

    //    if (IsCustomExtension(ext)) {
    //        SaveCustomFormat(bitmap, filePath);
    //    }
    //    else if (IsStandardExtension(ext)) {
    //        var format = MapExtensionToImageFormat(ext);
    //        bitmap.Save(filePath, format);
    //    }
    //    else {
    //        throw new NotSupportedException($"Unsupported file extension: {ext}");
    //    }
    //}

    private static bool IsCustomExtension(string ext)
        => CustomExtensions.Contains(ext);

    private static bool IsStandardExtension(string ext) {
        var standard = ImageCodecInfo.GetImageEncoders()
            .SelectMany(e => e.FilenameExtension.Split(';'))
            .Select(e => e.TrimStart('*').ToLower());
        return standard.Contains(ext);
    }

    private static ImageFormat MapExtensionToImageFormat(string ext) => ext switch {
        ".png" => ImageFormat.Png,
        ".bmp" => ImageFormat.Bmp,
        ".gif" => ImageFormat.Gif,
        ".jpg" => ImageFormat.Jpeg,
        ".jpeg" => ImageFormat.Jpeg,
        ".tif" => ImageFormat.Tiff,
        ".tiff" => ImageFormat.Tiff,
        ".ico" => ImageFormat.Icon,
        _ => throw new NotSupportedException($"Unsupported standard format: {ext}")
    };
}
