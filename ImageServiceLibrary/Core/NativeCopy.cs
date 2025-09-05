using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class NativeCopy {
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory", SetLastError = false)]
    private static extern void CopyMemory(IntPtr dest, IntPtr src, UIntPtr count);

    public static Bitmap FastCloneManaged(Bitmap src) {
        if (src == null) throw new ArgumentNullException(nameof(src));

        var rect = new Rectangle(0, 0, src.Width, src.Height);
        Bitmap dst = new Bitmap(src.Width, src.Height, src.PixelFormat);

        BitmapData srcData = null!;
        BitmapData dstData = null!;
        try {
            srcData = src.LockBits(rect, ImageLockMode.ReadOnly, src.PixelFormat);
            dstData = dst.LockBits(rect, ImageLockMode.WriteOnly, dst.PixelFormat);

            int height = src.Height;
            int srcStride = Math.Abs(srcData.Stride);
            int dstStride = Math.Abs(dstData.Stride);

            int bytesToCopyPerRow = Math.Min(srcStride, dstStride);
            byte[] buffer = new byte[bytesToCopyPerRow];

            for (int y = 0; y < height; y++) {
                IntPtr srcRowPtr = IntPtr.Add(srcData.Scan0, y * srcData.Stride);
                Marshal.Copy(srcRowPtr, buffer, 0, bytesToCopyPerRow);

                IntPtr dstRowPtr = IntPtr.Add(dstData.Scan0, y * dstData.Stride);
                Marshal.Copy(buffer, 0, dstRowPtr, bytesToCopyPerRow);
            }

            return dst;
        }
        catch {
            dst.Dispose();
            throw;
        }
        finally {
            if (srcData != null) src.UnlockBits(srcData);
            if (dstData != null) dst.UnlockBits(dstData);
        }
    }
}
