using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Utils;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace ImageServiceLibrary.Operations;

public sealed class Sharpen : NonLinearOperation {
    public override FilterType Type => FilterType.SHARPEN;

    // Cache-line size for optimal memory access
    private const int CacheLineSize = 64;

    public Sharpen(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }

    protected override Bitmap ApplyInternal(Bitmap source) {
        var (workingBitmap, needsDisposal) = source.EnsureSupportedFormat();

        try {
            return workingBitmap.PixelFormat switch {
                PixelFormat.Format24bppRgb => ApplyOptimized24bpp(workingBitmap),
                PixelFormat.Format32bppArgb or PixelFormat.Format32bppPArgb => ApplyOptimized32bpp(workingBitmap, true),
                PixelFormat.Format32bppRgb => ApplyOptimized32bpp(workingBitmap, false),
                _ => throw new InvalidOperationException("Unexpected pixel format after conversion")
            };
        }
        finally {
            if (needsDisposal) {
                workingBitmap.Dispose();
            }
        }
    }

    private unsafe Bitmap ApplyOptimized24bpp(Bitmap source) {
        Bitmap result = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb);
        int kernelSize = Settings.SharpenKernelSize;
        float[,] kernel2D = ImageFilterUtils.CreateSharpenKernel(kernelSize, Settings.SharpenKernelShape,
                                                            Settings.SharpenIntensity, Settings.SharpenNormalize,
                                                            Settings.SharpenChebyshevOrder);

        // Convert 2D kernel to 1D for better cache access
        float[] kernel = Flatten2DKernel(kernel2D);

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

        // Pre-compute kernel offsets for interior pixels (no bounds checking needed)
        var interiorOffsets = PrecomputeInteriorOffsets(kernel, kernelSize, radius, stride, 3);

        // Split processing: interior (fast path) and edges (slow path)
        ProcessInterior24bpp(srcPtr, dstPtr, stride, width, height, radius, interiorOffsets);
        ProcessEdges24bpp(srcPtr, dstPtr, stride, width, height, radius, kernel, kernelSize);

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    private unsafe Bitmap ApplyOptimized32bpp(Bitmap source, bool hasAlpha) {
        Bitmap result = new Bitmap(source.Width, source.Height, source.PixelFormat);
        int kernelSize = Settings.SharpenKernelSize;
        float[,] kernel2D = ImageFilterUtils.CreateSharpenKernel(kernelSize, Settings.SharpenKernelShape,
                                                            Settings.SharpenIntensity, Settings.SharpenNormalize,
                                                            Settings.SharpenChebyshevOrder);

        float[] kernel = Flatten2DKernel(kernel2D);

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

        var interiorOffsets = PrecomputeInteriorOffsets(kernel, kernelSize, radius, stride, 4);

        if (hasAlpha) {
            ProcessInterior32bppWithAlpha(srcPtr, dstPtr, stride, width, height, radius, interiorOffsets);
            ProcessEdges32bppWithAlpha(srcPtr, dstPtr, stride, width, height, radius, kernel, kernelSize);
        }
        else {
            ProcessInterior32bpp(srcPtr, dstPtr, stride, width, height, radius, interiorOffsets);
            ProcessEdges32bpp(srcPtr, dstPtr, stride, width, height, radius, kernel, kernelSize);
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float[] Flatten2DKernel(float[,] kernel2D) {
        int size = kernel2D.GetLength(0);
        float[] kernel = new float[size * size];

        // Flatten in row-major order for better cache locality
        int idx = 0;
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                kernel[idx++] = kernel2D[y, x];
            }
        }
        return kernel;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private (float weight, int offset)[] PrecomputeInteriorOffsets(float[] kernel, int kernelSize, int radius, int stride, int bytesPerPixel) {
        var offsets = new (float weight, int offset)[kernel.Length];
        int idx = 0;

        for (int ky = -radius; ky <= radius; ky++) {
            int rowOffset = ky * stride;
            for (int kx = -radius; kx <= radius; kx++) {
                offsets[idx] = (kernel[idx], rowOffset + kx * bytesPerPixel);
                idx++;
            }
        }
        return offsets;
    }

    #region 24bpp Processing

    private unsafe void ProcessInterior24bpp(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                            int radius, (float weight, int offset)[] offsets) {
        int startY = radius;
        int endY = height - radius;
        int startX = radius;
        int endX = width - radius;

        // Calculate optimal tile size based on L2 cache
        // Typical L2 cache is 256KB-1MB, we want tiles that fit comfortably
        int pixelsPerCacheLine = CacheLineSize / 3; // 3 bytes per pixel
        int optimalTileWidth = Math.Min(128, endX - startX); // Keep tiles cache-friendly
        int optimalTileHeight = Math.Min(64, endY - startY);

        int numTilesX = (endX - startX + optimalTileWidth - 1) / optimalTileWidth;
        int numTilesY = (endY - startY + optimalTileHeight - 1) / optimalTileHeight;

        Parallel.For(0, numTilesY * numTilesX, new ParallelOptions {
            MaxDegreeOfParallelism = Environment.ProcessorCount
        }, tileIdx => {
            int tileY = tileIdx / numTilesX;
            int tileX = tileIdx % numTilesX;

            int localStartY = startY + tileY * optimalTileHeight;
            int localEndY = Math.Min(localStartY + optimalTileHeight, endY);
            int localStartX = startX + tileX * optimalTileWidth;
            int localEndX = Math.Min(localStartX + optimalTileWidth, endX);

            ProcessInteriorTile24bpp(srcPtr, dstPtr, stride, localStartX, localEndX,
                                    localStartY, localEndY, offsets);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInteriorTile24bpp(byte* srcPtr, byte* dstPtr, int stride,
                                                int startX, int endX, int startY, int endY,
                                                (float weight, int offset)[] offsets) {
        int kernelLength = offsets.Length;

        // Process row by row for better cache locality
        for (int y = startY; y < endY; y++) {
            byte* srcRow = srcPtr + y * stride;
            byte* dstRow = dstPtr + y * stride;

            int x = startX;

            // SIMD path for modern CPUs (process 8 pixels at once)
            if (Avx2.IsSupported && endX - startX >= 8) {
                int simdEnd = endX - 7;
                for (; x < simdEnd; x += 8) {
                    ProcessInterior8PixelsSIMD24bpp(srcRow, dstRow, x, offsets, kernelLength);
                }
            }

            // Process 4 pixels at once (better ILP)
            int endX4 = endX - 3;
            for (; x < endX4; x += 4) {
                ProcessInterior4Pixels24bpp(srcRow, dstRow, x, offsets, kernelLength);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessInteriorPixel24bpp(srcRow, dstRow, x, offsets, kernelLength);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInterior8PixelsSIMD24bpp(byte* srcRow, byte* dstRow, int x,
                                                       (float weight, int offset)[] offsets, int kernelLength) {
        // Initialize 8 accumulators for BGR channels
        var sumB0 = Vector256<float>.Zero;
        var sumG0 = Vector256<float>.Zero;
        var sumR0 = Vector256<float>.Zero;

        int baseOffset = x * 3;

        // Apply kernel
        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = offsets[k];
            var weightVec = Vector256.Create(weight);

            // Load 8 pixels worth of data (24 bytes)
            byte* src = srcRow + baseOffset + offset;

            // Manual gather for BGR format (not perfectly aligned for SIMD)
            float[] b = new float[8], g = new float[8], r = new float[8];
            for (int i = 0; i < 8; i++) {
                int idx = i * 3;
                b[i] = src[idx];
                g[i] = src[idx + 1];
                r[i] = src[idx + 2];
            }

            var bVec = Vector256.Create(b[0], b[1], b[2], b[3], b[4], b[5], b[6], b[7]);
            var gVec = Vector256.Create(g[0], g[1], g[2], g[3], g[4], g[5], g[6], g[7]);
            var rVec = Vector256.Create(r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7]);

            sumB0 = Avx.Add(sumB0, Avx.Multiply(bVec, weightVec));
            sumG0 = Avx.Add(sumG0, Avx.Multiply(gVec, weightVec));
            sumR0 = Avx.Add(sumR0, Avx.Multiply(rVec, weightVec));
        }

        // Extract results and write
        Span<float> bResults = stackalloc float[8];
        Span<float> gResults = stackalloc float[8];
        Span<float> rResults = stackalloc float[8];

        sumB0.CopyTo(bResults);
        sumG0.CopyTo(gResults);
        sumR0.CopyTo(rResults);

        byte* dst = dstRow + baseOffset;
        for (int i = 0; i < 8; i++) {
            int idx = i * 3;
            dst[idx] = ClampToByte(bResults[i]);
            dst[idx + 1] = ClampToByte(gResults[i]);
            dst[idx + 2] = ClampToByte(rResults[i]);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInterior4Pixels24bpp(byte* srcRow, byte* dstRow, int x,
                                                   (float weight, int offset)[] offsets, int kernelLength) {
        int x0 = x * 3;

        // Use local variables for better register allocation
        float b0 = 0, g0 = 0, r0 = 0;
        float b1 = 0, g1 = 0, r1 = 0;
        float b2 = 0, g2 = 0, r2 = 0;
        float b3 = 0, g3 = 0, r3 = 0;

        // Unroll the kernel application
        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = offsets[k];
            byte* p0 = srcRow + x0 + offset;

            // Process 4 pixels with single offset calculation
            b0 += p0[0] * weight; g0 += p0[1] * weight; r0 += p0[2] * weight;
            b1 += p0[3] * weight; g1 += p0[4] * weight; r1 += p0[5] * weight;
            b2 += p0[6] * weight; g2 += p0[7] * weight; r2 += p0[8] * weight;
            b3 += p0[9] * weight; g3 += p0[10] * weight; r3 += p0[11] * weight;
        }

        // Write results sequentially for better memory access
        byte* dst = dstRow + x0;
        dst[0] = ClampToByte(b0); dst[1] = ClampToByte(g0); dst[2] = ClampToByte(r0);
        dst[3] = ClampToByte(b1); dst[4] = ClampToByte(g1); dst[5] = ClampToByte(r1);
        dst[6] = ClampToByte(b2); dst[7] = ClampToByte(g2); dst[8] = ClampToByte(r2);
        dst[9] = ClampToByte(b3); dst[10] = ClampToByte(g3); dst[11] = ClampToByte(r3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInteriorPixel24bpp(byte* srcRow, byte* dstRow, int x,
                                                 (float weight, int offset)[] offsets, int kernelLength) {
        int x3 = x * 3;
        float b = 0, g = 0, r = 0;

        // Tight loop with pre-computed offsets
        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = offsets[k];
            byte* p = srcRow + x3 + offset;
            b += p[0] * weight;
            g += p[1] * weight;
            r += p[2] * weight;
        }

        byte* dst = dstRow + x3;
        dst[0] = ClampToByte(b);
        dst[1] = ClampToByte(g);
        dst[2] = ClampToByte(r);
    }

    private unsafe void ProcessEdges24bpp(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                         int radius, float[] kernel, int kernelSize) {
        // Process top edge
        Parallel.For(0, radius, y => {
            ProcessEdgeRow24bpp(srcPtr, dstPtr, stride, width, height, y, 0, width, kernel, kernelSize, radius);
        });

        // Process bottom edge
        Parallel.For(height - radius, height, y => {
            ProcessEdgeRow24bpp(srcPtr, dstPtr, stride, width, height, y, 0, width, kernel, kernelSize, radius);
        });

        // Process left and right edges (excluding corners already processed)
        Parallel.For(radius, height - radius, y => {
            // Left edge
            ProcessEdgeRow24bpp(srcPtr, dstPtr, stride, width, height, y, 0, radius, kernel, kernelSize, radius);
            // Right edge
            ProcessEdgeRow24bpp(srcPtr, dstPtr, stride, width, height, y, width - radius, width, kernel, kernelSize, radius);
        });
    }

    [MethodImpl(MethodImplOptions.NoInlining)] // Don't inline edge cases to keep fast path small
    private unsafe void ProcessEdgeRow24bpp(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                           int y, int startX, int endX, float[] kernel, int kernelSize, int radius) {
        byte* dstRow = dstPtr + y * stride;

        for (int x = startX; x < endX; x++) {
            float b = 0, g = 0, r = 0;
            int kernelIdx = 0;

            for (int ky = -radius; ky <= radius; ky++) {
                int srcY = Math.Max(0, Math.Min(height - 1, y + ky));
                byte* srcRow = srcPtr + srcY * stride;

                for (int kx = -radius; kx <= radius; kx++) {
                    int srcX = Math.Max(0, Math.Min(width - 1, x + kx));
                    float weight = kernel[kernelIdx++];
                    byte* p = srcRow + srcX * 3;

                    b += p[0] * weight;
                    g += p[1] * weight;
                    r += p[2] * weight;
                }
            }

            int dstIdx = x * 3;
            dstRow[dstIdx] = ClampToByte(b);
            dstRow[dstIdx + 1] = ClampToByte(g);
            dstRow[dstIdx + 2] = ClampToByte(r);
        }
    }

    #endregion

    #region 32bpp Processing

    private unsafe void ProcessInterior32bpp(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                            int radius, (float weight, int offset)[] offsets) {
        int startY = radius;
        int endY = height - radius;
        int startX = radius;
        int endX = width - radius;

        // 32bpp = 4 bytes per pixel
        int optimalTileWidth = Math.Min(96, endX - startX);
        int optimalTileHeight = Math.Min(48, endY - startY);

        int numTilesX = (endX - startX + optimalTileWidth - 1) / optimalTileWidth;
        int numTilesY = (endY - startY + optimalTileHeight - 1) / optimalTileHeight;

        Parallel.For(0, numTilesY * numTilesX, new ParallelOptions {
            MaxDegreeOfParallelism = Environment.ProcessorCount
        }, tileIdx => {
            int tileY = tileIdx / numTilesX;
            int tileX = tileIdx % numTilesX;

            int localStartY = startY + tileY * optimalTileHeight;
            int localEndY = Math.Min(localStartY + optimalTileHeight, endY);
            int localStartX = startX + tileX * optimalTileWidth;
            int localEndX = Math.Min(localStartX + optimalTileWidth, endX);

            ProcessInteriorTile32bpp(srcPtr, dstPtr, stride, localStartX, localEndX,
                                    localStartY, localEndY, offsets, false);
        });
    }

    private unsafe void ProcessInterior32bppWithAlpha(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                                     int radius, (float weight, int offset)[] offsets) {
        // Similar to ProcessInterior32bpp but preserves alpha
        int startY = radius;
        int endY = height - radius;
        int startX = radius;
        int endX = width - radius;

        int optimalTileWidth = Math.Min(96, endX - startX);
        int optimalTileHeight = Math.Min(48, endY - startY);

        int numTilesX = (endX - startX + optimalTileWidth - 1) / optimalTileWidth;
        int numTilesY = (endY - startY + optimalTileHeight - 1) / optimalTileHeight;

        Parallel.For(0, numTilesY * numTilesX, tileIdx => {
            int tileY = tileIdx / numTilesX;
            int tileX = tileIdx % numTilesX;

            int localStartY = startY + tileY * optimalTileHeight;
            int localEndY = Math.Min(localStartY + optimalTileHeight, endY);
            int localStartX = startX + tileX * optimalTileWidth;
            int localEndX = Math.Min(localStartX + optimalTileWidth, endX);

            ProcessInteriorTile32bpp(srcPtr, dstPtr, stride, localStartX, localEndX,
                                    localStartY, localEndY, offsets, true);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInteriorTile32bpp(byte* srcPtr, byte* dstPtr, int stride,
                                                int startX, int endX, int startY, int endY,
                                                (float weight, int offset)[] offsets, bool hasAlpha) {
        int kernelLength = offsets.Length;

        for (int y = startY; y < endY; y++) {
            uint* srcRow32 = (uint*)(srcPtr + y * stride);
            uint* dstRow32 = (uint*)(dstPtr + y * stride);

            int x = startX;

            // Process 8 pixels at once for better throughput
            int endX8 = endX - 7;
            for (; x < endX8; x += 8) {
                ProcessInterior8Pixels32bpp(srcRow32, dstRow32, x, offsets, kernelLength, hasAlpha);
            }

            // Process 4 pixels at once
            int endX4 = endX - 3;
            for (; x < endX4; x += 4) {
                ProcessInterior4Pixels32bpp(srcRow32, dstRow32, x, offsets, kernelLength, hasAlpha);
            }

            // Handle remaining pixels
            for (; x < endX; x++) {
                ProcessInteriorPixel32bpp(srcRow32, dstRow32, x, offsets, kernelLength, hasAlpha);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInterior8Pixels32bpp(uint* srcRow32, uint* dstRow32, int x,
                                                   (float weight, int offset)[] offsets, int kernelLength, bool hasAlpha) {
        // Process 8 pixels simultaneously
        float b0 = 0, g0 = 0, r0 = 0, b1 = 0, g1 = 0, r1 = 0;
        float b2 = 0, g2 = 0, r2 = 0, b3 = 0, g3 = 0, r3 = 0;
        float b4 = 0, g4 = 0, r4 = 0, b5 = 0, g5 = 0, r5 = 0;
        float b6 = 0, g6 = 0, r6 = 0, b7 = 0, g7 = 0, r7 = 0;

        // Preserve alpha values if needed
        uint a0 = hasAlpha ? (srcRow32[x] & 0xFF000000) : 0xFF000000;
        uint a1 = hasAlpha ? (srcRow32[x + 1] & 0xFF000000) : 0xFF000000;
        uint a2 = hasAlpha ? (srcRow32[x + 2] & 0xFF000000) : 0xFF000000;
        uint a3 = hasAlpha ? (srcRow32[x + 3] & 0xFF000000) : 0xFF000000;
        uint a4 = hasAlpha ? (srcRow32[x + 4] & 0xFF000000) : 0xFF000000;
        uint a5 = hasAlpha ? (srcRow32[x + 5] & 0xFF000000) : 0xFF000000;
        uint a6 = hasAlpha ? (srcRow32[x + 6] & 0xFF000000) : 0xFF000000;
        uint a7 = hasAlpha ? (srcRow32[x + 7] & 0xFF000000) : 0xFF000000;

        byte* srcRow = (byte*)srcRow32;
        int baseOffset = x << 2;

        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = offsets[k];
            byte* p = srcRow + baseOffset + offset;

            // Unroll for 8 pixels
            b0 += p[0] * weight; g0 += p[1] * weight; r0 += p[2] * weight;
            b1 += p[4] * weight; g1 += p[5] * weight; r1 += p[6] * weight;
            b2 += p[8] * weight; g2 += p[9] * weight; r2 += p[10] * weight;
            b3 += p[12] * weight; g3 += p[13] * weight; r3 += p[14] * weight;
            b4 += p[16] * weight; g4 += p[17] * weight; r4 += p[18] * weight;
            b5 += p[20] * weight; g5 += p[21] * weight; r5 += p[22] * weight;
            b6 += p[24] * weight; g6 += p[25] * weight; r6 += p[26] * weight;
            b7 += p[28] * weight; g7 += p[29] * weight; r7 += p[30] * weight;
        }

        // Pack and write results
        dstRow32[x] = PackPixel32Fast(ClampToByte(b0), ClampToByte(g0), ClampToByte(r0)) | a0;
        dstRow32[x + 1] = PackPixel32Fast(ClampToByte(b1), ClampToByte(g1), ClampToByte(r1)) | a1;
        dstRow32[x + 2] = PackPixel32Fast(ClampToByte(b2), ClampToByte(g2), ClampToByte(r2)) | a2;
        dstRow32[x + 3] = PackPixel32Fast(ClampToByte(b3), ClampToByte(g3), ClampToByte(r3)) | a3;
        dstRow32[x + 4] = PackPixel32Fast(ClampToByte(b4), ClampToByte(g4), ClampToByte(r4)) | a4;
        dstRow32[x + 5] = PackPixel32Fast(ClampToByte(b5), ClampToByte(g5), ClampToByte(r5)) | a5;
        dstRow32[x + 6] = PackPixel32Fast(ClampToByte(b6), ClampToByte(g6), ClampToByte(r6)) | a6;
        dstRow32[x + 7] = PackPixel32Fast(ClampToByte(b7), ClampToByte(g7), ClampToByte(r7)) | a7;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInterior4Pixels32bpp(uint* srcRow32, uint* dstRow32, int x,
                                                   (float weight, int offset)[] offsets, int kernelLength, bool hasAlpha) {
        float b0 = 0, g0 = 0, r0 = 0;
        float b1 = 0, g1 = 0, r1 = 0;
        float b2 = 0, g2 = 0, r2 = 0;
        float b3 = 0, g3 = 0, r3 = 0;

        uint a0 = hasAlpha ? (srcRow32[x] & 0xFF000000) : 0xFF000000;
        uint a1 = hasAlpha ? (srcRow32[x + 1] & 0xFF000000) : 0xFF000000;
        uint a2 = hasAlpha ? (srcRow32[x + 2] & 0xFF000000) : 0xFF000000;
        uint a3 = hasAlpha ? (srcRow32[x + 3] & 0xFF000000) : 0xFF000000;

        byte* srcRow = (byte*)srcRow32;
        int baseOffset = x << 2;

        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = offsets[k];
            byte* p = srcRow + baseOffset + offset;

            b0 += p[0] * weight; g0 += p[1] * weight; r0 += p[2] * weight;
            b1 += p[4] * weight; g1 += p[5] * weight; r1 += p[6] * weight;
            b2 += p[8] * weight; g2 += p[9] * weight; r2 += p[10] * weight;
            b3 += p[12] * weight; g3 += p[13] * weight; r3 += p[14] * weight;
        }

        dstRow32[x] = PackPixel32Fast(ClampToByte(b0), ClampToByte(g0), ClampToByte(r0)) | a0;
        dstRow32[x + 1] = PackPixel32Fast(ClampToByte(b1), ClampToByte(g1), ClampToByte(r1)) | a1;
        dstRow32[x + 2] = PackPixel32Fast(ClampToByte(b2), ClampToByte(g2), ClampToByte(r2)) | a2;
        dstRow32[x + 3] = PackPixel32Fast(ClampToByte(b3), ClampToByte(g3), ClampToByte(r3)) | a3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessInteriorPixel32bpp(uint* srcRow32, uint* dstRow32, int x,
                                                 (float weight, int offset)[] offsets, int kernelLength, bool hasAlpha) {
        float b = 0, g = 0, r = 0;
        uint a = hasAlpha ? (srcRow32[x] & 0xFF000000) : 0xFF000000;

        byte* srcRow = (byte*)srcRow32;
        int baseOffset = x << 2;

        for (int k = 0; k < kernelLength; k++) {
            var (weight, offset) = offsets[k];
            byte* p = srcRow + baseOffset + offset;
            b += p[0] * weight;
            g += p[1] * weight;
            r += p[2] * weight;
        }

        dstRow32[x] = PackPixel32Fast(ClampToByte(b), ClampToByte(g), ClampToByte(r)) | a;
    }

    private unsafe void ProcessEdges32bpp(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                         int radius, float[] kernel, int kernelSize) {
        ProcessEdges32bppInternal(srcPtr, dstPtr, stride, width, height, radius, kernel, kernelSize, false);
    }

    private unsafe void ProcessEdges32bppWithAlpha(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                                  int radius, float[] kernel, int kernelSize) {
        ProcessEdges32bppInternal(srcPtr, dstPtr, stride, width, height, radius, kernel, kernelSize, true);
    }

    private unsafe void ProcessEdges32bppInternal(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                                 int radius, float[] kernel, int kernelSize, bool hasAlpha) {
        // Process edges similar to 24bpp but for 32bpp format
        Parallel.For(0, radius, y => {
            ProcessEdgeRow32bpp(srcPtr, dstPtr, stride, width, height, y, 0, width, kernel, kernelSize, radius, hasAlpha);
        });

        Parallel.For(height - radius, height, y => {
            ProcessEdgeRow32bpp(srcPtr, dstPtr, stride, width, height, y, 0, width, kernel, kernelSize, radius, hasAlpha);
        });

        Parallel.For(radius, height - radius, y => {
            ProcessEdgeRow32bpp(srcPtr, dstPtr, stride, width, height, y, 0, radius, kernel, kernelSize, radius, hasAlpha);
            ProcessEdgeRow32bpp(srcPtr, dstPtr, stride, width, height, y, width - radius, width, kernel, kernelSize, radius, hasAlpha);
        });
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private unsafe void ProcessEdgeRow32bpp(byte* srcPtr, byte* dstPtr, int stride, int width, int height,
                                           int y, int startX, int endX, float[] kernel, int kernelSize, int radius, bool hasAlpha) {
        uint* dstRow32 = (uint*)(dstPtr + y * stride);
        uint* srcRow32 = (uint*)(srcPtr + y * stride);

        for (int x = startX; x < endX; x++) {
            float b = 0, g = 0, r = 0;
            uint a = hasAlpha ? (srcRow32[x] & 0xFF000000) : 0xFF000000;
            int kernelIdx = 0;

            for (int ky = -radius; ky <= radius; ky++) {
                int srcY = Math.Max(0, Math.Min(height - 1, y + ky));
                uint* srcRowTemp = (uint*)(srcPtr + srcY * stride);

                for (int kx = -radius; kx <= radius; kx++) {
                    int srcX = Math.Max(0, Math.Min(width - 1, x + kx));
                    float weight = kernel[kernelIdx++];
                    uint pixel = srcRowTemp[srcX];

                    b += (pixel & 0xFF) * weight;
                    g += ((pixel >> 8) & 0xFF) * weight;
                    r += ((pixel >> 16) & 0xFF) * weight;
                }
            }

            dstRow32[x] = PackPixel32Fast(ClampToByte(b), ClampToByte(g), ClampToByte(r)) | a;
        }
    }

    #endregion

    #region Helper Methods

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte ClampToByte(float value) {
        // Branchless clamping for better performance
        int i = (int)(value + 0.5f);
        return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint PackPixel32Fast(byte b, byte g, byte r) {
        // Pack BGR only (alpha handled separately)
        return (uint)(b | (g << 8) | (r << 16));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint PackPixel32(byte b, byte g, byte r, byte a) {
        return (uint)(b | (g << 8) | (r << 16) | (a << 24));
    }

    #endregion
}