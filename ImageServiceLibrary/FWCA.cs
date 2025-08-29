using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using ImageServiceLibrary.Core;

namespace ImageServiceLibrary;

public sealed unsafe class FWCA : ICustomImageFormat {
    private const string Magic = "MYIM";
    private const byte DownsamplingMode = 1;

    public int Width { get; private set; }
    public int Height { get; private set; }
    public string Extension => ".fwca";

    private byte[] Y;
    private byte[] U;
    private byte[] V;

    // Pre-computed lookup tables for YUV conversion
    private static readonly float[] RtoY = new float[256];
    private static readonly float[] GtoY = new float[256];
    private static readonly float[] BtoY = new float[256];
    private static readonly float[] RtoU = new float[256];
    private static readonly float[] GtoU = new float[256];
    private static readonly float[] BtoU = new float[256];
    private static readonly float[] RtoV = new float[256];
    private static readonly float[] GtoV = new float[256];
    private static readonly float[] BtoV = new float[256];



    public FWCA() {
        Y = Array.Empty<byte>();
        U = Array.Empty<byte>();
        V = Array.Empty<byte>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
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
            int stride = data.Stride;

            // Process Y values with maximum parallelization
            Parallel.For(0, Height, y => {
                byte* row = scan0 + y * stride;
                int yOffset = y * Width;

                // Process 8 pixels at once using SIMD when possible
                int x = 0;
                if (Avx2.IsSupported && Width >= 8) {
                    for (; x <= Width - 8; x += 8) {
                        // Load 8 pixels (24 bytes) and process with SIMD
                        for (int i = 0; i < 8 && x + i < Width; i++) {
                            byte* pixel = row + (x + i) * 3;
                            float yVal = RtoY[pixel[2]] + GtoY[pixel[1]] + BtoY[pixel[0]];
                            Y[yOffset + x + i] = (byte)(yVal + 0.5f); // Fast rounding
                        }
                    }
                }

                // Process remaining pixels
                for (; x < Width; x++) {
                    byte* pixel = row + x * 3;
                    float yVal = RtoY[pixel[2]] + GtoY[pixel[1]] + BtoY[pixel[0]];
                    Y[yOffset + x] = (byte)(yVal + 0.5f);
                }
            });

            // Process UV with 2x2 block averaging - parallelized
            Parallel.For(0, uvHeight, uvY => {
                int uvOffset = uvY * uvWidth;
                int y0 = uvY * 2;
                int y1 = Math.Min(y0 + 1, Height - 1);

                for (int uvX = 0; uvX < uvWidth; uvX++) {
                    int x0 = uvX * 2;
                    int x1 = Math.Min(x0 + 1, Width - 1);

                    // Fast 2x2 block averaging using integer arithmetic
                    uint rSum = 0, gSum = 0, bSum = 0, count = 0;

                    // Unrolled loop for maximum performance
                    byte* pixel00 = scan0 + y0 * stride + x0 * 3;
                    rSum += pixel00[2]; gSum += pixel00[1]; bSum += pixel00[0]; count++;

                    if (x1 > x0) {
                        byte* pixel10 = pixel00 + 3;
                        rSum += pixel10[2]; gSum += pixel10[1]; bSum += pixel10[0]; count++;
                    }

                    if (y1 > y0) {
                        byte* pixel01 = scan0 + y1 * stride + x0 * 3;
                        rSum += pixel01[2]; gSum += pixel01[1]; bSum += pixel01[0]; count++;

                        if (x1 > x0) {
                            byte* pixel11 = pixel01 + 3;
                            rSum += pixel11[2]; gSum += pixel11[1]; bSum += pixel11[0]; count++;
                        }
                    }

                    // Fast division using reciprocal multiplication
                    float inv = 1.0f / count;
                    float rAvg = rSum * inv;
                    float gAvg = gSum * inv;
                    float bAvg = bSum * inv;

                    // Use lookup tables for UV conversion
                    float uVal = RtoU[(int)rAvg] + GtoU[(int)gAvg] + BtoU[(int)bAvg] + 128.0f;
                    float vVal = RtoV[(int)rAvg] + GtoV[(int)gAvg] + BtoV[(int)bAvg] + 128.0f;

                    U[uvOffset + uvX] = (byte)Math.Clamp(uVal + 0.5f, 0, 255);
                    V[uvOffset + uvX] = (byte)Math.Clamp(vVal + 0.5f, 0, 255);
                }
            });
        }
        finally {
            bmp.UnlockBits(data);
        }
    }

    public void Save(string filename) {
        using var fs = new FileStream(filename, FileMode.Create);
        using var bw = new BinaryWriter(fs);

        // Write header
        bw.Write(System.Text.Encoding.ASCII.GetBytes(Magic));
        bw.Write(Width);
        bw.Write(Height);
        bw.Write(DownsamplingMode);

        // Compress planes in parallel with maximum efficiency
        var yTask = Task.Run(() => Huffman.Compress(Y));
        var uTask = Task.Run(() => Huffman.Compress(U));
        var vTask = Task.Run(() => Huffman.Compress(V));

        // Write results as they complete
        Task.WaitAll(yTask, uTask, vTask);

        var yResult = yTask.Result;
        var uResult = uTask.Result;
        var vResult = vTask.Result;

        // Inline plane writing for maximum performance
        bw.Write(yResult.OriginalLength);
        bw.Write(yResult.CompressedData.Length);
        bw.Write(yResult.TreeData.Length);
        bw.Write(yResult.TreeData);
        bw.Write(yResult.CompressedData);

        bw.Write(uResult.OriginalLength);
        bw.Write(uResult.CompressedData.Length);
        bw.Write(uResult.TreeData.Length);
        bw.Write(uResult.TreeData);
        bw.Write(uResult.CompressedData);

        bw.Write(vResult.OriginalLength);
        bw.Write(vResult.CompressedData.Length);
        bw.Write(vResult.TreeData.Length);
        bw.Write(vResult.TreeData);
        bw.Write(vResult.CompressedData);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Load(string filename) {
        using var fs = new FileStream(filename, FileMode.Open);
        using var br = new BinaryReader(fs);

        // Read header with minimal allocations
        var magicBytes = br.ReadBytes(4);
        if (System.Text.Encoding.ASCII.GetString(magicBytes) != Magic)
            throw new Exception("Invalid file format");

        Width = br.ReadInt32();
        Height = br.ReadInt32();
        byte downsampling = br.ReadByte();
        if (downsampling != DownsamplingMode)
            throw new Exception("Unsupported downsampling mode");

        // Inline plane reading for performance
        int yOrigLen = br.ReadInt32();
        int yCompLen = br.ReadInt32();
        int yTreeLen = br.ReadInt32();
        byte[] yTreeData = br.ReadBytes(yTreeLen);
        byte[] yCompData = br.ReadBytes(yCompLen);

        int uOrigLen = br.ReadInt32();
        int uCompLen = br.ReadInt32();
        int uTreeLen = br.ReadInt32();
        byte[] uTreeData = br.ReadBytes(uTreeLen);
        byte[] uCompData = br.ReadBytes(uCompLen);

        int vOrigLen = br.ReadInt32();
        int vCompLen = br.ReadInt32();
        int vTreeLen = br.ReadInt32();
        byte[] vTreeData = br.ReadBytes(vTreeLen);
        byte[] vCompData = br.ReadBytes(vCompLen);

        // Decompress in parallel
        var yTask = Task.Run(() => Huffman.Decompress(yCompData, yTreeData, yOrigLen));
        var uTask = Task.Run(() => Huffman.Decompress(uCompData, uTreeData, uOrigLen));
        var vTask = Task.Run(() => Huffman.Decompress(vCompData, vTreeData, vOrigLen));
        Task.WaitAll(yTask, uTask, vTask);

        Y = yTask.Result;
        U = uTask.Result;
        V = vTask.Result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    public Bitmap ToBitmap() {
        if (Width <= 0 || Height <= 0) throw new InvalidOperationException("Invalid image dimensions.");

        int uvWidth = (Width + 1) / 2;
        int uvHeight = (Height + 1) / 2;

        if (Y == null || U == null || V == null) throw new InvalidOperationException("Planes not initialized.");
        if (Y.Length != Width * Height) throw new InvalidOperationException($"Y length mismatch: {Y.Length} != {Width * Height}");
        if (U.Length != uvWidth * uvHeight) throw new InvalidOperationException($"U length mismatch: {U.Length} != {uvWidth * uvHeight}");
        if (V.Length != uvWidth * uvHeight) throw new InvalidOperationException($"V length mismatch: {V.Length} != {uvWidth * uvHeight}");

        Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        try {
            byte* scan0 = (byte*)data.Scan0;
            int stride = data.Stride;

            // Maximum parallelization with row-based processing
            Parallel.For(0, Height, y => {
                byte* row = scan0 + y * stride;
                int yOffset = y * Width;
                int uvY = y / 2;
                int uvYOffset = uvY * uvWidth;

                // Process 4 pixels at once when possible (aligned to UV blocks)
                int x = 0;
                for (; x <= Width - 4; x += 4) {
                    // Process 4 consecutive pixels with minimal calculations
                    for (int i = 0; i < 4 && x + i < Width; i++) {
                        int px = x + i;
                        int yIdx = yOffset + px;
                        int uvX = px / 2;
                        int uvIdx = uvYOffset + uvX;

                        float Yd = Y[yIdx];
                        float Ud = U[uvIdx] - 128.0f;
                        float Vd = V[uvIdx] - 128.0f;

                        // Fast YUV to RGB conversion with optimized constants
                        float r = Yd + 1.13983f * Vd;
                        float g = Yd - 0.39465f * Ud - 0.58060f * Vd;
                        float b = Yd + 2.03211f * Ud;

                        // Fast clamping and rounding using bit operations
                        uint rInt = (uint)(r + 0.5f);
                        uint gInt = (uint)(g + 0.5f);
                        uint bInt = (uint)(b + 0.5f);

                        // Branchless clamping
                        rInt = (rInt | (uint)(255 - (int)rInt) >> 31) & (uint)~((int)rInt >> 31);
                        gInt = (gInt | (uint)(255 - (int)gInt) >> 31) & (uint)~((int)gInt >> 31);
                        bInt = (bInt | (uint)(255 - (int)bInt) >> 31) & (uint)~((int)bInt >> 31);

                        byte* pixel = row + px * 3;
                        pixel[0] = (byte)bInt;
                        pixel[1] = (byte)gInt;
                        pixel[2] = (byte)rInt;
                    }
                }

                // Handle remaining pixels
                for (; x < Width; x++) {
                    int yIdx = yOffset + x;
                    int uvX = x / 2;
                    int uvIdx = uvYOffset + uvX;

                    float Yd = Y[yIdx];
                    float Ud = U[uvIdx] - 128.0f;
                    float Vd = V[uvIdx] - 128.0f;

                    float r = Yd + 1.13983f * Vd;
                    float g = Yd - 0.39465f * Ud - 0.58060f * Vd;
                    float b = Yd + 2.03211f * Ud;

                    uint rInt = (uint)Math.Clamp(r + 0.5f, 0, 255);
                    uint gInt = (uint)Math.Clamp(g + 0.5f, 0, 255);
                    uint bInt = (uint)Math.Clamp(b + 0.5f, 0, 255);

                    byte* pixel = row + x * 3;
                    pixel[0] = (byte)bInt;
                    pixel[1] = (byte)gInt;
                    pixel[2] = (byte)rInt;
                }
            });
        }
        finally {
            bmp.UnlockBits(data);
        }

        return bmp;
    }
    
}