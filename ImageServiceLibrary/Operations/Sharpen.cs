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
        // Handle most common formats efficiently
        return source.PixelFormat switch {
            PixelFormat.Format24bppRgb => ApplyOptimized(source, 3, false),
            PixelFormat.Format32bppArgb => ApplyOptimized(source, 4, true),
            PixelFormat.Format32bppRgb => ApplyOptimized(source, 4, false),
            PixelFormat.Format32bppPArgb => ApplyOptimized(source, 4, true),
            _ => throw new NotSupportedException($"Pixel format {source.PixelFormat} not supported")
        };
    }

    private unsafe Bitmap ApplyOptimized(Bitmap source, int bytesPerPixel, bool hasAlpha) {
        Bitmap result = new Bitmap(source.Width, source.Height, source.PixelFormat);
        int kernelSize = Settings.SharpenKernelSize;
        int[,] kernel = ImageFilterUtils.CreateSharpenKernel(kernelSize, Settings.SharpenMiddleFactor);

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
        int kernelLength = kernelSize * kernelSize;

        // Pre-compute kernel with byte offsets for the specific format
        var kernelData = new (int weight, int offset)[kernelLength];
        int idx = 0;
        for (int ky = -radius; ky <= radius; ky++) {
            for (int kx = -radius; kx <= radius; kx++) {
                kernelData[idx] = (kernel[ky + radius, kx + radius],
                                  ky * stride + kx * bytesPerPixel);
                idx++;
            }
        }

        byte* srcPtr = (byte*)srcData.Scan0;
        byte* dstPtr = (byte*)dstData.Scan0;

        // Adaptive tile sizes based on cache and format
        int tileHeight = bytesPerPixel == 3 ? 64 : 48; // Smaller tiles for 32bpp due to more data
        int tileWidth = bytesPerPixel == 3 ? 128 : 96;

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

            // Process based on format
            if (bytesPerPixel == 3) {
                ProcessTile24bpp(srcPtr, dstPtr, stride, startX, endX, startY, endY,
                                kernelData, kernelLength);
            }
            else {
                ProcessTile32bpp(srcPtr, dstPtr, stride, startX, endX, startY, endY,
                                kernelData, kernelLength, hasAlpha);
            }
        });

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessTile24bpp(byte* srcPtr, byte* dstPtr, int stride,
        int startX, int endX, int startY, int endY,
        (int weight, int offset)[] kernelData, int kernelLength) {

        for (int y = startY; y < endY; y++) {
            byte* srcRow = srcPtr + y * stride;
            byte* dstRow = dstPtr + y * stride;

            int x = startX;
            // Process 4 pixels at once for 24bpp (12 bytes)
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                // Unrolled processing of 4 pixels
                int x0 = x * 3, x1 = x0 + 3, x2 = x1 + 3, x3 = x2 + 3;

                // Use 16 accumulators for better ILP (Instruction Level Parallelism)
                int b0 = 0, g0 = 0, r0 = 0;
                int b1 = 0, g1 = 0, r1 = 0;
                int b2 = 0, g2 = 0, r2 = 0;
                int b3 = 0, g3 = 0, r3 = 0;

                // Apply kernel with prefetching hints
                for (int k = 0; k < kernelLength; k++) {
                    var (weight, offset) = kernelData[k];

                    // Prefetch next iteration data
                    if (k < kernelLength - 1) {
                        byte* pixel = srcRow + x0 + kernelData[k].offset;
                    }

                    byte* p0 = srcRow + x0 + offset;
                    byte* p1 = srcRow + x1 + offset;
                    byte* p2 = srcRow + x2 + offset;
                    byte* p3 = srcRow + x3 + offset;

                    // Process all 4 pixels
                    b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
                    b1 += p1[0] * weight; g1 += p1[1] * weight; r1 += p1[2] * weight;
                    b2 += p2[0] * weight; g2 += p2[1] * weight; r2 += p2[2] * weight;
                    b3 += p3[0] * weight; g3 += p3[1] * weight; r3 += p3[2] * weight;
                }

                // Write results with optimized clamping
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

            // Handle remaining pixels
            for (; x < endX; x++) {
                int x3 = x * 3;
                int b = 0, g = 0, r = 0;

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
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessTile32bpp(byte* srcPtr, byte* dstPtr, int stride,
        int startX, int endX, int startY, int endY,
        (int weight, int offset)[] kernelData, int kernelLength, bool hasAlpha) {

        for (int y = startY; y < endY; y++) {
            byte* srcRow = srcPtr + y * stride;
            byte* dstRow = dstPtr + y * stride;

            int x = startX;
            // Process 4 pixels at once for 32bpp (16 bytes) - better alignment
            int endX4 = endX - 3;

            for (; x < endX4; x += 4) {
                // For 32bpp, we can use shift for multiplication (x << 2 == x * 4)
                int x0 = x << 2, x1 = x0 + 4, x2 = x1 + 4, x3 = x2 + 4;

                int b0 = 0, g0 = 0, r0 = 0, a0 = 0;
                int b1 = 0, g1 = 0, r1 = 0, a1 = 0;
                int b2 = 0, g2 = 0, r2 = 0, a2 = 0;
                int b3 = 0, g3 = 0, r3 = 0, a3 = 0;

                if (hasAlpha) {
                    // Preserve original alpha values
                    a0 = srcRow[x0 + 3];
                    a1 = srcRow[x1 + 3];
                    a2 = srcRow[x2 + 3];
                    a3 = srcRow[x3 + 3];
                }

                for (int k = 0; k < kernelLength; k++) {
                    var (weight, offset) = kernelData[k];

                    // Use uint32 reads for better performance on 32bpp
                    byte* p0 = srcRow + x0 + offset;
                    byte* p1 = srcRow + x1 + offset;
                    byte* p2 = srcRow + x2 + offset;
                    byte* p3 = srcRow + x3 + offset;

                    // Process RGB channels only
                    b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
                    b1 += p1[0] * weight; g1 += p1[1] * weight; r1 += p1[2] * weight;
                    b2 += p2[0] * weight; g2 += p2[1] * weight; r2 += p2[2] * weight;
                    b3 += p3[0] * weight; g3 += p3[1] * weight; r3 += p3[2] * weight;
                }

                // Write as 32-bit values for better performance
                uint* dst32 = (uint*)(dstRow + x0);
                dst32[0] = PackPixel32(ClampToByte(b0), ClampToByte(g0), ClampToByte(r0),
                                       hasAlpha ? (byte)a0 : (byte)255);
                dst32[1] = PackPixel32(ClampToByte(b1), ClampToByte(g1), ClampToByte(r1),
                                       hasAlpha ? (byte)a1 : (byte)255);
                dst32[2] = PackPixel32(ClampToByte(b2), ClampToByte(g2), ClampToByte(r2),
                                       hasAlpha ? (byte)a2 : (byte)255);
                dst32[3] = PackPixel32(ClampToByte(b3), ClampToByte(g3), ClampToByte(r3),
                                       hasAlpha ? (byte)a3 : (byte)255);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                int x4 = x << 2;
                int b = 0, g = 0, r = 0;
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
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte ClampToByte(int value) {
        // Branchless clamping - most efficient for typical ranges
        return (byte)((value | ((255 - value) >> 31)) & ~(value >> 31));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint PackPixel32(byte b, byte g, byte r, byte a) {
        // Pack BGRA components into uint32 
        return (uint)(b | (g << 8) | (r << 16) | (a << 24));
    }
}