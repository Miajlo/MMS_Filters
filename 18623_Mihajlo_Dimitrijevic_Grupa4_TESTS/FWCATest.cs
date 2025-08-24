using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Xunit;
using ImageServiceLibrary; // adjust if your namespace differs
using ImageServiceLibrary;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4_TESTS;
public class FWGATests : IDisposable {
    // temp files created by tests
    private readonly string _tmpDir;

    public FWGATests() {
        _tmpDir = Path.Combine(Path.GetTempPath(), "fwga_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tmpDir);
    }

    public void Dispose() {
        try {
            if (Directory.Exists(_tmpDir))
                Directory.Delete(_tmpDir, true);
        }
        catch { /* ignore cleanup errors */ }
    }

    // Helper: create a solid color bitmap
    private static Bitmap CreateSolidBitmap(int w, int h, Color c) {
        var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bmp)) {
            g.Clear(c);
        }
        return bmp;
    }

    // Helper: create a horizontal gradient (black -> white) for luminance test
    private static Bitmap CreateGradientBitmap(int w, int h) {
        var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int v = (int)Math.Round(255.0 * x / Math.Max(1, w - 1));
                var c = Color.FromArgb(v, v, v);
                bmp.SetPixel(x, y, c);
            }
        return bmp;
    }

    // Helper: compute mean luminance using same formula used in FWGA (Y = 0.299R + 0.587G + 0.114B)
    private static double MeanLuminance(Bitmap bmp) {
        double sum = 0;
        int w = bmp.Width, h = bmp.Height;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                Color c = bmp.GetPixel(x, y);
                double yVal = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                sum += yVal;
            }
        return sum / (w * h);
    }

    [Fact]
    public void SolidColor_Roundtrip_EqualsOriginal_PixelPerfect() {
        // Arrange
        int w = 16, h = 16;
        Color col = Color.FromArgb(100, 150, 200);
        using Bitmap original = CreateSolidBitmap(w, h, col);

        var fw = new FWCA();
        fw.FromBitmap(original);

        string path = Path.Combine(_tmpDir, "solid.fwca");

        // Act
        fw.Save(path);

        var fw2 = new FWCA();
        fw2.Load(path);
        using Bitmap reconstructed = fw2.ToBitmap();

        // Assert sizes equal
        Assert.Equal(w, reconstructed.Width);
        Assert.Equal(h, reconstructed.Height);

        // For a uniform color image, 4:2:0 downsampling + reconstruction should yield the same color
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                Color a = original.GetPixel(x, y);
                Color b = reconstructed.GetPixel(x, y);
                Assert.Equal(a.R, b.R);
                Assert.Equal(a.G, b.G);
                Assert.Equal(a.B, b.B);
            }
    }


    [Fact]
    public void InMemory_Roundtrip_FromBitmap_ToBitmap_ShouldMatchOriginal() {
        int w = 16, h = 16;
        Color col = Color.FromArgb(100, 150, 200);
        using Bitmap original = CreateSolidBitmap(w, h, col);

        var fw = new FWCA();
        fw.FromBitmap(original);
        using Bitmap reconstructed = fw.ToBitmap();

        // compare pixels
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                Color a = original.GetPixel(x, y);
                Color b = reconstructed.GetPixel(x, y);
                Assert.Equal(a.R, b.R);
                Assert.Equal(a.G, b.G);
                Assert.Equal(a.B, b.B);
            }
    }

    [Fact]
    public void Save_WritesHeaderAndDimensions_CanBeReadDirectly() {
        // Arrange: odd-sized image to exercise uv sizing
        int w = 13, h = 11;
        using Bitmap original = CreateSolidBitmap(w, h, Color.FromArgb(10, 20, 30));
        var fw = new FWCA();
        fw.FromBitmap(original);

        string path = Path.Combine(_tmpDir, "header_test.fwca");
        fw.Save(path);

        // Act: open file and read header directly using BinaryReader (same layout as Save)
        using var fs = File.OpenRead(path);
        using var br = new BinaryReader(fs);
        byte[] magic = br.ReadBytes(4);
        int wRead = br.ReadInt32();
        int hRead = br.ReadInt32();
        byte ds = br.ReadByte(); // downsampling mode

        // Assert
        Assert.Equal("MYIM", System.Text.Encoding.ASCII.GetString(magic));
        Assert.Equal(w, wRead);
        Assert.Equal(h, hRead);
        Assert.Equal((byte)1, ds); // your class uses 1 = 4:2:0
    }

    [Fact]
    public void Gradient_Roundtrip_MeanLuminanceWithinTolerance() {
        // Arrange
        int w = 128, h = 32;
        using Bitmap original = CreateGradientBitmap(w, h);

        var fw = new FWCA();
        fw.FromBitmap(original);

        string path = Path.Combine(_tmpDir, "gradient.fwca");
        fw.Save(path);

        var fw2 = new FWCA();
        fw2.Load(path);
        using Bitmap reconstructed = fw2.ToBitmap();

        // Act
        double meanOrig = MeanLuminance(original);
        double meanRec = MeanLuminance(reconstructed);
        double diff = Math.Abs(meanOrig - meanRec);

        // Assert: because downsampling is lossy, allow small tolerance (2.0 luminance units)
        Assert.True(diff <= 2.0, $"mean luminance diff too large: {diff}");
    }
}


