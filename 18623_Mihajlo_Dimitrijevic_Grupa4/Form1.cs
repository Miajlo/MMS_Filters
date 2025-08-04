using ImageServiceLibrary;
using System.Drawing.Imaging;
using ImageServiceLibrary.Operations;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
public partial class Form1 : Form {
    private  StateManager stateManager;

    public Form1() {
        InitializeComponent();
        btnUndo.Enabled = false;
        btnRedo.Enabled = false;
        
    }

    Bitmap workingImage;
    private readonly string[] allowedExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif"];
    private void pbxWorkArea_Click(object sender, EventArgs e) {
        if (stateManager?.Dirty == true) {
            var result = MessageBox.Show(
                "Do you want to save changes to the file?",
                "Save File",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes) {
                using SaveFileDialog sfd = new();
                if (sfd.ShowDialog() == DialogResult.OK) {
                    string filePath = sfd.FileName;
                    string ext = Path.GetExtension(filePath);

                    stateManager.SaveCurrentImage(filePath, GetImageFormatFromExtension(ext));
                }
            }
        }

        using OpenFileDialog ofd = new();
        if (ofd.ShowDialog() == DialogResult.OK) {
            LoadImage(ofd.FileName);
        }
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

            if (stateManager == null) {
                // First-time initialization of StateManager with image and path
                stateManager = new StateManager(img, filePath);
                stateManager.StateChanged += UndoRedoManager_StateChanged;
            }
            else {
                // Reset current image & undo/redo inside StateManager
                stateManager.SetCurrentImage(img, filePath);
            }

            // Update PictureBox with a clone of the current image
            pbxWorkArea.Image?.Dispose();
            pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);

            // Update Undo/Redo buttons
            btnUndo.Enabled = stateManager.CanUndo;
            btnRedo.Enabled = stateManager.CanRedo;
        }
        catch (Exception ex) {
            MessageBox.Show("Failed to load image: " + ex.Message);
        }
    }

    private void btnSharpen_Click(object sender, EventArgs e) {
        if (pbxWorkArea.Image == null)
            return;



        var sw = System.Diagnostics.Stopwatch.StartNew();

        var pixelateOp = new Sharpen(stateManager.CurrentImage, 3, 5);
        stateManager.undoRedoManager?.ExecuteOperation(pixelateOp);
        

        sw.Stop();
        MessageBox.Show($"Elapsed: {sw.Elapsed.TotalMilliseconds}");

        // Dispose old PictureBox image and assign new one
        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);
    }
    private void btnPixelate_Click(object sender, EventArgs e) {
        if (pbxWorkArea.Image == null)
            return;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        var pixelateOp = new Pixelate(stateManager.CurrentImage,3);
        stateManager.undoRedoManager?.ExecuteOperation(pixelateOp);

        sw.Stop();
        MessageBox.Show($"Elapsed: {sw.Elapsed.TotalMilliseconds}");

        // Dispose old PictureBox image and assign new one
        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);

        // Update workingImage reference if needed
    }

    private void btnKuwahara_Click(object sender, EventArgs e) {
        if (pbxWorkArea.Image == null)
            return;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        //workingImage = KuwaharaFilter(workingImage);

        sw.Stop();
        MessageBox.Show($"Ellapsed: {sw.Elapsed.TotalMilliseconds}");

        pbxWorkArea.Image = workingImage;
    }



    ImageFormat GetImageFormatFromExtension(string ext) {
        ext = ext.ToLowerInvariant();
        return ext switch {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".png" => ImageFormat.Png,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            ".tiff" or ".tif" => ImageFormat.Tiff,
            _ => ImageFormat.Png // default fallback
        };
    }


    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        btnUndo.Enabled = stateManager.undoRedoManager!.CanUndo;
        btnRedo.Enabled = stateManager.undoRedoManager!.CanRedo;
    }

    private void btnUndo_Click(object sender, EventArgs e) {

        if (!stateManager.undoRedoManager!.CanUndo)
            return;

        stateManager.UndoOperation();

        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);
    }
    //108MB
    private void btnRedo_Click(object sender, EventArgs e) {
        if (!stateManager.undoRedoManager!.CanRedo)
            return;

        stateManager.RedoOperation();

        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);
    }
}

