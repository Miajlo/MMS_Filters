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
        int width = source.Width;
        int height = source.Height;
        Bitmap result = new Bitmap(width, height);

        int[,] kernel2d = ImageUtils.CreateSharpenKernel(KernelSize, MiddleFactor);
        int kernelSize = KernelSize;
        int radius = kernelSize / 2;

        // Flatten kernel for better cache locality
        int[] kernel = new int[kernelSize * kernelSize];
        for (int ky = 0; ky < kernelSize; ky++)
            for (int kx = 0; kx < kernelSize; kx++)
                kernel[ky * kernelSize + kx] = kernel2d[ky, kx];

        BitmapData srcData = source.LockBits(
            new Rectangle(0, 0, width, height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format24bppRgb);

        BitmapData dstData = result.LockBits(
            new Rectangle(0, 0, width, height),
            ImageLockMode.WriteOnly,
            PixelFormat.Format24bppRgb);

        int stride = srcData.Stride;

        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            var range = ParallelEnumerable.Range(radius, height - 2 * radius);
            Parallel.ForEach(range, y =>
            {
                byte* dstRow = dstPtr + y * stride;

                for (int x = radius; x < width - radius; x++) {
                    int blue = 0, green = 0, red = 0;

                    for (int ky = 0; ky < kernelSize; ky++) {
                        byte* srcRow = srcPtr + (y + ky - radius) * stride;
                        int kernelRowOffset = ky * kernelSize;

                        for (int kx = 0; kx < kernelSize; kx++) {
                            int kernelValue = kernel[kernelRowOffset + kx];
                            int pixelIndex = (x + kx - radius) * 3;

                            blue += srcRow[pixelIndex] * kernelValue;
                            green += srcRow[pixelIndex + 1] * kernelValue;
                            red += srcRow[pixelIndex + 2] * kernelValue;
                        }
                    }

                    int pixelIndexCenter = x * 3;
                    dstRow[pixelIndexCenter] = (byte)Math.Clamp(blue, 0, 255);
                    dstRow[pixelIndexCenter + 1] = (byte)Math.Clamp(green, 0, 255);
                    dstRow[pixelIndexCenter + 2] = (byte)Math.Clamp(red, 0, 255);
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

}
