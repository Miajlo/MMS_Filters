using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;



namespace ImageServiceLibrary.Operations;
public sealed unsafe class Contrast : NonLinearOperation {
    private float ContrastFactor { get; init; }

    public override FilterType Type => FilterType.CONTRAST;

    public Contrast(Bitmap currImg, float contrastFactor) : base(currImg) {
        ContrastFactor = contrastFactor;
    }

    protected override Bitmap ApplyInternal(Bitmap source) {
        Bitmap result = new Bitmap(source.Width, source.Height);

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

            // Tile processing for cache efficiency
            int tileHeight = 32;
            int tileWidth = 128;

            int numTilesY = (height + tileHeight - 1) / tileHeight;
            int numTilesX = (width + tileWidth - 1) / tileWidth;

            int totalTiles = numTilesY * numTilesX;
            int optimalParallelism = Math.Min(6, Math.Max(2, totalTiles / 4));

            ParallelOptions options = new ParallelOptions {
                MaxDegreeOfParallelism = optimalParallelism
            };

            Parallel.For(0, totalTiles, options, tileIdx => {
                int tileY = tileIdx / numTilesX;
                int tileX = tileIdx % numTilesX;

                int startY = tileY * tileHeight;
                int endY = Math.Min(startY + tileHeight, height);
                int startX = tileX * tileWidth;
                int endX = Math.Min(startX + tileWidth, width);

                for (int y = startY; y < endY; y++) {
                    int offset = y * stride;
                    byte* srcRow = srcPtr + offset;
                    byte* dstRow = dstPtr + offset;

                    int x = startX;
                    int endX4 = endX - 3;

                    // Vectorized 4-pixel loop
                    for (; x < endX4; x += 4) {
                        ProcessPixelQuad(srcRow, dstRow, x, ContrastFactor);
                    }

                    // Handle remainder
                    for (; x < endX; x++) {
                        ProcessSinglePixel(srcRow, dstRow, x, ContrastFactor);
                    }
                }
            });
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelQuad(byte* srcRow, byte* dstRow, int startX, float factor) {
        int x0 = startX * 3, x1 = x0 + 3, x2 = x1 + 3, x3 = x2 + 3;

        AdjustPixelContrast(srcRow, dstRow, x0, factor);
        AdjustPixelContrast(srcRow, dstRow, x1, factor);
        AdjustPixelContrast(srcRow, dstRow, x2, factor);
        AdjustPixelContrast(srcRow, dstRow, x3, factor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessSinglePixel(byte* srcRow, byte* dstRow, int x, float factor) {
        int x3 = x * 3;
        AdjustPixelContrast(srcRow, dstRow, x3, factor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void AdjustPixelContrast(byte* srcRow, byte* dstRow, int offset, float factor) {
        // Apply contrast per channel
        dstRow[offset]     = (byte)ClampFast(((srcRow[offset]     - 128) * factor) + 128);
        dstRow[offset + 1] = (byte)ClampFast(((srcRow[offset + 1] - 128) * factor) + 128);
        dstRow[offset + 2] = (byte)ClampFast(((srcRow[offset + 2] - 128) * factor) + 128);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampFast(float value) {
        if ((uint)value <= 255) return (int)value;
        return value < 0 ? 0 : 255;
    }
}


