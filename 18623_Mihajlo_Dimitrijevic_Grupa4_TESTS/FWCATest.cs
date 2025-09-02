using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Xunit;
using ImageServiceLibrary;
using ImageServiceLibrary.CustomFormats; // adjust if your namespace differs

namespace _18623_Mihajlo_Dimitrijevic_Grupa4_TESTS {
    public class FWGATests : IDisposable {
        // temp files created by tests
        private readonly string _tmpDir;
        private const int CHANNEL_TOLERANCE = 1; // allow ±1 per channel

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

        // Helper: compute mean luminance using same formula used in FWCA (Y = 0.299R + 0.587G + 0.114B)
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

        // Helper: assert two colors are close within tolerance
        private static void AssertColorClose(Color expected, Color actual, int tol) {
            int dr = Math.Abs(expected.R - actual.R);
            int dg = Math.Abs(expected.G - actual.G);
            int db = Math.Abs(expected.B - actual.B);

            Assert.True(dr <= tol && dg <= tol && db <= tol,
                $"Pixel mismatch >{tol}: expected ({expected.R},{expected.G},{expected.B}) actual ({actual.R},{actual.G},{actual.B}) diffs ({dr},{dg},{db})");
        }

        [Fact]
        public void SolidColor_Roundtrip_CloseToOriginal_PerChannelTolerance() {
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

            // Allow small per-channel tolerance due to chroma downsampling / rounding
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    Color a = original.GetPixel(x, y);
                    Color b = reconstructed.GetPixel(x, y);
                    AssertColorClose(a, b, CHANNEL_TOLERANCE);
                }
        }

        [Fact]
        public void InMemory_Roundtrip_FromBitmap_ToBitmap_ShouldMatchWithinTolerance() {
            int w = 16, h = 16;
            Color col = Color.FromArgb(100, 150, 200);
            using Bitmap original = CreateSolidBitmap(w, h, col);

            var fw = new FWCA();
            fw.FromBitmap(original);
            using Bitmap reconstructed = fw.ToBitmap();

            // compare pixels within tolerance
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) {
                    Color a = original.GetPixel(x, y);
                    Color b = reconstructed.GetPixel(x, y);
                    AssertColorClose(a, b, CHANNEL_TOLERANCE);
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
            Assert.Equal("FWCA", System.Text.Encoding.ASCII.GetString(magic));
            Assert.Equal(w, wRead);
            Assert.Equal(h, hRead);
            Assert.Equal((byte)1, ds); // FWCA uses 1 = 4:2:0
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
}
