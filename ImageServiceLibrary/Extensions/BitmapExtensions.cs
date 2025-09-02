using System.Drawing.Imaging;
using System.Drawing;
namespace ImageServiceLibrary.Extensions; 
public static class BitmapExtensions {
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
