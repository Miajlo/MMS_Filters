using ImageServiceLibrary.Interfaces;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using ImageServiceLibrary.Core;

namespace ImageServiceLibrary;

/// <summary>
/// Represents a custom TTST image format using "Take Two Skip Two" (2:2) chroma downsampling.
/// </summary>
public sealed unsafe class TTST : CustomImageFormat {

    /// <summary>
    /// Magic number identifying the TTST format.
    /// </summary>
    private const string Magic = "TTST";

    /// <summary>
    /// Sampling mode used for chroma channels (Take Two Skip Two).
    /// This means that for every 2 pixels sampled in the horizontal and vertical directions,
    /// one chroma value is stored, reducing data size while preserving approximate color information.
    /// </summary>
    private const byte SamplingMode = 2; // Take Two Skip Two mode
    /// <inheritdoc/>
    public override string Extension => ".ttst";

    /// <summary>
    /// Luminance (Y) channel data.
    /// </summary>
    private byte[] Y = Array.Empty<byte>();

    /// <summary>
    /// Chrominance U channel data (subsampled using Take Two Skip Two).
    /// </summary>
    private byte[] U = Array.Empty<byte>();

    /// <summary>
    /// Chrominance V channel data (subsampled using Take Two Skip Two).
    /// </summary>
    private byte[] V = Array.Empty<byte>();

    /// <summary>
    /// Initializes a new instance of the <see cref="TTST"/> class.
    /// This default constructor does not perform any additional setup.
    /// </summary>
    public TTST() { }

    // FromBitmap: Take Two Skip Two horizontal sampling for U/V
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    public override void FromBitmap(Bitmap bmp) {
        if (bmp is null) throw new ArgumentNullException(nameof(bmp));

        Width = bmp.Width;
        Height = bmp.Height;

        // TTST: Take 2, Skip 2 pattern horizontally
        // We only store chroma for the "taken" pixels (half of them)
        // UV planes store one sample per 2 horizontal pixels (from the taken pairs only)
        int uvWidth = (Width + 1) >> 1;  // Half width 
        int uvHeight = Height;            // Full height

        Y = new byte[Width * Height];
        U = new byte[uvWidth * uvHeight];
        V = new byte[uvWidth * uvHeight];

        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);

        try {
            byte* scan0 = (byte*)data.Scan0;
            int stride = data.Stride;

            // Process each row in parallel
            Parallel.For(0, Height, y => {
                byte* row = scan0 + y * stride;
                int yRowOffset = y * Width;
                int uvRowOffset = y * uvWidth;

                // Process all pixels for Y channel (full resolution)
                for (int x = 0; x < Width; x++) {
                    byte* p = row + x * 3;
                    float r = p[2], g = p[1], b = p[0];
                    float yf = 0.299f * r + 0.587f * g + 0.114f * b;
                    int yByte = (int)(yf + 0.5f);
                    yByte = yByte < 0 ? 0 : (yByte > 255 ? 255 : yByte);
                    Y[yRowOffset + x] = (byte)yByte;
                }

                // Process U/V with Take Two Skip Two pattern
                int uvIndex = 0;
                for (int x = 0; x < Width; x += 4) {
                    // TAKE pixels at x+0 and x+1, average them for one UV sample
                    if (x < Width && uvIndex < uvWidth) {
                        byte* p0 = row + x * 3;
                        float r0 = p0[2], g0 = p0[1], b0 = p0[0];

                        float r1 = r0, g1 = g0, b1 = b0;
                        if (x + 1 < Width) {
                            byte* p1 = row + (x + 1) * 3;
                            r1 = p1[2]; g1 = p1[1]; b1 = p1[0];
                        }

                        // Average the two TAKEN pixels
                        float r = (r0 + r1) * 0.5f;
                        float g = (g0 + g1) * 0.5f;
                        float b = (b0 + b1) * 0.5f;

                        // Convert to UV
                        float uf = -0.168736f * r - 0.331264f * g + 0.5f * b + 128.0f;
                        float vf = 0.5f * r - 0.418688f * g - 0.081312f * b + 128.0f;

                        int uByte = (int)(uf + 0.5f);
                        int vByte = (int)(vf + 0.5f);

                        uByte = uByte < 0 ? 0 : (uByte > 255 ? 255 : uByte);
                        vByte = vByte < 0 ? 0 : (vByte > 255 ? 255 : vByte);

                        U[uvRowOffset + uvIndex] = (byte)uByte;
                        V[uvRowOffset + uvIndex] = (byte)vByte;
                        uvIndex++;
                    }

                    // SKIP pixels at x+2 and x+3 (no chroma sampling)
                    // But we still need a UV sample for reconstruction
                    // We'll reuse the previous UV sample for the skipped pixels
                    if (x + 2 < Width && uvIndex < uvWidth) {
                        // Copy the previous UV sample for the skipped pair
                        U[uvRowOffset + uvIndex] = U[uvRowOffset + uvIndex - 1];
                        V[uvRowOffset + uvIndex] = V[uvRowOffset + uvIndex - 1];
                        uvIndex++;
                    }
                }
            });
        }
        finally {
            bmp.UnlockBits(data);
        }
    }

    /// <inheritdoc/>
    public override void Save(string filename) {
        using var fs = new FileStream(filename, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.SequentialScan);
        using var bw = new BinaryWriter(fs);

        // Write header
        bw.Write(System.Text.Encoding.ASCII.GetBytes(Magic));
        bw.Write(Width);
        bw.Write(Height);
        bw.Write(SamplingMode);

        // Compress all planes in parallel
        var tasks = new Task<(byte[] CompressedData, byte[] TreeData, int OriginalLength)>[] {
            Task.Run(() => Huffman.Compress(Y)),
            Task.Run(() => Huffman.Compress(U)),
            Task.Run(() => Huffman.Compress(V))
        };

        Task.WaitAll(tasks);

        // Write compressed data
        foreach (var task in tasks) {
            var result = task.Result;
            bw.Write(result.OriginalLength);
            bw.Write(result.CompressedData.Length);
            bw.Write(result.TreeData.Length);
            bw.Write(result.TreeData);
            bw.Write(result.CompressedData);
        }
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override void Load(string filename) {
        using var fs = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.SequentialScan);
        using var br = new BinaryReader(fs);

        // Read and validate header
        var magicBytes = br.ReadBytes(4);
        if (System.Text.Encoding.ASCII.GetString(magicBytes) != Magic)
            throw new Exception("Invalid TTST file format");

        Width = br.ReadInt32();
        Height = br.ReadInt32();
        byte samplingMode = br.ReadByte();
        if (samplingMode != SamplingMode)
            throw new Exception($"Unsupported sampling mode: {samplingMode}");

        // Read compressed plane data
        var planeData = new (int origLen, byte[] compData, byte[] treeData)[3];
        for (int i = 0; i < 3; i++) {
            int origLen = br.ReadInt32();
            int compLen = br.ReadInt32();
            int treeLen = br.ReadInt32();
            byte[] treeData = br.ReadBytes(treeLen);
            byte[] compData = br.ReadBytes(compLen);
            planeData[i] = (origLen, compData, treeData);
        }

        // Decompress all planes in parallel
        var tasks = new Task<byte[]>[] {
            Task.Run(() => Huffman.Decompress(planeData[0].compData, planeData[0].treeData, planeData[0].origLen)),
            Task.Run(() => Huffman.Decompress(planeData[1].compData, planeData[1].treeData, planeData[1].origLen)),
            Task.Run(() => Huffman.Decompress(planeData[2].compData, planeData[2].treeData, planeData[2].origLen))
        };

        Task.WaitAll(tasks);

        Y = tasks[0].Result;
        U = tasks[1].Result;
        V = tasks[2].Result;
    }

    /// <inheritdoc/>
    // ToBitmap: Reconstruct using TTST pattern
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    public override Bitmap ToBitmap() {
        if (Width <= 0 || Height <= 0) throw new InvalidOperationException("Invalid dimensions");

        int uvWidth = (Width + 1) >> 1;
        int uvHeight = Height;

        if (Y?.Length != Width * Height) throw new InvalidOperationException("Y plane size mismatch");
        if (U?.Length != uvWidth * uvHeight) throw new InvalidOperationException("U plane size mismatch");
        if (V?.Length != uvWidth * uvHeight) throw new InvalidOperationException("V plane size mismatch");

        var bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        try {
            byte* scan0 = (byte*)data.Scan0;
            int stride = data.Stride;

            // Process rows in parallel
            Parallel.For(0, Height, y => {
                byte* row = scan0 + y * stride;
                int yRowOffset = y * Width;
                int uvRowOffset = y * uvWidth;

                for (int x = 0; x < Width; x++) {
                    // Map pixel position to UV index
                    // Every 2 pixels share one UV sample
                    int uvIndex = x >> 1;  // x / 2

                    if (uvIndex >= uvWidth) uvIndex = uvWidth - 1;

                    // Get YUV values
                    float Yd = Y[yRowOffset + x];
                    float Ud = U[uvRowOffset + uvIndex] - 128.0f;
                    float Vd = V[uvRowOffset + uvIndex] - 128.0f;

                    // Inverse BT.601 transform
                    float r = Yd + 1.402f * Vd;
                    float g = Yd - 0.344136f * Ud - 0.714136f * Vd;
                    float b = Yd + 1.772f * Ud;

                    // Fast clamping
                    int rI = (int)(r + 0.5f);
                    int gI = (int)(g + 0.5f);
                    int bI = (int)(b + 0.5f);

                    rI = rI < 0 ? 0 : (rI > 255 ? 255 : rI);
                    gI = gI < 0 ? 0 : (gI > 255 ? 255 : gI);
                    bI = bI < 0 ? 0 : (bI > 255 ? 255 : bI);

                    byte* pixel = row + x * 3;
                    pixel[0] = (byte)bI;
                    pixel[1] = (byte)gI;
                    pixel[2] = (byte)rI;
                }
            });
        }
        finally {
            bmp.UnlockBits(data);
        }

        return bmp;
    }
}