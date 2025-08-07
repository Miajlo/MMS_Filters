using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Utils;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations;
public sealed class Sharpen : NonLinearOperation {
    private int KernelSize { get; init; }
    private int MiddleFactor { get; init; }

    public Sharpen(Bitmap currImg, int kernelSize, int middleFactor) : base(currImg) {
        KernelSize = kernelSize;
        MiddleFactor = middleFactor;
    }

    protected override Bitmap ApplyInternal(Bitmap source) {
        Bitmap result = new Bitmap(source.Width, source.Height);

        int[,] kernel = ImageUtils.CreateSharpenKernel(KernelSize, MiddleFactor);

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

        // Optimized for i7-8550U: smaller cache-friendly kernel arrays
        int kernelLength = KernelSize * KernelSize;
        int[] flatKernel = new int[kernelLength];
        int[] kernelOffsets = new int[kernelLength];

        int idx = 0;
        for (int ky = -radius; ky <= radius; ky++) {
            for (int kx = -radius; kx <= radius; kx++) {
                flatKernel[idx] = kernel[ky + radius, kx + radius];
                kernelOffsets[idx] = ky * stride + kx * 3;
                idx++;
            }
        }

        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            // i7-8550U optimized settings:
            // - 256KB L2 cache, 8MB L3 cache
            // - 4 cores/8 threads but thermal throttling
            // - Prefer smaller tiles, less aggressive parallelization
            int tileHeight = 16;  // Smaller for mobile CPU cache
            int tileWidth = 64;   // Conservative width

            int effectiveHeight = height - 2 * radius;
            int effectiveWidth = width - 2 * radius;

            int numTilesY = (effectiveHeight + tileHeight - 1) / tileHeight;
            int numTilesX = (effectiveWidth + tileWidth - 1) / tileWidth;

            // Limit parallelism to avoid thermal throttling on mobile CPU
            ParallelOptions options = new ParallelOptions {
                MaxDegreeOfParallelism = 6  // Leave 2 threads for system
            };

            Parallel.For(0, numTilesY * numTilesX, options, tileIdx =>
            {
                int tileY = tileIdx / numTilesX;
                int tileX = tileIdx % numTilesX;

                int startY = radius + tileY * tileHeight;
                int endY = Math.Min(startY + tileHeight, height - radius);
                int startX = radius + tileX * tileWidth;
                int endX = Math.Min(startX + tileWidth, width - radius);

                // Process tile with optimized inner loops
                for (int y = startY; y < endY; y++) {
                    byte* dstRow = dstPtr + y * stride;
                    byte* srcBase = srcPtr + y * stride;

                    // Process 2 pixels at once (less aggressive than 4 for mobile CPU)
                    int x = startX;
                    int endXPaired = endX - 1;

                    for (; x < endXPaired; x += 2) {
                        // Pixel 1
                        int blue1 = 0, green1 = 0, red1 = 0;
                        byte* centerPixel1 = srcBase + x * 3;

                        // Pixel 2  
                        int blue2 = 0, green2 = 0, red2 = 0;
                        byte* centerPixel2 = srcBase + (x + 1) * 3;

                        // Process both pixels in same kernel loop for better cache usage
                        for (int k = 0; k < kernelLength; k++) {
                            int kernelVal = flatKernel[k];
                            int offset = kernelOffsets[k];

                            // Pixel 1
                            byte* pixel1 = centerPixel1 + offset;
                            blue1 += pixel1[0] * kernelVal;
                            green1 += pixel1[1] * kernelVal;
                            red1 += pixel1[2] * kernelVal;

                            // Pixel 2
                            byte* pixel2 = centerPixel2 + offset;
                            blue2 += pixel2[0] * kernelVal;
                            green2 += pixel2[1] * kernelVal;
                            red2 += pixel2[2] * kernelVal;
                        }

                        // Ultra-fast bitwise clamp for both pixels
                        blue1 = (blue1 & ~(blue1 >> 31));
                        green1 = (green1 & ~(green1 >> 31));
                        red1 = (red1 & ~(red1 >> 31));

                        blue2 = (blue2 & ~(blue2 >> 31));
                        green2 = (green2 & ~(green2 >> 31));
                        red2 = (red2 & ~(red2 >> 31));

                        // Write both pixels
                        int dstIndex1 = x * 3;
                        int dstIndex2 = (x + 1) * 3;

                        dstRow[dstIndex1] = (byte)(blue1 | ((255 - blue1) >> 31));
                        dstRow[dstIndex1 + 1] = (byte)(green1 | ((255 - green1) >> 31));
                        dstRow[dstIndex1 + 2] = (byte)(red1 | ((255 - red1) >> 31));

                        dstRow[dstIndex2] = (byte)(blue2 | ((255 - blue2) >> 31));
                        dstRow[dstIndex2 + 1] = (byte)(green2 | ((255 - green2) >> 31));
                        dstRow[dstIndex2 + 2] = (byte)(red2 | ((255 - red2) >> 31));
                    }

                    // Handle remaining pixels
                    for (; x < endX; x++) {
                        int blue = 0, green = 0, red = 0;
                        byte* centerPixel = srcBase + x * 3;

                        for (int k = 0; k < kernelLength; k++) {
                            byte* pixel = centerPixel + kernelOffsets[k];
                            int kernelVal = flatKernel[k];
                            blue += pixel[0] * kernelVal;
                            green += pixel[1] * kernelVal;
                            red += pixel[2] * kernelVal;
                        }

                        blue = (blue & ~(blue >> 31));
                        green = (green & ~(green >> 31));
                        red = (red & ~(red >> 31));

                        int dstIndex = x * 3;
                        dstRow[dstIndex] = (byte)(blue | ((255 - blue) >> 31));
                        dstRow[dstIndex + 1] = (byte)(green | ((255 - green) >> 31));
                        dstRow[dstIndex + 2] = (byte)(red | ((255 - red) >> 31));
                    }
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }
}
