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

    public Sharpen(Bitmap currImg, int kernelSize, int middleFactor) :base(currImg) {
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
        int bytesPerPixel = 3;

        // Flatten kernel and pre-calculate everything possible
        int kernelLength = KernelSize * KernelSize;
        int[] flatKernel = new int[kernelLength];
        int[] kernelOffsets = new int[kernelLength];

        int idx = 0;
        for (int ky = -radius; ky <= radius; ky++) {
            for (int kx = -radius; kx <= radius; kx++) {
                flatKernel[idx] = kernel[ky + radius, kx + radius];
                kernelOffsets[idx] = ky * stride + kx * bytesPerPixel;
                idx++;
            }
        }

        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            // Aggressive tiling approach for cache optimization
            int tileHeight = 32; // Tune this based on your cache size
            int tileWidth = 128;  // Process wider tiles for better vectorization potential

            int effectiveHeight = height - 2 * radius;
            int effectiveWidth = width - 2 * radius;

            int numTilesY = (effectiveHeight + tileHeight - 1) / tileHeight;
            int numTilesX = (effectiveWidth + tileWidth - 1) / tileWidth;

            Parallel.For(0, numTilesY * numTilesX, tileIdx =>
            {
                int tileY = tileIdx / numTilesX;
                int tileX = tileIdx % numTilesX;

                int startY = radius + tileY * tileHeight;
                int endY = Math.Min(startY + tileHeight, height - radius);
                int startX = radius + tileX * tileWidth;
                int endX = Math.Min(startX + tileWidth, width - radius);

                // Process this tile
                for (int y = startY; y < endY; y++) {
                    byte* dstRow = dstPtr + y * stride;

                    // Unroll x loop by 4 for better throughput
                    int x = startX;
                    int endXUnrolled = endX - 3;

                    // Process 4 pixels at once
                    for (; x < endXUnrolled; x += 4) {
                        // Pixel 0
                        {
                            int blue = 0, green = 0, red = 0;
                            byte* centerPixel = srcPtr + y * stride + x * bytesPerPixel;

                            for (int k = 0; k < kernelLength; k++) {
                                byte* pixel = centerPixel + kernelOffsets[k];
                                int kernelVal = flatKernel[k];
                                blue += pixel[0] * kernelVal;
                                green += pixel[1] * kernelVal;
                                red += pixel[2] * kernelVal;
                            }

                            int dstIndex = x * bytesPerPixel;
                            dstRow[dstIndex] = (byte)Math.Clamp(blue, 0, 255);
                            dstRow[dstIndex + 1] = (byte)Math.Clamp(green, 0, 255);
                            dstRow[dstIndex + 2] = (byte)Math.Clamp(red, 0, 255);
                        }

                        // Pixel 1
                        {
                            int blue = 0, green = 0, red = 0;
                            byte* centerPixel = srcPtr + y * stride + (x + 1) * bytesPerPixel;

                            for (int k = 0; k < kernelLength; k++) {
                                byte* pixel = centerPixel + kernelOffsets[k];
                                int kernelVal = flatKernel[k];
                                blue += pixel[0] * kernelVal;
                                green += pixel[1] * kernelVal;
                                red += pixel[2] * kernelVal;
                            }

                            int dstIndex = (x + 1) * bytesPerPixel;
                            dstRow[dstIndex] = (byte)Math.Clamp(blue, 0, 255);
                            dstRow[dstIndex + 1] = (byte)Math.Clamp(green, 0, 255);
                            dstRow[dstIndex + 2] = (byte)Math.Clamp(red, 0, 255);
                        }

                        // Pixel 2
                        {
                            int blue = 0, green = 0, red = 0;
                            byte* centerPixel = srcPtr + y * stride + (x + 2) * bytesPerPixel;

                            for (int k = 0; k < kernelLength; k++) {
                                byte* pixel = centerPixel + kernelOffsets[k];
                                int kernelVal = flatKernel[k];
                                blue += pixel[0] * kernelVal;
                                green += pixel[1] * kernelVal;
                                red += pixel[2] * kernelVal;
                            }

                            int dstIndex = (x + 2) * bytesPerPixel;
                            dstRow[dstIndex] = (byte)Math.Clamp(blue, 0, 255);
                            dstRow[dstIndex + 1] = (byte)Math.Clamp(green, 0, 255);
                            dstRow[dstIndex + 2] = (byte)Math.Clamp(red, 0, 255);
                        }

                        // Pixel 3
                        {
                            int blue = 0, green = 0, red = 0;
                            byte* centerPixel = srcPtr + y * stride + (x + 3) * bytesPerPixel;

                            for (int k = 0; k < kernelLength; k++) {
                                byte* pixel = centerPixel + kernelOffsets[k];
                                int kernelVal = flatKernel[k];
                                blue += pixel[0] * kernelVal;
                                green += pixel[1] * kernelVal;
                                red += pixel[2] * kernelVal;
                            }

                            int dstIndex = (x + 3) * bytesPerPixel;
                            dstRow[dstIndex] = (byte)Math.Clamp(blue, 0, 255);
                            dstRow[dstIndex + 1] = (byte)Math.Clamp(green, 0, 255);
                            dstRow[dstIndex + 2] = (byte)Math.Clamp(red, 0, 255);
                        }
                    }

                    // Handle remaining pixels
                    for (; x < endX; x++) {
                        int blue = 0, green = 0, red = 0;
                        byte* centerPixel = srcPtr + y * stride + x * bytesPerPixel;

                        for (int k = 0; k < kernelLength; k++) {
                            byte* pixel = centerPixel + kernelOffsets[k];
                            int kernelVal = flatKernel[k];
                            blue += pixel[0] * kernelVal;
                            green += pixel[1] * kernelVal;
                            red += pixel[2] * kernelVal;
                        }

                        int dstIndex = x * bytesPerPixel;
                        dstRow[dstIndex] = (byte)Math.Clamp(blue, 0, 255);
                        dstRow[dstIndex + 1] = (byte)Math.Clamp(green, 0, 255);
                        dstRow[dstIndex + 2] = (byte)Math.Clamp(red, 0, 255);
                    }
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }
}
