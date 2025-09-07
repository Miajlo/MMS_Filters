using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Extensions;
using System.Drawing;

namespace ImageServiceLibrary.Operations;

/// <summary>
/// Applies a pixelation effect to an image.
/// Groups pixels into blocks, reducing detail while preserving overall colors, 
/// and processes 24-bit and 32-bit bitmaps efficiently.
/// </summary>
public sealed unsafe class Pixelate : NonLinearOperation {
    /// <summary>
    /// Gets the type of this filter operation (PIXELATE).
    /// </summary>
    public override FilterType Type => FilterType.PIXELATE;

    /// <summary>
    /// Initializes a new instance of the <see cref="Pixelate"/> class
    /// with the specified image and filter settings.
    /// </summary>
    /// <param name="currImg">The image to which the filter will be applied.</param>
    /// <param name="settings">The filter settings to use for the operation.</param>
    public Pixelate(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }

    /// <summary>
    /// Applies the pixelation effect to the specified <paramref name="source"/> image.
    /// </summary>
    /// <param name="source">The source <see cref="Bitmap"/> to be pixelated.</param>
    /// <returns>A new <see cref="Bitmap"/> containing the pixelated image.</returns>
    /// <remarks>
    /// This method processes the image using the current <see cref="FilterSettings"/>.
    /// The original <paramref name="source"/> image remains unchanged.
    /// </remarks>
    protected override Bitmap ApplyInternal(Bitmap source) {
        if (Settings.CurrentPixelBlockSize < FilterSettingsLimits.MinPixelSize)
            throw new ArgumentException("pixelSize must be >= 1");

        var (converted, needsDisposal) = source.EnsureSupportedFormat();

        try {
            int pixelSize = Settings.CurrentPixelBlockSize;
            Bitmap pixelated = new Bitmap(converted.Width, converted.Height, converted.PixelFormat);
            Rectangle rect = new Rectangle(0, 0, converted.Width, converted.Height);

            var srcData = converted.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, converted.PixelFormat);
            var dstData = pixelated.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, pixelated.PixelFormat);

            try {
                int bpp = Image.GetPixelFormatSize(converted.PixelFormat) / 8;
                int width = converted.Width;
                int height = converted.Height;

                unsafe {
                    byte* srcBase = (byte*)srcData.Scan0;
                    byte* dstBase = (byte*)dstData.Scan0;
                    int srcStride = srcData.Stride;
                    int dstStride = dstData.Stride;

                    Parallel.For(0, (height + pixelSize - 1) / pixelSize, blockY => {
                        int y = blockY * pixelSize;
                        if (y >= height) return;

                        int blockHeight = Math.Min(pixelSize, height - y);

                        for (int x = 0; x < width; x += pixelSize) {
                            int blockWidth = Math.Min(pixelSize, width - x);
                            long sumB = 0, sumG = 0, sumR = 0, sumA = 0;
                            int count = blockWidth * blockHeight;
                            bool hasAlpha = bpp == 4;
                            var tmpx = x * bpp;

                            // sum
                            for (int by = 0; by < blockHeight; by++) {
                                byte* srcRow = srcBase + (y + by) * srcStride + tmpx;
                                int tmp = 0;
                                for (int bx = 0; bx < blockWidth; bx++) {
                                    sumB += srcRow[tmp];
                                    sumG += srcRow[tmp + 1];
                                    sumR += srcRow[tmp + 2];
                                    if (hasAlpha)
                                        sumA += srcRow[tmp + 3];
                                    tmp += bpp;
                                }
                            }

                            byte avgB = (byte)(sumB / count);
                            byte avgG = (byte)(sumG / count);
                            byte avgR = (byte)(sumR / count);
                            byte avgA = hasAlpha ? (byte)(sumA / count) : (byte)255;

                            // write
                            for (int by = 0; by < blockHeight; by++) {
                                byte* dstRow = dstBase + (y + by) * dstStride + tmpx;
                                for (int bx = 0; bx < blockWidth; bx++) {
                                    byte* dstPixel = dstRow + bx * bpp;
                                    dstPixel[0] = avgB;
                                    dstPixel[1] = avgG;
                                    dstPixel[2] = avgR;
                                    if (hasAlpha) dstPixel[3] = avgA;
                                }
                            }
                        }
                    });
                }
            }
            finally {
                converted.UnlockBits(srcData);
                pixelated.UnlockBits(dstData);
            }

            return pixelated;
        }
        finally {
            if (needsDisposal) {
                converted.Dispose();
            }
        }
    }

    internal static int GetPixelSize(FilterSettings settings) {
        if (settings.PixelSizeMode == PixelSizeMode.EXPONETNIAL)
            return settings.CurrentPixelBlockSize * settings.PixelModifier;
        return settings.CurrentPixelBlockSize + settings.PixelModifier;
    }
}