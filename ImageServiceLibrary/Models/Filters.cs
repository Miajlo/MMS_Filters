using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;




namespace ImageServiceLibrary.Models; 
public static class Filters {
    // 3×3 sharpening kernel
    // [  0, -1,  0 ]
    // [ -1,  5, -1 ]
    // [  0, -1,  0 ]
    private static readonly int[,] SharpenKernel = new int[,]
    {
    {  0, -1,  0 },
    { -1,  5, -1 },
    {  0, -1,  0 },
    };

    public static void Sharpen(ImageGrid grid) {
        for (int ty = 0; ty < grid.TilesY; ty++)
            for (int tx = 0; tx < grid.TilesX; tx++) {
                var tile = grid.Tiles[tx, ty];

                // For demo, we apply everywhere; you could inspect tile.PixelData
                // and skip if there's little edge content.
                bool needs = true;
                if (!needs) continue;

                // COPY‑ON‑WRITE: clone tile buffer if shared:
                if (tile.RefCount > 1) {
                    var clone = tile.Clone();
                    tile.RefCount--;
                    grid.Tiles[tx, ty] = clone;
                    tile = clone;
                }

                ApplySharpenKernel(tile);
            }
    }

    private static void ApplySharpenKernel(Tile tile) {
        int w = tile.Width;
        int h = tile.Height;
        int stride = w * 4; // 4 bytes per pixel: B, G, R, A

        // Copy original pixels so reads aren't corrupted by writes
        byte[] original = (byte[])tile.PixelData.Clone();

        // For each pixel (skip outermost border)
        for (int y = 1; y < h - 1; y++) {
            for (int x = 1; x < w - 1; x++) {
                int baseIndex = (y * stride) + (x * 4);

                int sumB = 0, sumG = 0, sumR = 0;

                // Convolution over 3×3 neighborhood
                for (int ky = -1; ky <= 1; ky++) {
                    for (int kx = -1; kx <= 1; kx++) {
                        int weight = SharpenKernel[ky + 1, kx + 1];
                        int idx = ((y + ky) * stride) + ((x + kx) * 4);

                        sumB += original[idx + 0] * weight;
                        sumG += original[idx + 1] * weight;
                        sumR += original[idx + 2] * weight;
                    }
                }

                // Clamp to [0,255]
                tile.PixelData[baseIndex + 0] = (byte)Math.Min(255, Math.Max(0, sumB));
                tile.PixelData[baseIndex + 1] = (byte)Math.Min(255, Math.Max(0, sumG));
                tile.PixelData[baseIndex + 2] = (byte)Math.Min(255, Math.Max(0, sumR));
                // Preserve alpha:
                tile.PixelData[baseIndex + 3] = original[baseIndex + 3];
            }
        }

        // Optionally, you can copy border pixels from original:
        // Top/bottom rows and left/right columns remain unchanged:
        CopyBorders(tile, original, stride);
    }

    private static void CopyBorders(Tile tile, byte[] original, int stride) {
        int w = tile.Width, h = tile.Height;

        // Top & bottom scanlines
        Buffer.BlockCopy(original, 0, tile.PixelData, 0, stride);
        Buffer.BlockCopy(original, (h - 1) * stride, tile.PixelData, (h - 1) * stride, stride);

        // Left & right columns (excluding corners which are already copied)
        for (int y = 1; y < h - 1; y++) {
            int rowStart = y * stride;
            // left pixel
            for (int i = 0; i < 4; i++)
                tile.PixelData[rowStart + i] = original[rowStart + i];
            // right pixel
            int rightStart = rowStart + (w - 1) * 4;
            for (int i = 0; i < 4; i++)
                tile.PixelData[rightStart + i] = original[rightStart + i];
        }
    }
}

