using ImageServiceLibrary.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations;
public class Pixelate : NonLinearOperation {
    public int PixelSize { get; init; }
    public override OperationType Type => OperationType.PIXELATE;

    public Pixelate(Bitmap currImg, int size) : base(currImg) {
        PixelSize = size;
    }

    protected override Bitmap ApplyInternal(Bitmap source) {
        if (PixelSize < 1)
            throw new ArgumentException("pixelSize must be >= 1");

        Bitmap pixelated = new Bitmap(source.Width, source.Height, source.PixelFormat);

        Rectangle rect = new Rectangle(0, 0, source.Width, source.Height);
        var srcData = source.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, source.PixelFormat);
        var dstData = pixelated.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, pixelated.PixelFormat);

        int bytesPerPixel = Image.GetPixelFormatSize(source.PixelFormat) / 8;
        int height = source.Height;
        int width = source.Width;
        unsafe {
            byte* srcPtr = (byte*)srcData.Scan0;
            byte* dstPtr = (byte*)dstData.Scan0;

            int srcStride = srcData.Stride;
            int dstStride = dstData.Stride;

            Parallel.For(0, height / PixelSize + 1, blockY => {
                int y = blockY * PixelSize;
                if (y >= height) return;

                int blockHeight = Math.Min(PixelSize, height - y);

                for (int x = 0; x < width; x += PixelSize) {
                    int blockWidth = Math.Min(PixelSize, width - x);

                    long sumB = 0, sumG = 0, sumR = 0, sumA = 0;
                    int count = blockWidth * blockHeight;

                    // Sum pixels in block
                    for (int by = 0; by < blockHeight; by++) {
                        byte* row = srcPtr + (y + by) * srcStride + x * bytesPerPixel;
                        for (int bx = 0; bx < blockWidth; bx++) {
                            sumB += row[bx * bytesPerPixel + 0];
                            sumG += row[bx * bytesPerPixel + 1];
                            sumR += row[bx * bytesPerPixel + 2];
                            if (bytesPerPixel == 4)
                                sumA += row[bx * bytesPerPixel + 3];
                        }
                    }

                    byte avgB = (byte)(sumB / count);
                    byte avgG = (byte)(sumG / count);
                    byte avgR = (byte)(sumR / count);
                    byte avgA = bytesPerPixel == 4 ? (byte)(sumA / count) : (byte)255;

                    // Set pixels in destination block to average color
                    for (int by = 0; by < blockHeight; by++) {
                        byte* row = dstPtr + (y + by) * dstStride + x * bytesPerPixel;
                        for (int bx = 0; bx < blockWidth; bx++) {
                            row[bx * bytesPerPixel + 0] = avgB;
                            row[bx * bytesPerPixel + 1] = avgG;
                            row[bx * bytesPerPixel + 2] = avgR;
                            if (bytesPerPixel == 4)
                                row[bx * bytesPerPixel + 3] = avgA;
                        }
                    }
                }
            });
        }
        source.UnlockBits(srcData);
        pixelated.UnlockBits(dstData);

        return pixelated;
    }
}
