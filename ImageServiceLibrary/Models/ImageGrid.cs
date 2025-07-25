using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Models; 
public class ImageGrid {
    public readonly int TileSize;
    public readonly int TilesX, TilesY;
    public Tile[,] Tiles;

    public ImageGrid(Bitmap source, int tileSize = 128) {
        TileSize = tileSize;
        TilesX = (source.Width  + tileSize - 1) / tileSize;
        TilesY = (source.Height + tileSize - 1) / tileSize;
        Tiles = new Tile[TilesX, TilesY];

        // slice the source Bitmap into tiles
        for (int ty = 0; ty < TilesY; ty++)
            for (int tx = 0; tx < TilesX; tx++) {
                int w = Math.Min(tileSize, source.Width  - tx * tileSize);
                int h = Math.Min(tileSize, source.Height - ty * tileSize);

                var tile = new Tile(w, h);
                // copy pixels from source
                using (var bmpTile = new Bitmap(w, h))
                using (var g = Graphics.FromImage(bmpTile)) {
                    g.DrawImage(source, -tx*tileSize, -ty*tileSize);
                    var rect = new Rectangle(0, 0, w, h);
                    var data = bmpTile.LockBits(rect,
                        System.Drawing.Imaging.ImageLockMode.ReadOnly,
                        bmpTile.PixelFormat);
                    System.Runtime.InteropServices.Marshal.Copy(
                        data.Scan0, tile.PixelData, 0, tile.PixelData.Length);
                    bmpTile.UnlockBits(data);
                }

                Tiles[tx, ty] = tile;
            }
    }

    // rebuild a full Bitmap from tiles
    public Bitmap ToBitmap() {
        int w = TilesX * TileSize;
        int h = TilesY * TileSize;
        var outBmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(outBmp);

        for (int ty = 0; ty < TilesY; ty++)
            for (int tx = 0; tx < TilesX; tx++) {
                var bmpTile = Tiles[tx, ty].ToBitmap();
                g.DrawImage(bmpTile, tx * TileSize, ty * TileSize);
                bmpTile.Dispose();
            }

        return outBmp;
    }
}
