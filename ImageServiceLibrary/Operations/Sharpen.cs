using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Utils;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace ImageServiceLibrary.Operations;

public sealed class Sharpen : NonLinearOperation {
    public override FilterType Type => FilterType.SHARPEN;

    public Sharpen(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }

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

        // Pre-compute kernel with byte offsets
        var kernelData = PrecomputeKernelData(kernel, radius, stride, 3);

        byte* srcPtr = (byte*)srcData.Scan0;
        byte* dstPtr = (byte*)dstData.Scan0;

        // Adaptive tile sizes for better cache utilization
        int tileHeight = 64;
        int tileWidth = 128;

        ProcessTiled(srcPtr, dstPtr, stride, width, height, radius,
                     tileWidth, tileHeight, kernelData, Process24bppPixels);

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

        // Pre-compute kernel with byte offsets
        var kernelData = PrecomputeKernelData(kernel, radius, stride, 4);

        byte* srcPtr = (byte*)srcData.Scan0;
        byte* dstPtr = (byte*)dstData.Scan0;

        // Smaller tiles for 32bpp due to more data per pixel
        int tileHeight = 48;
        int tileWidth = 96;

        if (hasAlpha) {
            ProcessTiled(srcPtr, dstPtr, stride, width, height, radius,
                        tileWidth, tileHeight, kernelData, Process32bppPixelsWithAlpha);
        }
        else {
            ProcessTiled(srcPtr, dstPtr, stride, width, height, radius,
                        tileWidth, tileHeight, kernelData, Process32bppPixels);
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (float weight, int offset)[] PrecomputeKernelData(float[,] kernel, int radius, int stride, int bytesPerPixel) {
        int kernelSize = kernel.GetLength(0);
        var kernelData = new (float weight, int offset)[kernelSize * kernelSize];
        int idx = 0;

        for (int ky = -radius; ky <= radius; ky++) {
            int yOffset = ky * stride;
            for (int kx = -radius; kx <= radius; kx++) {
                kernelData[idx++] = (
                    kernel[ky + radius, kx + radius],
                    yOffset + kx * bytesPerPixel
                );
            }
        }

        return kernelData;
    }

    private unsafe void ProcessTiled(
        byte* srcPtr, byte* dstPtr, int stride, int width, int height, int radius,
        int tileWidth, int tileHeight, (float weight, int offset)[] kernelData,
        ProcessPixelsDelegate processPixels) {

        int effectiveHeight = height - 2 * radius;
        int effectiveWidth = width - 2 * radius;
        int numTilesY = (effectiveHeight + tileHeight - 1) / tileHeight;
        int numTilesX = (effectiveWidth + tileWidth - 1) / tileWidth;
        int totalTiles = numTilesY * numTilesX;

        ParallelOptions options = new ParallelOptions {
            MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, totalTiles)
        };

        Parallel.For(0, totalTiles, options, tileIdx => {
            int tileY = tileIdx / numTilesX;
            int tileX = tileIdx % numTilesX;

            int startY = radius + tileY * tileHeight;
            int endY = Math.Min(startY + tileHeight, height - radius);
            int startX = radius + tileX * tileWidth;
            int endX = Math.Min(startX + tileWidth, width - radius);

            processPixels(srcPtr, dstPtr, stride, startX, endX, startY, endY, kernelData);
        });
    }

    private unsafe delegate void ProcessPixelsDelegate(
        byte* srcPtr, byte* dstPtr, int stride,
        int startX, int endX, int startY, int endY,
        (float weight, int offset)[] kernelData);

    private unsafe void Process24bppPixels(
        byte* srcPtr, byte* dstPtr, int stride,
        int startX, int endX, int startY, int endY,
        (float weight, int offset)[] kernelData) {

        int kernelLength = kernelData.Length;

        int startOffset = startY * stride;

        byte* srcRow = srcPtr + startOffset;
        byte* dstRow = dstPtr + startOffset;

        for (int y = startY; y < endY; y++) {

            // Process 4 pixels at once for better ILP
            int x = startX;
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                Process4Pixels24bpp(srcRow, dstRow, x, kernelData, kernelLength);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel24bpp(srcRow, dstRow, x, kernelData, kernelLength);
            }

            srcRow += stride;
            dstRow += stride;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void Process4Pixels24bpp(
        byte* srcRow, byte* dstRow, int x,
        (float weight, int offset)[] kernelData, int kernelLength) {

        int x0 = x * 3, x1 = x0 + 3, x2 = x1 + 3, x3 = x2 + 3;

        // Initialize accumulators - using float for precision
        float b0 = 0f, g0 = 0f, r0 = 0f;
        float b1 = 0f, g1 = 0f, r1 = 0f;
        float b2 = 0f, g2 = 0f, r2 = 0f;
        float b3 = 0f, g3 = 0f, r3 = 0f;

        // Unroll kernel application
        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = kernelData[k];

            byte* p0 = srcRow + x0 + offset;
            byte* p1 = srcRow + x1 + offset;
            byte* p2 = srcRow + x2 + offset;
            byte* p3 = srcRow + x3 + offset;

            // Accumulate weighted values
            b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
            b1 += p1[0] * weight; g1 += p1[1] * weight; r1 += p1[2] * weight;
            b2 += p2[0] * weight; g2 += p2[1] * weight; r2 += p2[2] * weight;
            b3 += p3[0] * weight; g3 += p3[1] * weight; r3 += p3[2] * weight;
        }

        // Write clamped results
        dstRow[x0] = ClampToByte(b0);
        dstRow[x0 + 1] = ClampToByte(g0);
        dstRow[x0 + 2] = ClampToByte(r0);

        dstRow[x1] = ClampToByte(b1);
        dstRow[x1 + 1] = ClampToByte(g1);
        dstRow[x1 + 2] = ClampToByte(r1);

        dstRow[x2] = ClampToByte(b2);
        dstRow[x2 + 1] = ClampToByte(g2);
        dstRow[x2 + 2] = ClampToByte(r2);

        dstRow[x3] = ClampToByte(b3);
        dstRow[x3 + 1] = ClampToByte(g3);
        dstRow[x3 + 2] = ClampToByte(r3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel24bpp(
        byte* srcRow, byte* dstRow, int x,
        (float weight, int offset)[] kernelData, int kernelLength) {

        int x3 = x * 3;
        float b = 0f, g = 0f, r = 0f;

        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = kernelData[k];
            byte* p = srcRow + x3 + offset;
            b += p[0] * weight;
            g += p[1] * weight;
            r += p[2] * weight;
        }

        dstRow[x3] = ClampToByte(b);
        dstRow[x3 + 1] = ClampToByte(g);
        dstRow[x3 + 2] = ClampToByte(r);
    }

    private unsafe void Process32bppPixels(
        byte* srcPtr, byte* dstPtr, int stride,
        int startX, int endX, int startY, int endY,
        (float weight, int offset)[] kernelData) {

        int kernelLength = kernelData.Length;

        int startOffset = startY * stride;

        byte* srcRow = srcPtr + startOffset;
        byte* dstRow = dstPtr + startOffset;

        for (int y = startY; y < endY; y++) {

            // Process 4 pixels at once
            int x = startX;
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                Process4Pixels32bpp(srcRow, dstRow, x, kernelData, kernelLength, false);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel32bpp(srcRow, dstRow, x, kernelData, kernelLength, false);
            }
            srcRow += stride;
            dstRow += stride;
        }
    }

    private unsafe void Process32bppPixelsWithAlpha(
        byte* srcPtr, byte* dstPtr, int stride,
        int startX, int endX, int startY, int endY,
        (float weight, int offset)[] kernelData) {

        int kernelLength = kernelData.Length;

        int startOffset = startY * stride;

        byte* srcRow = srcPtr + startOffset;
        byte* dstRow = dstPtr + startOffset;

        for (int y = startY; y < endY; y++) {
            // Process 4 pixels at once
            int x = startX;
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                Process4Pixels32bpp(srcRow, dstRow, x, kernelData, kernelLength, true);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessSinglePixel32bpp(srcRow, dstRow, x, kernelData, kernelLength, true);
            }
            srcRow += stride;
            dstRow += stride;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void Process4Pixels32bpp(
        byte* srcRow, byte* dstRow, int x,
        (float weight, int offset)[] kernelData, int kernelLength, bool hasAlpha) {

        // Use bit shift for faster multiplication
        int x0 = x << 2, x1 = x0 + 4, x2 = x1 + 4, x3 = x2 + 4;

        float b0 = 0f, g0 = 0f, r0 = 0f;
        float b1 = 0f, g1 = 0f, r1 = 0f;
        float b2 = 0f, g2 = 0f, r2 = 0f;
        float b3 = 0f, g3 = 0f, r3 = 0f;

        // Preserve alpha if needed
        byte a0 = hasAlpha ? srcRow[x0 + 3] : (byte)255;
        byte a1 = hasAlpha ? srcRow[x1 + 3] : (byte)255;
        byte a2 = hasAlpha ? srcRow[x2 + 3] : (byte)255;
        byte a3 = hasAlpha ? srcRow[x3 + 3] : (byte)255;

        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = kernelData[k];

            byte* p0 = srcRow + x0 + offset;
            byte* p1 = srcRow + x1 + offset;
            byte* p2 = srcRow + x2 + offset;
            byte* p3 = srcRow + x3 + offset;

            b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
            b1 += p1[0] * weight; g1 += p1[1] * weight; r1 += p1[2] * weight;
            b2 += p2[0] * weight; g2 += p2[1] * weight; r2 += p2[2] * weight;
            b3 += p3[0] * weight; g3 += p3[1] * weight; r3 += p3[2] * weight;
        }

        // Write as 32-bit values for better performance
        uint* dst32 = (uint*)(dstRow + x0);
        dst32[0] = PackPixel32(ClampToByte(b0), ClampToByte(g0), ClampToByte(r0), a0);
        dst32[1] = PackPixel32(ClampToByte(b1), ClampToByte(g1), ClampToByte(r1), a1);
        dst32[2] = PackPixel32(ClampToByte(b2), ClampToByte(g2), ClampToByte(r2), a2);
        dst32[3] = PackPixel32(ClampToByte(b3), ClampToByte(g3), ClampToByte(r3), a3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel32bpp(
        byte* srcRow, byte* dstRow, int x,
        (float weight, int offset)[] kernelData, int kernelLength, bool hasAlpha) {

        int x4 = x << 2;
        float b = 0f, g = 0f, r = 0f;
        byte a = hasAlpha ? srcRow[x4 + 3] : (byte)255;

        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = kernelData[k];
            byte* p = srcRow + x4 + offset;
            b += p[0] * weight;
            g += p[1] * weight;
            r += p[2] * weight;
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