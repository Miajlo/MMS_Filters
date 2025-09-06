using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Utils;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace ImageServiceLibrary.Operations;

/// <summary>
/// Represents a sharpening image operation that enhances edges and details in a bitmap.
/// </summary>
public sealed unsafe class Sharpen : NonLinearOperation {
    /// <summary>
    /// Gets the <see cref="FilterType"/> of this operation (Sharpen).
    /// </summary>
    public override FilterType Type => FilterType.SHARPEN;

    /// <summary>
    /// Initializes a new instance of the <see cref="Sharpen"/> class
    /// with the specified image and filter settings.
    /// </summary>
    /// <param name="currImg">The image to which the filter will be applied.</param>
    /// <param name="settings">The filter settings to use for the operation.</param>
    public Sharpen(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }

    /// <summary>
    /// Applies the sharpening effect to the specified <paramref name="source"/> image.
    /// </summary>
    /// <param name="source">The source <see cref="Bitmap"/> to sharpen.</param>
    /// <returns>A new <see cref="Bitmap"/> containing the sharpened image.</returns>
    /// <remarks>
    /// The method ensures the input bitmap is in a supported pixel format. It selects an optimized
    /// processing path based on the pixel format: 24bpp RGB, 32bpp ARGB/PArgb, or 32bpp RGB.
    /// If a temporary bitmap is created during format conversion, it is properly disposed.
    /// The original <paramref name="source"/> bitmap is not modified.
    /// </remarks>
    protected override Bitmap ApplyInternal(Bitmap source) {
        // Use the extension to ensure we have a supported format
        var (workingBitmap, needsDisposal) = source.EnsureSupportedFormat();

        try {
            // Now we know we have a supported format
            return workingBitmap.PixelFormat switch {
                PixelFormat.Format24bppRgb => ApplyOptimized24bpp(workingBitmap),
                PixelFormat.Format32bppArgb or PixelFormat.Format32bppPArgb => ApplyOptimized32bpp(workingBitmap, true),
                PixelFormat.Format32bppRgb => ApplyOptimized32bpp(workingBitmap, false),
                _ => throw new InvalidOperationException("Unexpected pixel format after conversion")
            };
        }
        finally {
            // Clean up if we created a temporary bitmap
            if (needsDisposal) {
                workingBitmap.Dispose();
            }
        }
    }

    private unsafe Bitmap ApplyOptimized24bpp(Bitmap source) {
        Bitmap result = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb);
        int kernelSize = Settings.SharpenKernelSize;
        float[,] kernel = ImageFilterUtils.CreateSharpenKernel(kernelSize, Settings.SharpenKernelShape, 
                                                            Settings.SharpenIntensity, Settings.SharpenNormalize,
                                                            Settings.SharpenChebyshevOrder);

        BitmapData srcData = source.LockBits(
            new Rectangle(0, 0, source.Width, source.Height),
            ImageLockMode.ReadOnly, source.PixelFormat);
        BitmapData dstData = result.LockBits(
            new Rectangle(0, 0, result.Width, result.Height),
            ImageLockMode.WriteOnly, result.PixelFormat);

        int stride = srcData.Stride;
        int width = source.Width;
        int height = source.Height;
        int radius = kernelSize / 2;

        byte* srcPtr = (byte*)srcData.Scan0;
        byte* dstPtr = (byte*)dstData.Scan0;

        // Adaptive tile sizes for better cache utilization
        int tileHeight = 64;
        int tileWidth = 128;

        ProcessTiled(srcPtr, dstPtr, stride, width, height, radius, kernel,
                     tileWidth, tileHeight, Process24bppPixels);

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    private unsafe Bitmap ApplyOptimized32bpp(Bitmap source, bool hasAlpha) {
        Bitmap result = new Bitmap(source.Width, source.Height, source.PixelFormat);
        int kernelSize = Settings.SharpenKernelSize;
        float[,] kernel = ImageFilterUtils.CreateSharpenKernel(kernelSize, Settings.SharpenKernelShape,
                                                            Settings.SharpenIntensity, Settings.SharpenNormalize,
                                                            Settings.SharpenChebyshevOrder);

        BitmapData srcData = source.LockBits(
            new Rectangle(0, 0, source.Width, source.Height),
            ImageLockMode.ReadOnly, source.PixelFormat);
        BitmapData dstData = result.LockBits(
            new Rectangle(0, 0, result.Width, result.Height),
            ImageLockMode.WriteOnly, result.PixelFormat);

        int stride = srcData.Stride;
        int width = source.Width;
        int height = source.Height;
        int radius = kernelSize / 2;

        byte* srcPtr = (byte*)srcData.Scan0;
        byte* dstPtr = (byte*)dstData.Scan0;

        // Smaller tiles for 32bpp due to more data per pixel
        int tileHeight = 48;
        int tileWidth = 96;

        if (hasAlpha) {
            ProcessTiled(srcPtr, dstPtr, stride, width, height, radius, kernel,
                        tileWidth, tileHeight, Process32bppPixelsWithAlpha);
        }
        else {
            ProcessTiled(srcPtr, dstPtr, stride, width, height, radius, kernel,
                        tileWidth, tileHeight, Process32bppPixels);
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    private unsafe void ProcessTiled(
        byte* srcPtr, byte* dstPtr, int stride, int width, int height, int radius,
        float[,] kernel, int tileWidth, int tileHeight, 
        ProcessPixelsDelegate processPixels) {

        // Process ALL pixels, not just the inner area
        int numTilesY = (height + tileHeight - 1) / tileHeight;
        int numTilesX = (width + tileWidth - 1) / tileWidth;
        int totalTiles = numTilesY * numTilesX;

        ParallelOptions options = new ParallelOptions {
            MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, totalTiles)
        };

        Parallel.For(0, totalTiles, options, tileIdx => {
            int tileY = tileIdx / numTilesX;
            int tileX = tileIdx % numTilesX;

            // Process from 0 to width/height, not from radius
            int startY = tileY * tileHeight;
            int endY = Math.Min(startY + tileHeight, height);
            int startX = tileX * tileWidth;
            int endX = Math.Min(startX + tileWidth, width);

            processPixels(srcPtr, dstPtr, stride, width, height, 
                         startX, endX, startY, endY, kernel, radius);
        });
    }

    private unsafe delegate void ProcessPixelsDelegate(
        byte* srcPtr, byte* dstPtr, int stride, int width, int height,
        int startX, int endX, int startY, int endY,
        float[,] kernel, int radius);

    private unsafe void Process24bppPixels(
        byte* srcPtr, byte* dstPtr, int stride, int width, int height,
        int startX, int endX, int startY, int endY,
        float[,] kernel, int radius) {

        int kernelSize = kernel.GetLength(0);

        for (int y = startY; y < endY; y++) {
            byte* srcRow = srcPtr + y * stride;
            byte* dstRow = dstPtr + y * stride;

            // Process 4 pixels at once for better ILP
            int x = startX;
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                Process4Pixels24bpp(srcPtr, dstRow, stride, width, height, 
                                   x, y, kernel, radius);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel24bpp(srcPtr, dstRow, stride, width, height,
                                       x, y, kernel, radius);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void Process4Pixels24bpp(
        byte* srcPtr, byte* dstRow, int stride, int width, int height,
        int x, int y, float[,] kernel, int radius) {

        int x0 = x * 3, x1 = x0 + 3, x2 = x1 + 3, x3 = x2 + 3;
        int kernelSize = kernel.GetLength(0);

        // Initialize accumulators
        float b0 = 0f, g0 = 0f, r0 = 0f;
        float b1 = 0f, g1 = 0f, r1 = 0f;
        float b2 = 0f, g2 = 0f, r2 = 0f;
        float b3 = 0f, g3 = 0f, r3 = 0f;

        // Apply kernel with edge clamping
        for (int ky = -radius; ky <= radius; ky++) {
            // Clamp Y coordinate
            int srcY = Math.Max(0, Math.Min(height - 1, y + ky));
            byte* srcRow = srcPtr + srcY * stride;

            for (int kx = -radius; kx <= radius; kx++) {
                float weight = kernel[ky + radius, kx + radius];

                // Clamp X coordinates for each pixel
                int srcX0 = Math.Max(0, Math.Min(width - 1, x + kx));
                int srcX1 = Math.Max(0, Math.Min(width - 1, x + 1 + kx));
                int srcX2 = Math.Max(0, Math.Min(width - 1, x + 2 + kx));
                int srcX3 = Math.Max(0, Math.Min(width - 1, x + 3 + kx));

                byte* p0 = srcRow + srcX0 * 3;
                byte* p1 = srcRow + srcX1 * 3;
                byte* p2 = srcRow + srcX2 * 3;
                byte* p3 = srcRow + srcX3 * 3;

                b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
                b1 += p1[0] * weight; g1 += p1[1] * weight; r1 += p1[2] * weight;
                b2 += p2[0] * weight; g2 += p2[1] * weight; r2 += p2[2] * weight;
                b3 += p3[0] * weight; g3 += p3[1] * weight; r3 += p3[2] * weight;
            }
        }

        // Write clamped results
        dstRow[x0] = ClampToByte(b0);
        dstRow[x0 + 1] = ClampToByte(g0);
        dstRow[x0 + 2] = ClampToByte(r0);

        if (x + 1 < width) {
            dstRow[x1] = ClampToByte(b1);
            dstRow[x1 + 1] = ClampToByte(g1);
            dstRow[x1 + 2] = ClampToByte(r1);
        }

        if (x + 2 < width) {
            dstRow[x2] = ClampToByte(b2);
            dstRow[x2 + 1] = ClampToByte(g2);
            dstRow[x2 + 2] = ClampToByte(r2);
        }

        if (x + 3 < width) {
            dstRow[x3] = ClampToByte(b3);
            dstRow[x3 + 1] = ClampToByte(g3);
            dstRow[x3 + 2] = ClampToByte(r3);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel24bpp(
        byte* srcPtr, byte* dstRow, int stride, int width, int height,
        int x, int y, float[,] kernel, int radius) {

        int x3 = x * 3;
        int kernelSize = kernel.GetLength(0);
        float b = 0f, g = 0f, r = 0f;

        for (int ky = -radius; ky <= radius; ky++) {
            // Clamp Y coordinate
            int srcY = Math.Max(0, Math.Min(height - 1, y + ky));
            byte* srcRow = srcPtr + srcY * stride;

            for (int kx = -radius; kx <= radius; kx++) {
                // Clamp X coordinate
                int srcX = Math.Max(0, Math.Min(width - 1, x + kx));
                float weight = kernel[ky + radius, kx + radius];
                
                byte* p = srcRow + srcX * 3;
                b += p[0] * weight;
                g += p[1] * weight;
                r += p[2] * weight;
            }
        }

        dstRow[x3] = ClampToByte(b);
        dstRow[x3 + 1] = ClampToByte(g);
        dstRow[x3 + 2] = ClampToByte(r);
    }

    private unsafe void Process32bppPixels(
        byte* srcPtr, byte* dstPtr, int stride, int width, int height,
        int startX, int endX, int startY, int endY,
        float[,] kernel, int radius) {

        for (int y = startY; y < endY; y++) {
            byte* dstRow = dstPtr + y * stride;

            // Process 4 pixels at once
            int x = startX;
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                Process4Pixels32bpp(srcPtr, dstRow, stride, width, height,
                                   x, y, kernel, radius, false);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel32bpp(srcPtr, dstRow, stride, width, height,
                                       x, y, kernel, radius, false);
            }
        }
    }

    private unsafe void Process32bppPixelsWithAlpha(
        byte* srcPtr, byte* dstPtr, int stride, int width, int height,
        int startX, int endX, int startY, int endY,
        float[,] kernel, int radius) {

        for (int y = startY; y < endY; y++) {
            byte* dstRow = dstPtr + y * stride;

            // Process 4 pixels at once
            int x = startX;
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                Process4Pixels32bpp(srcPtr, dstRow, stride, width, height,
                                   x, y, kernel, radius, true);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel32bpp(srcPtr, dstRow, stride, width, height,
                                       x, y, kernel, radius, true);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void Process4Pixels32bpp(
        byte* srcPtr, byte* dstRow, int stride, int width, int height,
        int x, int y, float[,] kernel, int radius, bool hasAlpha) {

        int x0 = x << 2, x1 = x0 + 4, x2 = x1 + 4, x3 = x2 + 4;
        int kernelSize = kernel.GetLength(0);

        float b0 = 0f, g0 = 0f, r0 = 0f;
        float b1 = 0f, g1 = 0f, r1 = 0f;
        float b2 = 0f, g2 = 0f, r2 = 0f;
        float b3 = 0f, g3 = 0f, r3 = 0f;

        // Get original alpha values for the current positions
        byte* currentRow = srcPtr + y * stride;
        byte a0 = hasAlpha ? currentRow[x0 + 3] : (byte)255;
        byte a1 = hasAlpha && x + 1 < width ? currentRow[x1 + 3] : (byte)255;
        byte a2 = hasAlpha && x + 2 < width ? currentRow[x2 + 3] : (byte)255;
        byte a3 = hasAlpha && x + 3 < width ? currentRow[x3 + 3] : (byte)255;

        for (int ky = -radius; ky <= radius; ky++) {
            // Clamp Y coordinate
            int srcY = Math.Max(0, Math.Min(height - 1, y + ky));
            byte* srcRow = srcPtr + srcY * stride;

            for (int kx = -radius; kx <= radius; kx++) {
                float weight = kernel[ky + radius, kx + radius];

                // Clamp X coordinates for each pixel
                int srcX0 = Math.Max(0, Math.Min(width - 1, x + kx));
                int srcX1 = Math.Max(0, Math.Min(width - 1, x + 1 + kx));
                int srcX2 = Math.Max(0, Math.Min(width - 1, x + 2 + kx));
                int srcX3 = Math.Max(0, Math.Min(width - 1, x + 3 + kx));

                byte* p0 = srcRow + (srcX0 << 2);
                byte* p1 = srcRow + (srcX1 << 2);
                byte* p2 = srcRow + (srcX2 << 2);
                byte* p3 = srcRow + (srcX3 << 2);

                b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
                b1 += p1[0] * weight; g1 += p1[1] * weight; r1 += p1[2] * weight;
                b2 += p2[0] * weight; g2 += p2[1] * weight; r2 += p2[2] * weight;
                b3 += p3[0] * weight; g3 += p3[1] * weight; r3 += p3[2] * weight;
            }
        }

        // Write as 32-bit values for better performance
        uint* dst32 = (uint*)(dstRow + x0);
        dst32[0] = PackPixel32(ClampToByte(b0), ClampToByte(g0), ClampToByte(r0), a0);
        
        if (x + 1 < width) {
            dst32[1] = PackPixel32(ClampToByte(b1), ClampToByte(g1), ClampToByte(r1), a1);
        }
        if (x + 2 < width) {
            dst32[2] = PackPixel32(ClampToByte(b2), ClampToByte(g2), ClampToByte(r2), a2);
        }
        if (x + 3 < width) {
            dst32[3] = PackPixel32(ClampToByte(b3), ClampToByte(g3), ClampToByte(r3), a3);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel32bpp(
        byte* srcPtr, byte* dstRow, int stride, int width, int height,
        int x, int y, float[,] kernel, int radius, bool hasAlpha) {

        int x4 = x << 2;
        int kernelSize = kernel.GetLength(0);
        float b = 0f, g = 0f, r = 0f;
        
        // Get alpha from current position
        byte* currentRow = srcPtr + y * stride;
        byte a = hasAlpha ? currentRow[x4 + 3] : (byte)255;

        for (int ky = -radius; ky <= radius; ky++) {
            // Clamp Y coordinate
            int srcY = Math.Max(0, Math.Min(height - 1, y + ky));
            byte* srcRow = srcPtr + srcY * stride;

            for (int kx = -radius; kx <= radius; kx++) {
                // Clamp X coordinate
                int srcX = Math.Max(0, Math.Min(width - 1, x + kx));
                float weight = kernel[ky + radius, kx + radius];
                
                byte* p = srcRow + (srcX << 2);
                b += p[0] * weight;
                g += p[1] * weight;
                r += p[2] * weight;
            }
        }

        uint* dst32 = (uint*)(dstRow + x4);
        *dst32 = PackPixel32(ClampToByte(b), ClampToByte(g), ClampToByte(r), a);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte ClampToByte(float value) {
        // Clamp float to byte range [0, 255]
        if (value <= 0f) return 0;
        if (value >= 255f) return 255;
        return (byte)(value + 0.5f); // Round to nearest
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint PackPixel32(byte b, byte g, byte r, byte a) {
        // Pack BGRA components into uint32 (little-endian)
        return (uint)(b | (g << 8) | (r << 16) | (a << 24));
    }
}