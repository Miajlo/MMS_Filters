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

    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFO {
        public BITMAPINFOHEADER bmiHeader;
        public uint bmiColors;
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(
        IntPtr hdc,
        ref BITMAPINFO pbmi,
        uint iUsage,
        out IntPtr ppvBits,
        IntPtr hSection,
        uint dwOffset
    );

    private const int BI_RGB = 0;

    /// <summary>
    /// Creates a fast 24bpp bitmap with direct pointer access to pixel memory.
    /// </summary>
    public static Bitmap InitBitmap(int width, int height, out IntPtr pixelPtr) {
        BITMAPINFO bmi = new BITMAPINFO();
        bmi.bmiHeader.biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>();
        bmi.bmiHeader.biWidth = width;
        bmi.bmiHeader.biHeight = -height; // top-down
        bmi.bmiHeader.biPlanes = 1;
        bmi.bmiHeader.biBitCount = 24;
        bmi.bmiHeader.biCompression = BI_RGB;

        IntPtr hBitmap = CreateDIBSection(IntPtr.Zero, ref bmi, 0, out pixelPtr, IntPtr.Zero, 0);
        if (hBitmap == IntPtr.Zero)
            throw new InvalidOperationException("Failed to create DIB section.");

        return Image.FromHbitmap(hBitmap);
    }
}
