using ImageServiceLibrary.Interfaces;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection.PortableExecutable;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace ImageServiceLibrary;

public unsafe class CustomImageFormat : ICustomImageFormat {
    private const string Magic = "FWCA"; // 4 bytes magic number
    private const byte DownsamplingMode = 1; // 1 = 4:2:0

    public int Width { get; private set; }
    public int Height { get; private set; }

    public string Extension => "fwca";

    private byte[] Y;
    private byte[] U;
    private byte[] V;

    public CustomImageFormat() {
        Y = U = V = null!;
    }

    public CustomImageFormat(Bitmap bmp) {
        FromBitmap(bmp);
    }
    [MemberNotNull(nameof(Y), nameof(U), nameof(V))]
    public void FromBitmap(Bitmap bmp) {
        Width = bmp.Width;
        Height = bmp.Height;

        var rectangle = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var sourceData= bmp.LockBits(rectangle, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);

        int uvWidth = (Width + 1) / 2;
        int uvHeight= (Height + 1) / 2;

        Y = new byte[Width * Height];
        U = new byte[uvWidth * uvHeight];
        V = new byte[uvWidth * uvHeight];

        try {
            int sourceStride = sourceData.Stride;
            int rowBytes = Math.Abs(sourceStride);
            byte* scan0 = (byte*)sourceData.Scan0;

            for(int y = 0; y < Height; ++y) {
                byte* row = scan0 + y * sourceStride;

                for(int x = 0; x < Width; ++x) {
                    int x3 = x * 3;

                    byte b = row[x3];
                    byte g = row[x3 + 1];
                    byte r = row[x3 + 2];

                    double yVal = 0.299 * r + 0.587 * g + 0.114 * b;
                    double uVal = -0.14713 * r - 0.28886 * g + 0.436 * b + 128;
                    double vVal = 0.615 * r - 0.51499 * g - 0.10001 * b + 128;

                    Y[y * Width + x] = (byte)Math.Clamp(yVal, 0, 255);

                    if((x & 2) == 0 && (y & 2) == 0) {
                        int idx = (y / 2) * uvWidth + (x / 2);
                        U[idx] = (byte)Math.Clamp(uVal, 0, 255);
                        V[idx] = (byte)Math.Clamp(vVal, 0, 255);
                    } 
                }
            }
        }
        catch {

        }
        finally {
            bmp.UnlockBits(sourceData);
        }
    }

    public void Save(string filename) {
        HuffmanNode yTree = null!;
        HuffmanNode uTree = null!;
        HuffmanNode vTree = null!;

        byte[] compressedY = null!;
        byte[] compressedU = null!;
        byte[] compressedV = null!;

        // 1️⃣ Compress in parallel
        var taskY = Task.Run(() => compressedY = HuffmanNode.Compress(Y, out yTree));
        var taskU = Task.Run(() => compressedU = HuffmanNode.Compress(U, out uTree));
        var taskV = Task.Run(() => compressedV = HuffmanNode.Compress(V, out vTree));

        Task.WaitAll(taskY, taskU, taskV);

        using var fs = new FileStream(filename, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        int uvHeight = (Height + 1) / 2;
        int uvWidth = (Width + 1) / 2;

        bw.Write(Magic);
        bw.Write(Width);
        bw.Write(Height);
        bw.Write(uvWidth);
        bw.Write(uvHeight);

        void WriteTree(HuffmanNode root) {
            var frequencies = new Dictionary<byte, int>();
            void Count(HuffmanNode node) {
                if (node == null) return;
                if (node.IsLeaf)
                    frequencies[node.Symbol] = node.Frequency;
                Count(node!.Left!);
                Count(node!.Right!);
            }
            Count(root);

            bw.Write(frequencies.Count);
            foreach (var kv in frequencies) {
                bw.Write(kv.Key);
                bw.Write(kv.Value);
            }
        }

        WriteTree(yTree);
        WriteTree(uTree);
        WriteTree(vTree);

        
        bw.Write(compressedY.Length);
        bw.Write(compressedY);

        bw.Write(compressedU.Length);
        bw.Write(compressedU);

        bw.Write(compressedV.Length);
        bw.Write(compressedV);
    }

    public void Load(string filename) {
        
    }

    public Bitmap ToBitmap() {
        Bitmap result = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);


        try {
            byte* scan0 = (byte*)data.Scan0;

            int uvWidth = (Width + 1) / 2;

            for(int y = 0; y < Height; ++y) {
                byte* row = scan0 + y * data.Stride;
                int uvY = y / 2;

                for(int x = 0; x < Width; ++x) {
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

                    int x3 = x*3;

                    row[x3] = (byte)b;
                    row[x3 + 1] = (byte)g;
                    row[x3 + 2] = (byte)r;

                }
            }
        }
        finally {
            result.UnlockBits(data);
        }

        return result;
    }
}
