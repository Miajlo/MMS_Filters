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
        int radius = KernelSize / 2;
        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

           

            _ = Parallel.For(radius, height - radius, y => {
                byte* dstRow = dstPtr + y * stride;

                for (int x = radius; x < width - radius; x++) {
                    int blue = 0, green = 0, red = 0;

                    for (int ky = -radius; ky <= radius; ky++) {
                        byte* srcRow = srcPtr + (y + ky) * stride;
                        for (int kx = -radius; kx <= radius; kx++) {
                            int kernelValue = kernel[ky + radius, kx + radius];
                            int pixelIndex = (x + kx) * 3;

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
