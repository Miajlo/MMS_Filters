using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Models;
public class Tile {
    public readonly int Width, Height;
    public byte[] PixelData;   // e.g. ARGB bytes: Width*Height*4 length
    public int RefCount = 1;

    public Tile(int w, int h) {
        Width = w; Height = h;
        PixelData = new byte[w * h * 4];
    }

    // deep clone for copy-on-write
    public Tile Clone() {
        var t = new Tile(Width, Height);
        Buffer.BlockCopy(PixelData, 0, t.PixelData, 0, PixelData.Length);
        return t;
    }

    // helper to get/set pixels via Bitmap, if you need it
    public Bitmap ToBitmap() {
        var bmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, Width, Height);
        var data = bmp.LockBits(rect,
            System.Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat);
        System.Runtime.InteropServices.Marshal.Copy(PixelData, 0, data.Scan0, PixelData.Length);
        bmp.UnlockBits(data);
        return bmp;
    }
}
