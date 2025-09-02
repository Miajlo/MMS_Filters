using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using ImageServiceLibrary.Core;

namespace ImageServiceLibrary.CustomFormats
{
    public sealed unsafe class FWCA : ICustomImageFormat
    {
        private const string Magic = "FWCA";
        private const byte DownsamplingMode = 1; // 4:2:0

        public int Width { get; private set; }
        public int Height { get; private set; }
        public string Extension => ".fwca";

        private byte[] Y = Array.Empty<byte>();
        private byte[] U = Array.Empty<byte>();
        private byte[] V = Array.Empty<byte>();

        public FWCA()
        {
            // nothing to do
        }

        // Forward: Bitmap -> Y plane full res, U/V per 2x2 block (4:2:0)
        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        public void FromBitmap(Bitmap bmp)
        {
            if (bmp is null) throw new ArgumentNullException(nameof(bmp));

            Width = bmp.Width;
            Height = bmp.Height;

            int uvWidth = (Width + 1) / 2;
            int uvHeight = (Height + 1) / 2;

            Y = new byte[Width * Height];
            U = new byte[uvWidth * uvHeight];
            V = new byte[uvWidth * uvHeight];

            // temporary full-resolution U/V as floats for accurate averaging
            var Ufull = new float[Width * Height];
            var Vfull = new float[Width * Height];

            var rect = new Rectangle(0, 0, Width, Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);

            try
            {
                byte* scan0 = (byte*)data.Scan0;
                int stride = data.Stride;

                // Convert each pixel to Y, Ufull, Vfull (BT.601 / JPEG-like)
                Parallel.For(0, Height, y =>
                {
                    byte* row = scan0 + y * stride;
                    int yOffset = y * Width;
                    for (int x = 0; x < Width; x++)
                    {
                        byte* p = row + x * 3;
                        // p[0]=B, p[1]=G, p[2]=R
                        float r = p[2];
                        float g = p[1];
                        float b = p[0];

                        // BT.601 / JPEG-like coefficients
                        float yf = 0.299f * r + 0.587f * g + 0.114f * b;               // 0..255
                        float uf = -0.168736f * r - 0.331264f * g + 0.5f * b;         // centered at 0
                        float vf = 0.5f * r - 0.418688f * g - 0.081312f * b;         // centered at 0

                        int idx = yOffset + x;
                        // clamp Y into byte
                        int yround = (int)(yf + 0.5f);
                        if (yround < 0) yround = 0;
                        else if (yround > 255) yround = 255;
                        Y[idx] = (byte)yround;

                        Ufull[idx] = uf;
                        Vfull[idx] = vf;
                    }
                });

                // Now downsample Ufull / Vfull into U / V by 2x2 block averaging
                Parallel.For(0, uvHeight, uvY =>
                {
                    int y0 = uvY * 2;
                    int y1 = Math.Min(y0 + 1, Height - 1);
                    int uvOffset = uvY * uvWidth;

                    for (int uvX = 0; uvX < uvWidth; uvX++)
                    {
                        int x0 = uvX * 2;
                        int x1 = Math.Min(x0 + 1, Width - 1);

                        // accumulate from up to 4 pixels
                        float uSum = 0f, vSum = 0f;
                        int count = 0;

                        // (y0,x0)
                        int idx00 = y0 * Width + x0;
                        uSum += Ufull[idx00]; vSum += Vfull[idx00]; count++;

                        // (y0,x1)
                        if (x1 != x0)
                        {
                            int idx10 = y0 * Width + x1;
                            uSum += Ufull[idx10]; vSum += Vfull[idx10]; count++;
                        }

                        // (y1,x0)
                        if (y1 != y0)
                        {
                            int idx01 = y1 * Width + x0;
                            uSum += Ufull[idx01]; vSum += Vfull[idx01]; count++;

                            // (y1,x1)
                            if (x1 != x0)
                            {
                                int idx11 = y1 * Width + x1;
                                uSum += Ufull[idx11]; vSum += Vfull[idx11]; count++;
                            }
                        }

                        float uAvg = uSum / count;
                        float vAvg = vSum / count;

                        // Store as 0..255 bytes by adding 128 offset (center at 128)
                        int uByte = (int)(uAvg + 128.0f + 0.5f);
                        int vByte = (int)(vAvg + 128.0f + 0.5f);

                        if (uByte < 0) uByte = 0; else if (uByte > 255) uByte = 255;
                        if (vByte < 0) vByte = 0; else if (vByte > 255) vByte = 255;

                        U[uvOffset + uvX] = (byte)uByte;
                        V[uvOffset + uvX] = (byte)vByte;
                    }
                });
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        // Save format: magic(4), width(int), height(int), downsampling(byte)
        // then for each plane: originalLen(int), compressedLen(int), treeLen(int), treeBytes, compressedBytes
        public void Save(string filename)
        {
            using var fs = new FileStream(filename, FileMode.Create, FileAccess.Write, FileShare.None);
            using var bw = new BinaryWriter(fs);

            // header
            bw.Write(System.Text.Encoding.ASCII.GetBytes(Magic));
            bw.Write(Width);
            bw.Write(Height);
            bw.Write(DownsamplingMode);

            // compress planes in parallel
            var yTask = Task.Run(() => Huffman.Compress(Y));
            var uTask = Task.Run(() => Huffman.Compress(U));
            var vTask = Task.Run(() => Huffman.Compress(V));
            Task.WaitAll(yTask, uTask, vTask);

            var yResult = yTask.Result;
            var uResult = uTask.Result;
            var vResult = vTask.Result;

            // write plane: originalLen, compLen, treeLen, tree, comp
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
        public void Load(string filename)
        {
            using var fs = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var br = new BinaryReader(fs);

            var magicBytes = br.ReadBytes(4);
            if (System.Text.Encoding.ASCII.GetString(magicBytes) != Magic)
                throw new Exception("Invalid file format");

            Width = br.ReadInt32();
            Height = br.ReadInt32();
            byte downsampling = br.ReadByte();
            if (downsampling != DownsamplingMode)
                throw new Exception("Unsupported downsampling mode");

            // read Y plane
            int yOrigLen = br.ReadInt32();
            int yCompLen = br.ReadInt32();
            int yTreeLen = br.ReadInt32();
            byte[] yTreeData = br.ReadBytes(yTreeLen);
            byte[] yCompData = br.ReadBytes(yCompLen);

            // U plane
            int uOrigLen = br.ReadInt32();
            int uCompLen = br.ReadInt32();
            int uTreeLen = br.ReadInt32();
            byte[] uTreeData = br.ReadBytes(uTreeLen);
            byte[] uCompData = br.ReadBytes(uCompLen);

            // V plane
            int vOrigLen = br.ReadInt32();
            int vCompLen = br.ReadInt32();
            int vTreeLen = br.ReadInt32();
            byte[] vTreeData = br.ReadBytes(vTreeLen);
            byte[] vCompData = br.ReadBytes(vCompLen);

            // decompress in parallel
            var yTask = Task.Run(() => Huffman.Decompress(yCompData, yTreeData, yOrigLen));
            var uTask = Task.Run(() => Huffman.Decompress(uCompData, uTreeData, uOrigLen));
            var vTask = Task.Run(() => Huffman.Decompress(vCompData, vTreeData, vOrigLen));
            Task.WaitAll(yTask, uTask, vTask);

            Y = yTask.Result;
            U = uTask.Result;
            V = vTask.Result;
        }

        // ToBitmap: reconstruct using 4:2:0 U/V (U/V have uvWidth * uvHeight length)
        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        public Bitmap ToBitmap()
        {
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

            try
            {
                byte* scan0 = (byte*)data.Scan0;
                int stride = data.Stride;

                // reconstruct rows in parallel
                Parallel.For(0, Height, y =>
                {
                    byte* row = scan0 + y * stride;
                    int yOffset = y * Width;
                    int uvY = y / 2;
                    int uvYOffset = uvY * uvWidth;

                    for (int x = 0; x < Width; x++)
                    {
                        int px = x;
                        int yIdx = yOffset + px;
                        int uvX = px / 2;
                        int uvIdx = uvYOffset + uvX;

                        float Yd = Y[yIdx];
                        float Ud = U[uvIdx] - 128.0f;
                        float Vd = V[uvIdx] - 128.0f;

                        // inverse BT.601 (matching forward)
                        float r = Yd + 1.402f * Vd;
                        float g = Yd - 0.344136f * Ud - 0.714136f * Vd;
                        float b = Yd + 1.772f * Ud;

                        int rI = (int)(r + 0.5f);
                        int gI = (int)(g + 0.5f);
                        int bI = (int)(b + 0.5f);

                        // clamp
                        if (rI < 0) rI = 0; else if (rI > 255) rI = 255;
                        if (gI < 0) gI = 0; else if (gI > 255) gI = 255;
                        if (bI < 0) bI = 0; else if (bI > 255) bI = 255;

                        byte* pixel = row + px * 3;
                        pixel[0] = (byte)bI;
                        pixel[1] = (byte)gI;
                        pixel[2] = (byte)rI;
                    }
                });
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            return bmp;
        }
    }
}
