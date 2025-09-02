using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace ImageServiceLibrary.Operations;

public sealed unsafe class Contrast : NonLinearOperation {
    public override FilterType Type => FilterType.CONTRAST;

    public Contrast(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }

    protected override Bitmap ApplyInternal(Bitmap source) {
        // Support both 24-bit and 32-bit formats
        PixelFormat pixelFormat = source.PixelFormat;

        var (converted, needsDisposal) = source.EnsureSupportedFormat();

        BitmapData data = converted.LockBits(
            new Rectangle(0, 0, source.Width, source.Height),
            ImageLockMode.ReadWrite, pixelFormat);

        try {
            ProcessBitmapInPlace(data, Settings.ContrastFactor);
        }
        finally {
            source.UnlockBits(data);
            if (needsDisposal)
                source.Dispose();
        }

        return source;
    }

    private unsafe void ProcessBitmapInPlace(BitmapData data, float contrastFactor) {
        int stride = data.Stride;
        int width = data.Width;
        int height = data.Height;
        byte* basePtr = (byte*)data.Scan0;

        // Determine bytes per pixel based on format
        int bytesPerPixel = data.PixelFormat == PixelFormat.Format24bppRgb ? 3 : 4;
        bool hasAlpha = data.PixelFormat == PixelFormat.Format32bppArgb;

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

            ProcessTile(basePtr, stride, startX, endX, startY, endY, contrastLUT, bytesPerPixel, hasAlpha);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessTile(byte* basePtr, int stride, int startX, int endX, int startY, int endY,
        byte[] lut, int bytesPerPixel, bool hasAlpha) {
        for (int y = startY; y < endY; y++) {
            byte* rowPtr = basePtr + (y * stride);
            int pixelOffset = startX * bytesPerPixel; // Use actual bytes per pixel

            // Process pixels in groups of 4 for better cache utilization
            int x = startX;
            int endX4 = endX & ~3; // Align to 4-pixel boundary

            // Vectorized processing of 4 pixels at once
            for (; x < endX4; x += 4) {
                ProcessPixelQuad(rowPtr + pixelOffset, lut, bytesPerPixel, hasAlpha);
                pixelOffset += bytesPerPixel << 2; // 4 pixels * bytesPerPixel
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel(rowPtr + pixelOffset, lut, bytesPerPixel, hasAlpha);
                pixelOffset += bytesPerPixel;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelQuad(byte* pixelPtr, byte[] lut, int bytesPerPixel, bool hasAlpha) {
        // Process 4 pixels - unrolled for better performance
        // Calculate offsets once to avoid repeated multiplication
        int offset2 = bytesPerPixel << 1; // bytesPerPixel * 2
        int offset3 = offset2 + bytesPerPixel; // bytesPerPixel * 3

        ProcessSinglePixel(pixelPtr, lut, bytesPerPixel, hasAlpha);
        ProcessSinglePixel(pixelPtr + bytesPerPixel, lut, bytesPerPixel, hasAlpha);
        ProcessSinglePixel(pixelPtr + offset2, lut, bytesPerPixel, hasAlpha);
        ProcessSinglePixel(pixelPtr + offset3, lut, bytesPerPixel, hasAlpha);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel(byte* pixelPtr, byte[] lut, int bytesPerPixel, bool hasAlpha) {
        // Apply contrast to B, G, R channels using lookup table (no multiplications)
        pixelPtr[0] = lut[pixelPtr[0]]; // Blue
        pixelPtr[1] = lut[pixelPtr[1]]; // Green
        pixelPtr[2] = lut[pixelPtr[2]]; // Red

        // For 32-bit formats, preserve alpha channel (don't modify pixelPtr[3])
        // For 24-bit formats, there is no alpha channel
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] BuildContrastLookupTable(float contrastFactor) {
        byte[] lut = new byte[256];

        // Pre-calculate all possible contrast values
        // This eliminates all multiplications from the inner loop
        for (int i = 0; i < 256; i++) {
            float adjustedValue = ((i - 128) * contrastFactor) + 128;
            lut[i] = (byte)ClampFast(adjustedValue);
        }

        return lut;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampFast(float value) {
        // Optimized clamping using unsigned comparison
        return (uint)value <= 255 ? (int)value : (value < 0 ? 0 : 255);
    }
}