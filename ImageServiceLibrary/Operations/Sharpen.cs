using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Utils;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace ImageServiceLibrary.Operations;
public sealed class Sharpen : NonLinearOperation {
    private int KernelSize { get; init; }
    private int MiddleFactor { get; init; }

    public override FilterType Type => FilterType.SHARPEN;

    public Sharpen(Bitmap currImg, int kernelSize, int middleFactor) : base(currImg) {
        KernelSize = kernelSize;
        MiddleFactor = middleFactor;
    }

    protected override Bitmap ApplyInternal(Bitmap source) {
        Bitmap result = new Bitmap(source.Width, source.Height);
        int[,] kernel = ImageFilterUtils.CreateSharpenKernel(KernelSize, MiddleFactor);

        BitmapData srcData = source.LockBits(
            new Rectangle(0, 0, source.Width, source.Height),
            ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        BitmapData dstData = result.LockBits(
            new Rectangle(0, 0, result.Width, result.Height),
            ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        int stride = srcData.Stride;
        int width = source.Width;
        int height = source.Height;
        int radius = KernelSize / 2;
        int kernelLength = KernelSize * KernelSize;

        // Pre-compute kernel data with better memory layout
        var kernelData = new (int weight, int offset)[kernelLength];
        int idx = 0;
        for (int ky = -radius; ky <= radius; ky++) {
            for (int kx = -radius; kx <= radius; kx++) {
                kernelData[idx] = (kernel[ky + radius, kx + radius], ky * stride + kx * 3);
                idx++;
            }
        }

        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            // Optimized tile sizes based on i7-8550U cache hierarchy
            // L1: 32KB data cache per core
            // L2: 256KB per core  
            // L3: 8MB shared
            int tileHeight = 64;  // Increased slightly for better L2 utilization
            int tileWidth = 128;   // Better balance for cache lines

            int effectiveHeight = height - 2 * radius;
            int effectiveWidth = width - 2 * radius;
            int numTilesY = (effectiveHeight + tileHeight - 1) / tileHeight;
            int numTilesX = (effectiveWidth + tileWidth - 1) / tileWidth;

            // Dynamic parallelism based on workload
            int totalTiles = numTilesY * numTilesX;
            int optimalParallelism = Math.Min(6, Math.Max(2, totalTiles / 4));

            ParallelOptions options = new ParallelOptions {
                MaxDegreeOfParallelism = optimalParallelism
            };

            Parallel.For(0, totalTiles, options, tileIdx => {
                int tileY = tileIdx / numTilesX;
                int tileX = tileIdx % numTilesX;

                int startY = radius + tileY * tileHeight;
                int endY = Math.Min(startY + tileHeight, height - radius);
                int startX = radius + tileX * tileWidth;
                int endX = Math.Min(startX + tileWidth, width - radius);

                // Process tile with SIMD-friendly approach
                for (int y = startY; y < endY; y++) {
                    int prtIncrement = y * stride;
                    byte* dstRow = dstPtr + prtIncrement;
                    byte* srcRow = srcPtr + prtIncrement;

                    // Process 4 pixels at once for better throughput
                    int x = startX;
                    int endX4 = endX - 3;

                    // Main vectorized loop - process 4 pixels
                    for (; x < endX4; x += 4) {
                        // Unroll pixel processing for better pipeline utilization
                        ProcessPixelQuad(srcRow, dstRow, x, kernelData, kernelLength);
                    }

                    // Handle remaining pixels with optimized single-pixel processing
                    for (; x < endX; x++) {
                        ProcessSinglePixelOptimized(srcRow, dstRow, x, kernelData, kernelLength);
                    }
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelQuad(byte* srcRow, byte* dstRow, int startX,
        (int weight, int offset)[] kernelData, int kernelLength) {
        // Process 4 pixels with manual loop unrolling for better ILP
        int x0 = startX * 3, x1 = x0 + 3, x2 = x1 + 3, x3 = x2 + 3;

        // Accumulators for all 4 pixels
        int r0 = 0, g0 = 0, b0 = 0;
        int r1 = 0, g1 = 0, b1 = 0;
        int r2 = 0, g2 = 0, b2 = 0;
        int r3 = 0, g3 = 0, b3 = 0;

        // Apply kernel with better memory access pattern
        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = kernelData[k];

            // Pixel 0
            byte* p0 = srcRow + x0 + offset;
            b0 += p0[0] * weight;
            g0 += p0[1] * weight;
            r0 += p0[2] * weight;

            // Pixel 1
            byte* p1 = srcRow + x1 + offset;
            b1 += p1[0] * weight;
            g1 += p1[1] * weight;
            r1 += p1[2] * weight;

            // Pixel 2
            byte* p2 = srcRow + x2 + offset;
            b2 += p2[0] * weight;
            g2 += p2[1] * weight;
            r2 += p2[2] * weight;

            // Pixel 3
            byte* p3 = srcRow + x3 + offset;
            b3 += p3[0] * weight;
            g3 += p3[1] * weight;
            r3 += p3[2] * weight;
        }

        // Optimized clamping using bit manipulation
        // Clamp to [0, 255] range efficiently
        dstRow[x0] = (byte)ClampFast(b0);
        dstRow[x0 + 1] = (byte)ClampFast(g0);
        dstRow[x0 + 2] = (byte)ClampFast(r0);

        dstRow[x1] = (byte)ClampFast(b1);
        dstRow[x1 + 1] = (byte)ClampFast(g1);
        dstRow[x1 + 2] = (byte)ClampFast(r1);

        dstRow[x2] = (byte)ClampFast(b2);
        dstRow[x2 + 1] = (byte)ClampFast(g2);
        dstRow[x2 + 2] = (byte)ClampFast(r2);

        dstRow[x3] = (byte)ClampFast(b3);
        dstRow[x3 + 1] = (byte)ClampFast(g3);
        dstRow[x3 + 2] = (byte)ClampFast(r3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixelOptimized(byte* srcRow, byte* dstRow, int x,
        (int weight, int offset)[] kernelData, int kernelLength) {
        int x3 = x * 3;
        int blue = 0, green = 0, red = 0;

        // Optimized kernel application
        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = kernelData[k];
            byte* pixel = srcRow + x3 + offset;

            blue += pixel[0] * weight;
            green += pixel[1] * weight;
            red += pixel[2] * weight;
        }

        dstRow[x3] = (byte)ClampFast(blue);
        dstRow[x3 + 1] = (byte)ClampFast(green);
        dstRow[x3 + 2] = (byte)ClampFast(red);
    }

    // Improved clamping function
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampFast(int value) {
        // Branchless clamping - faster than your current bitwise approach
        // for typical image processing ranges
        if ((uint)value <= 255) return value;
        return value < 0 ? 0 : 255;
    }

    // Alternative ultra-fast clamp for extreme performance (if values are known to be close to range)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampUltraFast(int value) {
        // Your original bitwise approach - good for extreme values
        value &= ~(value >> 31);  // Set to 0 if negative
        return value | ((255 - value) >> 31);  // Set to 255 if > 255
    }
}