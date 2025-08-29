using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations;
public class Pixelate : NonLinearOperation {
    public override FilterType Type => FilterType.PIXELATE;

    public Pixelate(Bitmap currImg, FilterSettings settings) : base(currImg, settings) { }

    protected override Bitmap ApplyInternal(Bitmap source) {
        if (Settings.CurrentPixelSize < 1)
            throw new ArgumentException("pixelSize must be >= 1");

        int pixelSize = Settings.CurrentPixelSize;

        Bitmap pixelated = new Bitmap(source.Width, source.Height, source.PixelFormat);

        Rectangle rect = new Rectangle(0, 0, source.Width, source.Height);
        var srcData = source.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, source.PixelFormat);
        var dstData = pixelated.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, pixelated.PixelFormat);

        int bpp = Image.GetPixelFormatSize(source.PixelFormat) / 8;
        int width = source.Width;
        int height = source.Height;

        unsafe {
            byte* srcBase = (byte*)srcData.Scan0;
            byte* dstBase = (byte*)dstData.Scan0;

            int srcStride = srcData.Stride;
            int dstStride = dstData.Stride;

            Parallel.For(0, (height + pixelSize - 1) / pixelSize, blockY => {
                int y = blockY * pixelSize;
                if (y >= height) return;

                int blockHeight = Math.Min(pixelSize, height - y);

                for (int x = 0; x < width; x += pixelSize) {
                    int blockWidth = Math.Min(pixelSize, width - x);

                    long sumB = 0, sumG = 0, sumR = 0, sumA = 0;
                    int count = blockWidth * blockHeight;

                    bool hasAlpha = bpp == 4;
                    var tmpx = x * bpp;
                    // sum
                    for (int by = 0; by < blockHeight; by++) {
                        byte* srcRow = srcBase + (y + by) * srcStride + tmpx;
                        int tmp = 0;
                        for (int bx = 0; bx < blockWidth; bx++) {
                            
                            sumB += srcRow[tmp];
                            sumG += srcRow[tmp + 1];
                            sumR += srcRow[tmp + 2];
                            if (hasAlpha) sumA += srcRow[tmp + 3];
                            tmp += bpp;
                        }
                    }

                    byte avgB = (byte)(sumB / count);
                    byte avgG = (byte)(sumG / count);
                    byte avgR = (byte)(sumR / count);
                    byte avgA = hasAlpha ? (byte)(sumA / count) : (byte)255;

                    // write
                    for (int by = 0; by < blockHeight; by++) {
                        byte* dstRow = dstBase + (y + by) * dstStride + tmpx;
                        for (int bx = 0; bx < blockWidth; bx++) {
                            byte* dstPixel = dstRow + bx * bpp;
                            dstPixel[0] = avgB;
                            dstPixel[1] = avgG;
                            dstPixel[2] = avgR;
                            if (hasAlpha) dstPixel[3] = avgA;
                        }
                    }
                }
            });
        }

        source.UnlockBits(srcData);
        pixelated.UnlockBits(dstData);

        return pixelated;
    }

    public static int GetPixelSize(FilterSettings settings) {
        if (settings.PixelSizeMode == PixelSizeMode.EXPONETNIAL)
            return settings.CurrentPixelSize * settings.PixelModifier;

        return settings.CurrentPixelSize + settings.PixelModifier;
    }
}
