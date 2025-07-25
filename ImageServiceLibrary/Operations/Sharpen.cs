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
public sealed class Sharpen : IreversableOperation {
    private int KernelSize { get; init; }
    private int MiddleFactor { get; init; }

    public Sharpen(Bitmap currImg, int kernelSize, int middleFactor) :base(currImg) {
        KernelSize = kernelSize;
        MiddleFactor = middleFactor;
    }

    protected override Bitmap ApplyInternal(Bitmap source) {
        Bitmap result = new Bitmap(source.Width, source.Height);

        // Kernel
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

        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            _ = Parallel.For(1, height - 1, y => {
                byte* srcRowAbove = srcPtr + (y - 1) * stride;
                byte* srcRow = srcPtr + y * stride;
                byte* srcRowBelow = srcPtr + (y + 1) * stride;
                byte* dstRow = dstPtr + y * stride;

                for (int x = 1; x < width - 1; x++) {
                    int xm1 = (x - 1) * 3;
                    int x0 = x * 3;
                    int xp1 = (x + 1) * 3;

                    int blue = 0, green = 0, red = 0;

                    // Top row
                    blue += srcRowAbove[xm1] * kernel[0, 0];
                    green += srcRowAbove[xm1 + 1] * kernel[0, 0];
                    red += srcRowAbove[xm1 + 2] * kernel[0, 0];

                    blue += srcRowAbove[x0] * kernel[0, 1];
                    green += srcRowAbove[x0 + 1] * kernel[0, 1];
                    red += srcRowAbove[x0 + 2] * kernel[0, 1];

                    blue += srcRowAbove[xp1] * kernel[0, 2];
                    green += srcRowAbove[xp1 + 1] * kernel[0, 2];
                    red += srcRowAbove[xp1 + 2] * kernel[0, 2];

                    // Middle row
                    blue += srcRow[xm1] * kernel[1, 0];
                    green += srcRow[xm1 + 1] * kernel[1, 0];
                    red += srcRow[xm1 + 2] * kernel[1, 0];

                    blue += srcRow[x0] * kernel[1, 1];
                    green += srcRow[x0 + 1] * kernel[1, 1];
                    red += srcRow[x0 + 2] * kernel[1, 1];

                    blue += srcRow[xp1] * kernel[1, 2];
                    green += srcRow[xp1 + 1] * kernel[1, 2];
                    red += srcRow[xp1 + 2] * kernel[1, 2];

                    // Bottom row
                    blue += srcRowBelow[xm1] * kernel[2, 0];
                    green += srcRowBelow[xm1 + 1] * kernel[2, 0];
                    red += srcRowBelow[xm1 + 2] * kernel[2, 0];

                    blue += srcRowBelow[x0] * kernel[2, 1];
                    green += srcRowBelow[x0 + 1] * kernel[2, 1];
                    red += srcRowBelow[x0 + 2] * kernel[2, 1];

                    blue += srcRowBelow[xp1] * kernel[2, 2];
                    green += srcRowBelow[xp1 + 1] * kernel[2, 2];
                    red += srcRowBelow[xp1 + 2] * kernel[2, 2];

                    // Clamp and assign
                    dstRow[x0] = (byte)Math.Clamp(blue, 0, 255);
                    dstRow[x0 + 1] = (byte)Math.Clamp(green, 0, 255);
                    dstRow[x0 + 2] = (byte)Math.Clamp(red, 0, 255);
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }
}
