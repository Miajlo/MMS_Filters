using System.Drawing.Imaging;
using System.Drawing;
namespace ImageServiceLibrary.Extensions; 
public static class BitmapExtensions {
    /// <summary>
    /// Ensures the bitmap is in a supported pixel format for image processing operations.
    /// </summary>
    /// <param name="originalBitmap">The bitmap to check and potentially convert.</param>
    /// <returns>
    /// A tuple containing the bitmap in supported format and a flag indicating if disposal is needed.
    /// </returns>
    /// <remarks>
    /// Supports 24bppRgb, 32bppRgb, and 32bppArgb formats. Converts other formats to 32bppArgb (with alpha) or 24bppRgb (without alpha).
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="originalBitmap"/> is null.</exception>
    public static (Bitmap Bitmap, bool NeedsDisposal) EnsureSupportedFormat(this Bitmap originalBitmap) {
        if (originalBitmap is null) throw new ArgumentNullException(nameof(originalBitmap));

        var pixelFormat = originalBitmap.PixelFormat;

        if (pixelFormat == PixelFormat.Format24bppRgb ||
            pixelFormat == PixelFormat.Format32bppRgb ||
            pixelFormat == PixelFormat.Format32bppArgb) {
            return (originalBitmap, false);
        }

        var targetFormat = Image.IsAlphaPixelFormat(pixelFormat)
                         ? PixelFormat.Format32bppArgb
                         : PixelFormat.Format24bppRgb;

        var rect = new Rectangle(0, 0, originalBitmap.Width, originalBitmap.Height);
        return (originalBitmap.Clone(rect, targetFormat), true);
    }
}
