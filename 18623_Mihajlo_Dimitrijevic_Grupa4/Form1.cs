using ImageServiceLibrary;
using System.Drawing.Imaging;
using ImageServiceLibrary.Operations;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
public partial class Form1 : Form {
    private UndoRedoManager? undoRedoManager;

    private UndoRedoManager UndoRedoManager {
        get => undoRedoManager ?? throw new InvalidOperationException("UndoRedoManager is not initialized.");
        set {
            if (undoRedoManager != null) throw new InvalidOperationException("UndoRedoManager can only be set once.");
            undoRedoManager = value;
        }
    }
    public Form1() {
        InitializeComponent();
        btnUndo.Enabled = false;
        btnRedo.Enabled = false;

    }

    Bitmap workingImage;
    private readonly string[] allowedExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif"];
    private void pbxWorkArea_Click(object sender, EventArgs e) {
        using OpenFileDialog ofd = new();

        if (ofd.ShowDialog() == DialogResult.OK) {
            LoadImage(ofd.FileName);

        }
    }

    public void InitUndoRedoManager(Bitmap image) {
        UndoRedoManager = new(image);
        UndoRedoManager.StateChanged += UndoRedoManager_StateChanged;
    }

    private bool IsImageFile(string path) {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return allowedExtensions.Contains(ext);
    }

    private void LoadImage(string filePath) {
        if (!File.Exists(filePath)) {
            MessageBox.Show("File does not exist.");
            return;
        }

        if (!IsImageFile(filePath)) {
            MessageBox.Show("Unsupported image format.");
            return;
        }

        try {
            var img = new Bitmap(filePath);
            workingImage = img;
            InitUndoRedoManager(img);
            pbxWorkArea.Image = workingImage;
        }
        catch (Exception ex) {
            MessageBox.Show("Failed to load image: " + ex.Message);
        }
    }

    private void btnSharpen_Click(object sender, EventArgs e) {
        if (pbxWorkArea.Image == null)
            return;

        if (undoRedoManager == null)
            return;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        var pixelateOp = new Sharpen(undoRedoManager.CurrentImage, 7, 9);
        undoRedoManager?.ExecuteOperation(pixelateOp);

        sw.Stop();
        MessageBox.Show($"Elapsed: {sw.Elapsed.TotalMilliseconds}");

        // Dispose old PictureBox image and assign new one
        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = (Bitmap)undoRedoManager!.CurrentImage.Clone();
    }

    private void btnPixelate_Click(object sender, EventArgs e) {
        if (pbxWorkArea.Image == null)
            return;

        if (undoRedoManager == null)
            return;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        var pixelateOp = new Pixelate(undoRedoManager.CurrentImage, 3);
        undoRedoManager?.ExecuteOperation(pixelateOp);

        sw.Stop();
        MessageBox.Show($"Elapsed: {sw.Elapsed.TotalMilliseconds}");

        // Dispose old PictureBox image and assign new one
        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = (Bitmap)undoRedoManager.CurrentImage.Clone();

        // Update workingImage reference if needed
    }

    private void btnKuwahara_Click(object sender, EventArgs e) {
        if (pbxWorkArea.Image == null)
            return;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        workingImage = KuwaharaFilter(workingImage);

        sw.Stop();
        MessageBox.Show($"Ellapsed: {sw.Elapsed.TotalMilliseconds}");

        pbxWorkArea.Image = workingImage;
    }



    public static unsafe Bitmap KuwaharaFilter(Bitmap source) {
        int width = source.Width;
        int height = source.Height;

        Bitmap result = new Bitmap(width, height, source.PixelFormat);

        Rectangle rect = new Rectangle(0, 0, width, height);
        BitmapData srcData = source.LockBits(rect, ImageLockMode.ReadOnly, source.PixelFormat);
        BitmapData dstData = result.LockBits(rect, ImageLockMode.WriteOnly, source.PixelFormat);

        int bytesPerPixel = Image.GetPixelFormatSize(source.PixelFormat) / 8;
        int stride = srcData.Stride;

        byte* srcPtr = (byte*)srcData.Scan0;
        byte* dstPtr = (byte*)dstData.Scan0;

        for (int y = 1; y < height - 1; y++) {
            for (int x = 1; x < width - 1; x++) {
                // Define 4 regions (quadrants) around (x,y)
                // Each region has 4 pixels (except edges, but ignoring for simplicity)

                // Coordinates of quadrants relative to (x,y):
                // Q1: top-left:     (x-1,y-1), (x,y-1), (x-1,y), (x,y)
                // Q2: top-right:    (x,y-1), (x+1,y-1), (x,y), (x+1,y)
                // Q3: bottom-left:  (x-1,y), (x,y), (x-1,y+1), (x,y+1)
                // Q4: bottom-right: (x,y), (x+1,y), (x,y+1), (x+1,y+1)

                // For each quadrant, compute mean and variance of R,G,B separately

                // Struct to hold sum and sum of squares
                void ComputeMeanVariance(byte* pixels, int[] offsets, out double meanR, out double meanG, out double meanB, out double var) {
                    double sumR = 0, sumG = 0, sumB = 0;
                    double sumR2 = 0, sumG2 = 0, sumB2 = 0;
                    int n = offsets.Length / bytesPerPixel;

                    for (int i = 0; i < offsets.Length; i += bytesPerPixel) {
                        byte b = pixels[offsets[i]];
                        byte g = pixels[offsets[i] + 1];
                        byte r = pixels[offsets[i] + 2];

                        sumR += r;
                        sumG += g;
                        sumB += b;

                        sumR2 += r * r;
                        sumG2 += g * g;
                        sumB2 += b * b;
                    }

                    meanR = sumR / n;
                    meanG = sumG / n;
                    meanB = sumB / n;

                    double varR = sumR2 / n - meanR * meanR;
                    double varG = sumG2 / n - meanG * meanG;
                    double varB = sumB2 / n - meanB * meanB;

                    var = varR + varG + varB; // total variance
                }

                // Get base pointer for current row
                byte* basePtr = srcPtr + y * stride + x * bytesPerPixel;

                int[] q1Offsets = {
                -stride - bytesPerPixel,  // (x-1,y-1)
                -stride,                  // (x,y-1)
                -bytesPerPixel,           // (x-1,y)
                0                        // (x,y)
            };

                int[] q2Offsets = {
                -stride,                  // (x,y-1)
                -stride + bytesPerPixel,  // (x+1,y-1)
                0,                        // (x,y)
                bytesPerPixel             // (x+1,y)
            };

                int[] q3Offsets = {
                -bytesPerPixel,           // (x-1,y)
                0,                        // (x,y)
                stride - bytesPerPixel,   // (x-1,y+1)
                stride                    // (x,y+1)
            };

                int[] q4Offsets = {
                0,                        // (x,y)
                bytesPerPixel,            // (x+1,y)
                stride,                   // (x,y+1)
                stride + bytesPerPixel    // (x+1,y+1)
            };

                ComputeMeanVariance(basePtr, q1Offsets, out double meanR1, out double meanG1, out double meanB1, out double var1);
                ComputeMeanVariance(basePtr, q2Offsets, out double meanR2, out double meanG2, out double meanB2, out double var2);
                ComputeMeanVariance(basePtr, q3Offsets, out double meanR3, out double meanG3, out double meanB3, out double var3);
                ComputeMeanVariance(basePtr, q4Offsets, out double meanR4, out double meanG4, out double meanB4, out double var4);

                // Find quadrant with minimum variance
                double minVar = var1;
                double meanR = meanR1, meanG = meanG1, meanB = meanB1;

                if (var2 < minVar) {
                    minVar = var2;
                    meanR = meanR2; meanG = meanG2; meanB = meanB2;
                }
                if (var3 < minVar) {
                    minVar = var3;
                    meanR = meanR3; meanG = meanG3; meanB = meanB3;
                }
                if (var4 < minVar) {
                    minVar = var4;
                    meanR = meanR4; meanG = meanG4; meanB = meanB4;
                }

                byte* dstPixel = dstPtr + y * stride + x * bytesPerPixel;
                dstPixel[0] = (byte)Math.Clamp(meanB, 0, 255);
                dstPixel[1] = (byte)Math.Clamp(meanG, 0, 255);
                dstPixel[2] = (byte)Math.Clamp(meanR, 0, 255);
            }
        }

        source.UnlockBits(srcData);
        result.UnlockBits(dstData);

        return result;
    }


    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        btnUndo.Enabled = UndoRedoManager.CanUndo;
        btnRedo.Enabled = UndoRedoManager.CanRedo;
    }

    private void btnUndo_Click(object sender, EventArgs e) {
        if (undoRedoManager == null)
            return;

        if (!undoRedoManager.CanUndo)
            return;

        undoRedoManager.Undo();

        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = (Bitmap)undoRedoManager.CurrentImage.Clone();
    }
    //108MB
    private void btnRedo_Click(object sender, EventArgs e) {
        if (undoRedoManager == null)
            return;

        if (!undoRedoManager.CanRedo)
            return;

        undoRedoManager.Redo();

        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = (Bitmap)undoRedoManager.CurrentImage.Clone();
    }
}

