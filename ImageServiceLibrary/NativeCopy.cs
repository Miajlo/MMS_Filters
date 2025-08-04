using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class NativeCopy {
    // RtlMoveMemory is exported by kernel32 under the alias CopyMemory/RtlMoveMemory
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory", SetLastError = false)]
    private static extern void CopyMemory(
        IntPtr dest,
        IntPtr src,
        UIntPtr count);

    /// <summary>
    /// Creates a 24bpp clone by locking bits and calling native CopyMemory.
    /// </summary>
    public static Bitmap FastClone24bpp(Bitmap src) {
        int width = src.Width;
        int height = src.Height;
        var dst = new Bitmap(width, height, PixelFormat.Format24bppRgb);

        var rect = new Rectangle(0, 0, width, height);
        var srcData = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var dstData = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        try {
            // total bytes = stride * height
            UIntPtr totalBytes = (UIntPtr)((long)srcData.Stride * height);
            CopyMemory(dstData.Scan0, srcData.Scan0, totalBytes);
        }
        finally {
            src.UnlockBits(srcData);
            dst.UnlockBits(dstData);
        }

        return dst;
    }
}
