using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace ImageServiceLibrary.Operations;

/// <summary>
/// Applies a contrast adjustment filter to an image.
/// Processes 24-bit and 32-bit bitmaps efficiently using lookup tables and tiling.
/// </summary>
public sealed unsafe class Contrast : NonLinearOperation {
    /// <summary>
    /// Gets the type of this filter operation (CONTRAST).
    /// </summary>
    public override FilterType Type => FilterType.CONTRAST;

    /// <summary>
    /// Initializes a new instance of the <see cref="Contrast"/> class
    /// with the specified image and filter settings.
    /// </summary>
    /// <param name="currImg">The image to which the filter will be applied.</param>
    /// <param name="settings">The filter settings to use for the operation.</param>
    public Contrast(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }


    /// <summary>
    /// Applies the contrast adjustment to the given source image.
    /// </summary>
    /// <param name="source">The source bitmap.</param>
    /// <returns>A new bitmap with the contrast applied.</returns>
    protected override Bitmap ApplyInternal(Bitmap source) {
        // Support both 24-bit and 32-bit formats
        var (converted, needsDisposal) = source.EnsureSupportedFormat();
        PixelFormat pixelFormat = converted.PixelFormat;

        // Create a new bitmap for result
        Bitmap result = new Bitmap(converted.Width, converted.Height, pixelFormat);

        BitmapData srcData = converted.LockBits(
            new Rectangle(0, 0, converted.Width, converted.Height),
            ImageLockMode.ReadOnly, pixelFormat);

        BitmapData dstData = result.LockBits(
            new Rectangle(0, 0, result.Width, result.Height),
            ImageLockMode.WriteOnly, pixelFormat);

        try {
            ProcessBitmapCopy(srcData, dstData, Settings.ContrastFactor);
        }
        finally {
            converted.UnlockBits(srcData);
            result.UnlockBits(dstData);
            if (needsDisposal)
                converted.Dispose();
        }

        return result;
    }


    private unsafe void ProcessBitmapCopy(BitmapData src, BitmapData dst, float contrastFactor) {
        int width = src.Width;
        int height = src.Height;
        int srcStride = src.Stride;
        int dstStride = dst.Stride;

        byte* srcBase = (byte*)src.Scan0;
        byte* dstBase = (byte*)dst.Scan0;

        int bytesPerPixel = src.PixelFormat == PixelFormat.Format24bppRgb ? 3 : 4;
        bool hasAlpha = src.PixelFormat == PixelFormat.Format32bppArgb;

        // Pre-calculate lookup table to eliminate multiplications in inner loop
        byte[] contrastLUT = BuildContrastLookupTable(contrastFactor);

        // Tile processing for cache efficiency
        const int tileHeight = 32;
        const int tileWidth = 128;
        int numTilesY = (height + tileHeight - 1) / tileHeight;
        int numTilesX = (width + tileWidth - 1) / tileWidth;
        int totalTiles = numTilesY * numTilesX;

        int optimalParallelism = Math.Min(6, Math.Max(2, totalTiles >> 2)); // Bit shift instead of division

        Parallel.For(0, totalTiles, new ParallelOptions { MaxDegreeOfParallelism = optimalParallelism }, tileIdx => {
            int tileY = tileIdx / numTilesX;
            int tileX = tileIdx % numTilesX;

            int startY = tileY * tileHeight;
            int endY = Math.Min(startY + tileHeight, height);
            int startX = tileX * tileWidth;
            int endX = Math.Min(startX + tileWidth, width);

            ProcessTile(srcBase, dstBase, srcStride, dstStride, startX, endX, startY, endY, contrastLUT, bytesPerPixel, hasAlpha);
        });
    }



    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessTile(byte* srcBase, byte* dstBase,
        int srcStride, int dstStride, int startX, int endX, int startY, int endY,
        byte[] lut, int bytesPerPixel, bool hasAlpha) {

        byte* srcRowPtr = srcBase + (startY * srcStride);
        byte* dstRowPtr = dstBase + (startY * dstStride);

        for (int y = startY; y < endY; ++y) {          
            int pixelOffset = startX * bytesPerPixel;

            // Process pixels in groups of 4 for better cache utilization
            int x = startX;
            int endX4 = endX & ~3; // Align to 4-pixel boundary

            for (; x < endX4; x += 4) {
                ProcessPixelQuad(srcRowPtr + pixelOffset, dstRowPtr + pixelOffset, lut, bytesPerPixel, hasAlpha);
                pixelOffset += bytesPerPixel << 2; // 4 pixels * bytesPerPixel
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel(srcRowPtr + pixelOffset, dstRowPtr + pixelOffset, lut, bytesPerPixel, hasAlpha);
                pixelOffset += bytesPerPixel;
            }
            srcRowPtr += srcStride;
            dstRowPtr += dstStride;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelQuad(byte* srcPixelPtr, byte* dstPixelPtr, byte[] lut, int bytesPerPixel, bool hasAlpha) {
        int offset2 = bytesPerPixel << 1;
        int offset3 = offset2 + bytesPerPixel;

        ProcessSinglePixel(srcPixelPtr, dstPixelPtr, lut, bytesPerPixel, hasAlpha);
        ProcessSinglePixel(srcPixelPtr + bytesPerPixel, dstPixelPtr + bytesPerPixel, lut, bytesPerPixel, hasAlpha);
        ProcessSinglePixel(srcPixelPtr + offset2, dstPixelPtr + offset2, lut, bytesPerPixel, hasAlpha);
        ProcessSinglePixel(srcPixelPtr + offset3, dstPixelPtr + offset3, lut, bytesPerPixel, hasAlpha);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel(byte* srcPixelPtr, byte* dstPixelPtr, byte[] lut, int bytesPerPixel, bool hasAlpha) {
        dstPixelPtr[0] = lut[srcPixelPtr[0]]; // Blue
        dstPixelPtr[1] = lut[srcPixelPtr[1]]; // Green
        dstPixelPtr[2] = lut[srcPixelPtr[2]]; // Red

        if (hasAlpha)
            dstPixelPtr[3] = srcPixelPtr[3]; // preserve alpha
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] BuildContrastLookupTable(float contrastFactor) {
        byte[] lut = new byte[256];
        for (int i = 0; i < 256; i++) {
            float adjustedValue = ((i - 128) * contrastFactor) + 128;
            lut[i] = (byte)ClampFast(adjustedValue);
        }
        return lut;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampFast(float value) {
        return (uint)value <= 255 ? (int)value : (value < 0 ? 0 : 255);
    }
}
