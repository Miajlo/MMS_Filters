using ImageServiceLibrary;
using System.Drawing.Imaging;
using ImageServiceLibrary.Operations;
using Microsoft.VisualBasic.ApplicationServices;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
public partial class Form1 : Form {
    private StateManager stateManager;

    public Form1() {
        InitializeComponent();
        btnUndo.Enabled = false;
        btnRedo.Enabled = false;


    }

    Bitmap workingImage;
    private readonly string[] allowedExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif", "cif"];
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

                    stateManager.SaveCurrentImage(filePath);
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

        stateManager.ExecuteSharpen();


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

        stateManager.ExecutePixelate();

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


    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        btnUndo.Enabled = stateManager!.CanUndo;
        btnRedo.Enabled = stateManager!.CanRedo;
    }

    private void btnUndo_Click(object sender, EventArgs e) {

        if (!stateManager.CanUndo)
            return;

        stateManager.Undo();

        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);
    }
    //108MB
    private void btnRedo_Click(object sender, EventArgs e) {
        if (!stateManager.CanRedo)
            return;

        stateManager.Redo();

        pbxWorkArea.Image?.Dispose();
        pbxWorkArea.Image = NativeCopy.FastClone24bpp(stateManager.CurrentImage);
    }

    private void button1_Click(object sender, EventArgs e) {
        if(stateManager == null || stateManager.CurrentImage == null) {
            var customImgFormat = new CustomImageFormat();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            customImgFormat.Load("C:/Users/Mihajlo/OneDrive/Documents/Kodovi/MMS/TestSlike/img.fwca");
            sw.Stop();
            MessageBox.Show($"Ellapsed: {sw.Elapsed.TotalMilliseconds}");
            stateManager = new(customImgFormat.ToBitmap(), "C:/Users/Mihajlo/OneDrive/Documents/Kodovi/MMS/TestSlike/img.fwca");
            pbxWorkArea.Image = stateManager.CurrentImage;
            return;
        }


        var currentCustom = new CustomImageFormat();
        currentCustom.FromBitmap(stateManager.CurrentImage);
        var sw1 = System.Diagnostics.Stopwatch.StartNew();
        
        currentCustom.Save("C:/Users/Mihajlo/OneDrive/Documents/Kodovi/MMS/TestSlike/img.fwca");

        sw1.Stop();
        MessageBox.Show($"Ellapsed: {sw1.Elapsed.TotalMilliseconds}");
    }
}

