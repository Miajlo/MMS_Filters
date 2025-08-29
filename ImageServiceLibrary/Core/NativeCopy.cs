using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class NativeCopy {
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory", SetLastError = false)]
    private static extern void CopyMemory(IntPtr dest, IntPtr src, UIntPtr count);

    public static Bitmap FastClone24bpp(Bitmap src) {
        if (src == null) throw new ArgumentNullException(nameof(src));

        var rect = new Rectangle(0, 0, src.Width, src.Height);

        // Fast path: source already 24bpp
        if (src.PixelFormat == PixelFormat.Format24bppRgb) {
            var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);

            var s = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            var d = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try {
                // copy per row to handle differing/negative strides safely
                int srcStride = s.Stride;
                int dstStride = d.Stride;
                int bytesPerRow = Math.Min(Math.Abs(srcStride), Math.Abs(dstStride));

                IntPtr sp = s.Scan0;
                IntPtr dp = d.Scan0;

                // If stride is negative, start at the first row correctly
                if (srcStride < 0) sp += srcStride * (src.Height - 1);
                if (dstStride < 0) dp += dstStride * (dst.Height - 1);

                for (int y = 0; y < src.Height; y++) {
                    CopyMemory(dp, sp, (UIntPtr)(uint)bytesPerRow);
                    sp += srcStride;
                    dp += dstStride;
                }
            }
            finally {
                src.UnlockBits(s);
                dst.UnlockBits(d);
            }
            return dst;
        }

        // Slow-but-safe path: convert any other format to 24bpp
        // This lets GDI+ handle alpha/premultiplication properly.
        return src.Clone(rect, PixelFormat.Format24bppRgb);
    }

    public static Bitmap FastClone32bpp(Bitmap src, bool premultiplied = true) {
        if (src == null) throw new ArgumentNullException(nameof(src));
        var fmt = premultiplied ? PixelFormat.Format32bppPArgb : PixelFormat.Format32bppArgb;
        var rect = new Rectangle(0, 0, src.Width, src.Height);

        // If already desired 32bpp format, do a fast per-row copy
        if (src.PixelFormat == fmt) {
            var dst = new Bitmap(src.Width, src.Height, fmt);
            var s = src.LockBits(rect, ImageLockMode.ReadOnly, fmt);
            var d = dst.LockBits(rect, ImageLockMode.WriteOnly, fmt);
            try {
                int srcStride = s.Stride;
                int dstStride = d.Stride;
                int bytesPerRow = Math.Min(Math.Abs(srcStride), Math.Abs(dstStride));

                IntPtr sp = s.Scan0;
                IntPtr dp = d.Scan0;

                if (srcStride < 0) sp += srcStride * (src.Height - 1);
                if (dstStride < 0) dp += dstStride * (dst.Height - 1);

                for (int y = 0; y < src.Height; y++) {
                    CopyMemory(dp, sp, (UIntPtr)(uint)bytesPerRow);
                    sp += srcStride;
                    dp += dstStride;
                }
            }
            finally {
                src.UnlockBits(s);
                dst.UnlockBits(d);
            }
            return dst;
        }

        // Convert from any other format to requested 32bpp
        return src.Clone(rect, fmt);
    }

    private static unsafe void FastMemcpyPerRow(byte* srcBase, int srcStride, byte* dstBase, int dstStride, int height, int bytesPerRow) {
        for (int y = 0; y < height; y++) {
            byte* s = srcBase + y * srcStride;
            byte* d = dstBase + y * dstStride;
            Buffer.MemoryCopy(s, d, bytesPerRow, bytesPerRow);
        }
    }

    // Put Convert24To32 somewhere in the class (your function)
    public static unsafe void Convert24To32(byte* srcBase, int srcStride, byte* dstBase, int dstStride, int width, int height) {
        for (int y = 0; y < height; y++) {
            byte* s = srcBase + y * srcStride;
            byte* d = dstBase + y * dstStride;
            for (int x = 0; x < width; x++) {
                // src B G R
                d[0] = s[0]; // B
                d[1] = s[1]; // G
                d[2] = s[2]; // R
                d[3] = 255;  // A
                s += 3; d += 4;
            }
        }
    }

}
