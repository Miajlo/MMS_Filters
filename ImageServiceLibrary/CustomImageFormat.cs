using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace ImageServiceLibrary;

public unsafe class CustomImageFormat : ICustomImageFormat {
    private const string Magic = "MYIM"; // 4 bytes magic number
    private const byte DownsamplingMode = 1; // 1 = 4:2:0

    public int Width { get; private set; }
    public int Height { get; private set; }

    public string Extension => "fwca";

    private byte[] Y;
    private byte[] U;
    private byte[] V;

    public CustomImageFormat() {
        Y = Array.Empty<byte>();
        U = Array.Empty<byte>();
        V = Array.Empty<byte>();
    }

    public void FromBitmap(Bitmap bmp) {
        Width = bmp.Width;
        Height = bmp.Height;

        int uvWidth = (Width + 1) / 2;
        int uvHeight = (Height + 1) / 2;

        Y = new byte[Width * Height];
        U = new byte[uvWidth * uvHeight];
        V = new byte[uvWidth * uvHeight];

        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);

        try {
            byte* scan0 = (byte*)data.Scan0;

            for (int y = 0; y < Height; y++) {
                byte* row = scan0 + y * data.Stride;
                for (int x = 0; x < Width; x++) {
                    // Bitmap pixel format 24bpp: B G R order
                    byte b = row[x * 3];
                    byte g = row[x * 3 + 1];
                    byte r = row[x * 3 + 2];

                    double yVal = 0.299 * r + 0.587 * g + 0.114 * b;
                    double uVal = -0.14713 * r - 0.28886 * g + 0.436 * b + 128;
                    double vVal = 0.615 * r - 0.51499 * g - 0.10001 * b + 128;

                    Y[y * Width + x] = (byte)Math.Clamp(yVal, 0, 255);

                    if ((x % 2 == 0) && (y % 2 == 0)) {
                        int idx = (y / 2) * uvWidth + (x / 2);
                        U[idx] = (byte)Math.Clamp(uVal, 0, 255);
                        V[idx] = (byte)Math.Clamp(vVal, 0, 255);
                    }
                }
            }
        }
        finally {
            bmp.UnlockBits(data);
        }
    }

    public void Save(string filename) {
        using var fs = new FileStream(filename, FileMode.Create);
        using var bw = new BinaryWriter(fs);

        // Header
        bw.Write(System.Text.Encoding.ASCII.GetBytes(Magic));
        bw.Write(Width);
        bw.Write(Height);
        bw.Write(DownsamplingMode);

        // Compress planes in parallel
        var yTask = Task.Run(() => Huffman.Compress(Y));
        var uTask = Task.Run(() => Huffman.Compress(U));
        var vTask = Task.Run(() => Huffman.Compress(V));
        Task.WaitAll(yTask, uTask, vTask);

        var yResult = yTask.Result;
        var uResult = uTask.Result;
        var vResult = vTask.Result;

        void WritePlane((byte[] CompressedData, byte[] TreeData, int OriginalLength) plane) {
            bw.Write(plane.OriginalLength);
            bw.Write(plane.CompressedData.Length);
            bw.Write(plane.TreeData.Length);
            bw.Write(plane.TreeData);
            bw.Write(plane.CompressedData);
        }

        WritePlane(yResult);
        WritePlane(uResult);
        WritePlane(vResult);
    }

    public void Load(string filename) {
        using var fs = new FileStream(filename, FileMode.Open);
        using var br = new BinaryReader(fs);

        // Read header
        var magicBytes = br.ReadBytes(4);
        if (System.Text.Encoding.ASCII.GetString(magicBytes) != Magic)
            throw new Exception("Invalid file format");

        Width = br.ReadInt32();
        Height = br.ReadInt32();
        byte downsampling = br.ReadByte();
        if (downsampling != DownsamplingMode)
            throw new Exception("Unsupported downsampling mode");

        // Read planes
        (byte[] CompressedData, byte[] TreeData, int OriginalLength) ReadPlane() {
            int origLen = br.ReadInt32();
            int compLen = br.ReadInt32();
            int treeLen = br.ReadInt32();
            byte[] treeData = br.ReadBytes(treeLen);
            byte[] compData = br.ReadBytes(compLen);
            return (compData, treeData, origLen);
        }

        var yPlane = ReadPlane();
        var uPlane = ReadPlane();
        var vPlane = ReadPlane();

        // Decompress in parallel
        var yTask = Task.Run(() => Huffman.DecompressWithLookup(yPlane.CompressedData, yPlane.TreeData, yPlane.OriginalLength));
        var uTask = Task.Run(() => Huffman.DecompressWithLookup(uPlane.CompressedData, uPlane.TreeData, uPlane.OriginalLength));
        var vTask = Task.Run(() => Huffman.DecompressWithLookup(vPlane.CompressedData, vPlane.TreeData, vPlane.OriginalLength));
        Task.WaitAll(yTask, uTask, vTask);

        Y = yTask.Result;
        U = uTask.Result;
        V = vTask.Result;
    }


    public Bitmap ToBitmap() {
        Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        try {
            byte* scan0 = (byte*)data.Scan0;

            int uvWidth = (Width + 1) / 2;

            for (int y = 0; y < Height; y++) {
                byte* row = scan0 + y * data.Stride;
                int uvY = y / 2;

                for (int x = 0; x < Width; x++) {
                    int uvX = x / 2;
                    int yIndex = y * Width + x;
                    int uvIndex = uvY * uvWidth + uvX;

                    byte yVal = Y[yIndex];
                    byte uVal = U[uvIndex];
                    byte vVal = V[uvIndex];

                    double Yd = yVal;
                    double Ud = uVal - 128;
                    double Vd = vVal - 128;

                    int r = (int)Math.Clamp(Yd + 1.13983 * Vd, 0, 255);
                    int g = (int)Math.Clamp(Yd - 0.39465 * Ud - 0.58060 * Vd, 0, 255);
                    int b = (int)Math.Clamp(Yd + 2.03211 * Ud, 0, 255);

                    // Bitmap pixel format 24bpp: B G R order
                    row[x * 3] = (byte)b;
                    row[x * 3 + 1] = (byte)g;
                    row[x * 3 + 2] = (byte)r;
                }
            }
        }
        finally {
            bmp.UnlockBits(data);
        }

        return bmp;
    }
}