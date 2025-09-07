using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;


/// <summary>
/// Provides optimized methods for copying and cloning <see cref="Bitmap"/> objects using native memory operations.
/// </summary>
public static class NativeCopy {
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory", SetLastError = false)]
    private static extern void CopyMemory(IntPtr dest, IntPtr src, UIntPtr count);


    /// <summary>
    /// Creates a fast, managed clone of a <see cref="Bitmap"/> by copying pixel data row by row.
    /// This method avoids per-pixel operations and uses <see cref="Marshal.Copy(byte[], int, IntPtr, int)"/> for efficiency.    
    /// </summary>
    /// <param name="src">The source <see cref="Bitmap"/> to clone.</param>
    /// <returns>A new <see cref="Bitmap"/> instance with identical pixel data and dimensions.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="src"/> is <c>null</c>.</exception>
    /// <remarks>
    /// The cloned bitmap preserves the pixel format of the source. 
    /// It locks both source and destination bitmaps for direct memory access, performs a row-wise copy,
    /// and unlocks the bitmaps afterward. If any exception occurs during the copy, the destination bitmap is disposed.
    /// </remarks>
    public static Bitmap FastCloneManaged(Bitmap src) {
        ArgumentNullException.ThrowIfNull(src);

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
            if (srcData != null) 
                src.UnlockBits(srcData);
            if (dstData != null) 
                dst.UnlockBits(dstData);
        }
    }
}
