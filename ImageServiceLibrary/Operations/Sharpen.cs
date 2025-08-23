using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Utils;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace ImageServiceLibrary.Operations;
public sealed class Sharpen : NonLinearOperation {
    private int KernelSize { get; init; }
    private int MiddleFactor { get; init; }

    public override OperationType Type => OperationType.SHARPEN;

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

        // Pack kernel into stackalloc as (weight, offset) pairs to avoid array indirections
        unsafe {
            int* kernelPack = stackalloc int[kernelLength * 2];
            int idx = 0;
            for (int ky = -radius; ky <= radius; ky++) {
                for (int kx = -radius; kx <= radius; kx++) {
                    kernelPack[idx * 2] = kernel[ky + radius, kx + radius];
                    kernelPack[idx * 2 + 1] = ky * stride + kx * 3;
                    idx++;
                }
            }

            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            // Tuned tile sizes (empirical): balance good L2 usage and thread overhead.
            int tileHeight = 32;
            int tileWidth = 128;

            int effectiveHeight = height - 2 * radius;
            int effectiveWidth = width - 2 * radius;
            if (effectiveHeight <= 0 || effectiveWidth <= 0) {
                // small image: fallback to simple copy to avoid weird behavior
                for (int y = 0; y < height; y++) {
                    Buffer.MemoryCopy(srcPtr + y * stride, dstPtr + y * stride, stride, stride);
                }
                source.UnlockBits(srcData);
                result.UnlockBits(dstData);
                return result;
            }

            int numTilesY = (effectiveHeight + tileHeight - 1) / tileHeight;
            int numTilesX = (effectiveWidth + tileWidth - 1) / tileWidth;
            int totalTiles = numTilesY * numTilesX;

            // Limit degree of parallelism so we don't thrash small machines
            int logicalProcs = Environment.ProcessorCount;
            int optimalParallelism = Math.Max(1, Math.Min(logicalProcs, totalTiles / 2));
            var po = new ParallelOptions { MaxDegreeOfParallelism = optimalParallelism };

            Parallel.For(0, totalTiles, po, tileIdx => {
                int tileY = tileIdx / numTilesX;
                int tileX = tileIdx % numTilesX;

                int startY = radius + tileY * tileHeight;
                int endY = Math.Min(startY + tileHeight, height - radius);
                int startX = radius + tileX * tileWidth;
                int endX = Math.Min(startX + tileWidth, width - radius);

                // Process tile rows
                for (int y = startY; y < endY; y++) {
                    byte* dstRow = dstPtr + y * stride;
                    byte* srcRow = srcPtr + y * stride;

                    // Process 4 pixels at a time (unrolled) for better ILP
                    int x = startX;
                    int endX4 = endX - 3;
                    for (; x < endX4; x += 4) {
                        int x0 = x * 3;
                        int x1 = x0 + 3;
                        int x2 = x1 + 3;
                        int x3 = x2 + 3;

                        // accumulators
                        int b0 = 0, g0 = 0, r0 = 0;
                        int b1 = 0, g1 = 0, r1 = 0;
                        int b2 = 0, g2 = 0, r2 = 0;
                        int b3 = 0, g3 = 0, r3 = 0;

                        // iterate kernel (packed)
                        for (int k = 0, kp = 0; k < kernelLength; k++, kp += 2) {
                            int weight = kernelPack[kp];
                            int offset = kernelPack[kp + 1];

                            byte* p0 = srcRow + x0 + offset;
                            b0 += p0[0] * weight;
                            g0 += p0[1] * weight;
                            r0 += p0[2] * weight;

                            byte* p1 = srcRow + x1 + offset;
                            b1 += p1[0] * weight;
                            g1 += p1[1] * weight;
                            r1 += p1[2] * weight;

                            byte* p2 = srcRow + x2 + offset;
                            b2 += p2[0] * weight;
                            g2 += p2[1] * weight;
                            r2 += p2[2] * weight;

                            byte* p3 = srcRow + x3 + offset;
                            b3 += p3[0] * weight;
                            g3 += p3[1] * weight;
                            r3 += p3[2] * weight;
                        }

                        // clamp and write out (branch-light clamp)
                        dstRow[x0]     = (byte)ClampFast(b0);
                        dstRow[x0 + 1] = (byte)ClampFast(g0);
                        dstRow[x0 + 2] = (byte)ClampFast(r0);

                        dstRow[x1]     = (byte)ClampFast(b1);
                        dstRow[x1 + 1] = (byte)ClampFast(g1);
                        dstRow[x1 + 2] = (byte)ClampFast(r1);

                        dstRow[x2]     = (byte)ClampFast(b2);
                        dstRow[x2 + 1] = (byte)ClampFast(g2);
                        dstRow[x2 + 2] = (byte)ClampFast(r2);

                        dstRow[x3]     = (byte)ClampFast(b3);
                        dstRow[x3 + 1] = (byte)ClampFast(g3);
                        dstRow[x3 + 2] = (byte)ClampFast(r3);
                    }

                    // tail pixels
                    for (; x < endX; x++) {
                        int x3i = x * 3;
                        int blue = 0, green = 0, red = 0;

                        for (int k = 0, kp = 0; k < kernelLength; k++, kp += 2) {
                            int weight = kernelPack[kp];
                            int offset = kernelPack[kp + 1];
                            byte* p = srcRow + x3i + offset;
                            blue  += p[0] * weight;
                            green += p[1] * weight;
                            red   += p[2] * weight;
                        }

                        dstRow[x3i]     = (byte)ClampFast(blue);
                        dstRow[x3i + 1] = (byte)ClampFast(green);
                        dstRow[x3i + 2] = (byte)ClampFast(red);
                    }
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    // Inline clamp used above
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampFast(int value) {
        if ((uint)value <= 255) return value;
        return value < 0 ? 0 : 255;
    }

}