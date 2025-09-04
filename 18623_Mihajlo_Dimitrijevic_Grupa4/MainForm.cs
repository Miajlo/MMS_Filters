using ImageServiceLibrary.Models;
using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
using ImageServiceLibrary.Core;
using ImageServiceLibrary.Utils;
using ImageServiceLibrary.Extensions;
using System.Diagnostics;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
public partial class MainForm : Form {
    private readonly StateManager _stateManager;
    private readonly StatusManager _statusManager;
    private readonly ToolTip _toolTip;

    public MainForm() {
        InitializeComponent();
        this.FormClosing += Main_FormClosing;
        btnUndo.Enabled = false;
        btnRedo.Enabled = false;
        _stateManager = new();
        _stateManager.StateChanged += UndoRedoManager_StateChanged;
        KeyPreview = true; // Important to capture key events at the form level
        KeyDown += MainForm_KeyDown;

        _statusManager = new(this);

        _toolTip = new();

        InitToolTips();
    }

    public void InitToolTips() {
        _toolTip.SetToolTip(btnUndo, "Undo the last operation (Ctrl+Z)");
        _toolTip.SetToolTip(btnRedo, "Redo the last undone operation (Ctrl+Y)");
        _toolTip.SetToolTip(btnOpenFile, "Open file(Ctrl+O)");
        _toolTip.SetToolTip(btnSave, "Save file(Ctrl+S)");
        _toolTip.SetToolTip(btnSaveAs, "Save file as(Ctrl+Shift+S)");
        _toolTip.SetToolTip(btnOptions, "Open options");
        _toolTip.SetToolTip(btnKuwahara, "Apply Kuwahara(Ctrl+K)");
        _toolTip.SetToolTip(btnSharpen, "Apply Sharpen(Ctrl+H)");
        _toolTip.SetToolTip(btnContrast, "Apply Contrast(Ctrl+C)");
        _toolTip.SetToolTip(btnPixelate, "Apply Pixelate(Ctrl+P)");
    }

    private void EmptyWorkspaceHandler(object sender, PaintEventArgs e) {
        var pb = (PictureBox)sender;

        // If no image is set, draw placeholder text
        if (pb.Image == null) {
            string placeholder = "Click to open image";
            using (Font font = new Font("Segoe UI", 12, FontStyle.Italic))
            using (Brush brush = new SolidBrush(Color.Gray)) {
                SizeF textSize = e.Graphics.MeasureString(placeholder, font);
                float x = (pb.Width - textSize.Width) / 2;
                float y = (pb.Height - textSize.Height) / 2;
                e.Graphics.DrawString(placeholder, font, brush, x, y);
            }
        }
    }

    private void pbxWorkArea_Click(object sender, MouseEventArgs e) {
        var pb = (PictureBox)sender;

        if (e.Button == MouseButtons.Left && ModifierKeys == Keys.Control)
            RemoveImage();

        else if (e.Button == MouseButtons.Left) {
            LoadImageInteractive();

        }
    }

    private void RemoveImage() {
        CheckUnsavedChanges("REMOVE_IMAGE");

        var sw = Stopwatch.StartNew();
        Result operationResult = Result.SUCCESS;
        string description = "Image removed successfully.";

        try {
            if (!_stateManager.ImageLoaded) {
                operationResult = Result.ERROR;
                description = "No image loaded, manager disposed.";
                return;
            }

            _stateManager.Dispose(); // disposes the bitmap but keeps the manager

            description = _stateManager.ImagePath;

            pbxWorkArea.Image?.Dispose();
            pbxWorkArea.Image = null;

            btnUndo.Enabled = false;
            btnRedo.Enabled = false;

            pbxWorkArea.Invalidate(); // show placeholder text
        }
        catch (Exception ex) {
            operationResult = Result.ERROR;
            description = $"Exception: {ex.Message}";
        }
        finally {
            sw.Stop();
            var log = new OperationLog(
                "REMOVE_IMAGE",
                operationResult,
                sw.Elapsed,
                description
            );
            _statusManager.Enqueue(log);
        }
    }

    private void CheckUnsavedChanges(string opertation) {
        var sw = Stopwatch.StartNew();
        Result result = Result.ERROR;
        string information = "-";

        try {
            if (!_stateManager.Dirty) {
                result = Result.SUCCESS;
                information = "No unsaved changes";
                return;
            }

            var dialogResult = MessageBox.Show(
                "Do you want to save changes to the file?",
                "Save File",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            string currentFilePath = _stateManager?.ImagePath ?? "Untitled";

            if (dialogResult == DialogResult.Yes) {
                SaveCurrentImageAs();
                result = Result.SUCCESS;
                information = $"Changes saved to: {currentFilePath}";
            }
            else {
                result = Result.WARNING;
                information = $"Unsaved changes discarded - File: {currentFilePath}";
            }
        }
        catch (Exception ex) {
            result = Result.ERROR;
            string currentFilePath = _stateManager?.ImagePath ?? "Untitled";
            information = $"Failed to save changes to: {currentFilePath} - {ex.Message}";
        }
        finally {
            sw.Stop();
            var log = new OperationLog($"CHECK_CHANGES_{opertation}",
                                       result,
                                       sw.Elapsed,
                                       information);

            _statusManager.Enqueue(log);
        }
    }

    private void LoadImageInteractive() {
        if (_stateManager?.Dirty == true) {
            var result = MessageBox.Show(
                "Do you want to save changes to the file?",
                "Save File",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
                SaveCurrentImageAs();
        }

        using OpenFileDialog ofd = new();
        ofd.Filter = ImageUtils.GetFileDialogFilter();
        if (ofd.ShowDialog() == DialogResult.OK)
            LoadImage(ofd.FileName); // your existing load method
    }

    private void LoadImage(string filePath) {
        CheckUnsavedChanges("LOAD_IMAGE");

        var sw = Stopwatch.StartNew();
        Result result = Result.SUCCESS;
        string description = "-";

        try {
            if (_stateManager.ImageLoaded)
                _stateManager.Dispose();
            _stateManager.LoadImage(filePath);

            pbxWorkArea.Image?.Dispose();
            pbxWorkArea.Image = _stateManager.CurrentImage;

            description = filePath;

            btnUndo.Enabled = _stateManager.CanUndo;
            btnRedo.Enabled = _stateManager.CanRedo;
        }
        catch (Exception ex) {
            result = Result.ERROR;
            description = ex.Message;
        }
        finally {
            sw.Stop();
            var log = new OperationLog("LOAD FILE", result, sw.Elapsed, description);
            _statusManager.Enqueue(log);
        }
    }

    private void btnSharpen_Click(object sender, EventArgs e) => ExecuteFilter(FilterType.SHARPEN);

    private void btnPixelate_Click(object sender, EventArgs e) => ExecuteFilter(FilterType.PIXELATE);

    private void btnKuwahara_Click(object sender, EventArgs e) => ExecuteFilter(FilterType.KUWAHARA);

    private void btnContrast_Click(object sender, EventArgs e) => ExecuteFilter(FilterType.CONTRAST);

    private void ExecuteFilter(FilterType type) {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Result operationResult = Result.SUCCESS;
        string description = "-";

        try {
            if (!_stateManager.ImageLoaded) {
                operationResult = Result.ERROR;
                description = "No image loaded";
                return; // skip execution
            }

            _stateManager.ExecuteOperation(type);

            // Update picture box
            var oldImage = pbxWorkArea.Image;
            pbxWorkArea.Image = _stateManager.CurrentImage;
            oldImage?.Dispose();
        }
        catch(PixelSizeException pse) {
            operationResult = Result.ERROR;
            description = pse.Message;
            
        }
        catch (Exception ex) {
            operationResult = Result.ERROR;
            description = ex.Message; // optional: include more details
        }
        finally {
            sw.Stop();
            _statusManager.Enqueue(new OperationLog(
                type.ToString(),
                operationResult,
                sw.Elapsed,
                description
            ));
        }
    }

    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        btnUndo.Enabled = _stateManager!.CanUndo;
        btnRedo.Enabled = _stateManager!.CanRedo;
        btnPixelate.Enabled = _stateManager!.CanPixelate;
    }

    private void btnUndo_Click(object sender, EventArgs e) => UndoOperation();
    //108MB
    private void btnRedo_Click(object sender, EventArgs e) => RedoOperation();

    private void UndoOperation() {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Result operationResult = Result.SUCCESS;
        string description = "-";

        try {
            if (!_stateManager.CanUndo) {
                operationResult = Result.ERROR;
                description = "CANNOT UNDO";
                return;
            }

            _stateManager.Undo();

            if (!btnPixelate.Enabled)
                btnPixelate.Enabled = true;

            pbxWorkArea.Image?.Dispose();
            pbxWorkArea.Image = _stateManager.CurrentImage;
        }
        catch (Exception ex) {
            operationResult = Result.ERROR;
            description = ex.Message; // Optionally add more details
        }
        finally {
            sw.Stop();
            var log = new OperationLog(
                "UNDO",
                operationResult,
                sw.Elapsed,
                description
            );
            _statusManager.Enqueue(log);
        }
    }

    private void RedoOperation() {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Result operationResult = Result.SUCCESS;
        string description = "-";

        try {
            if (!_stateManager.CanRedo) {
                operationResult = Result.ERROR;
                description = "CANNOT REDO";
                return;
            }

            _stateManager.Redo();

            pbxWorkArea.Image?.Dispose();
            pbxWorkArea.Image = _stateManager.CurrentImage;
        }
        catch (Exception ex) {
            operationResult = Result.ERROR;
            description = ex.Message; // Optionally add more details
        }
        finally {
            sw.Stop();
            var log = new OperationLog(
                "REDO",
                operationResult,
                sw.Elapsed,
                description
            );
            _statusManager.Enqueue(log);
        }
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e) {
        if (sender is null)
            return;

        if (e.Control && e.Shift && e.KeyCode == Keys.S) {
            SaveCurrentImageAs(); // Ctrl+Shift+S
            return; // exit so it doesn’t trigger the next switch
        }

        // Then handle other Ctrl shortcuts
        if (e.Control) {
            switch (e.KeyCode) {
                case Keys.S:
                    SaveImageInteractive(); // Ctrl+S
                    break;
                case Keys.O:
                    LoadImageInteractive();
                    break;
                case Keys.R:
                    RemoveImage();
                    break;
                case Keys.K:
                    ExecuteFilter(FilterType.KUWAHARA);
                    break;
                case Keys.C:
                    ExecuteFilter(FilterType.CONTRAST);
                    break;
                case Keys.P:
                    ExecuteFilter(FilterType.PIXELATE);
                    break;
                case Keys.H:
                    ExecuteFilter(FilterType.SHARPEN);
                    break;
                case Keys.Z:
                    UndoOperation();
                    break;
                case Keys.Y:
                    RedoOperation();
                    break;
                default:
                    break;
                    // Add more Ctrl-only shortcuts here
            }
        }
    }

    private void SaveImageInteractive() {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Result operationResult = Result.SUCCESS;
        string description = "-";

        try {
            if (!_stateManager.ImageLoaded) {
                operationResult = Result.ERROR;
                description = "IMAGE NOT LOADED";
                return;
            }

            _stateManager.SaveCurrentImage();
            description = _stateManager.ImagePath;
        }
        catch (Exception ex) {
            operationResult = Result.ERROR;
            description = ex.Message; // Optionally add more details
        }
        finally {
            sw.Stop();
            var log = new OperationLog(
                "SAVE FILE",
                operationResult,
                sw.Elapsed,
                description
            );
            _statusManager.Enqueue(log);
        }
    }

    private void btnSave_Click(object sender, EventArgs e) {
        SaveImageInteractive();
    }

    private void SaveCurrentImageAs() {
        using SaveFileDialog sfd = new();        
        sfd.Filter = ImageUtils.GetFileDialogFilter();
        if (sfd.ShowDialog() != DialogResult.OK) {
            var log = new OperationLog(
                    "SAVE FILE",
                    Result.SUCCESS,
                    TimeSpan.Zero,
                    "User cancelled save"
            );
            _statusManager.Enqueue(log);
            return;
        }
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Result operationResult = Result.SUCCESS;
        string description = "-";

        try {
            bool fileExists = File.Exists(sfd.FileName);

            _stateManager.SaveAsCurrentImage(sfd.FileName);
            description = sfd.FileName;
            // If file already existed, mark as warning
            if (fileExists)
                operationResult = Result.WARNING;
        }
        catch (Exception ex) {
            operationResult = Result.ERROR;
            description = ex.Message; // Optionally add more details
        }
        finally {
            sw.Stop();
            var log = new OperationLog(
                "SAVE FILE",
                operationResult,
                sw.Elapsed,
                description
            );
            _statusManager.Enqueue(log);
        }
    }
    private void btnSaveAs_Click(object sender, EventArgs e) 
        => SaveCurrentImageAs();
    

    private void btnOpenFile_Click(object sender, EventArgs e) {
        LoadImageInteractive();
    }



    private void btnOptions_Click(object sender, EventArgs e) {
        using var optionsForm = new SettingsForm(_stateManager.FilterSettings);

        // Show modal settings dialog
        if (optionsForm.ShowDialog() != DialogResult.OK)
            return;

        // Get updated settings and any validation logs
        var settings = optionsForm.PreviousSettings;
        var logs = optionsForm.GetLogs;

        // If there are validation errors, store them and notify
        if (logs != null && logs.Count > 0) {
            _statusManager.AddToHistory(logs);
            _statusManager.Enqueue(new OperationLog(
                "UPDATE_SETTINGS",
                Result.ERROR,
                TimeSpan.Zero,
                "Invalid settings detected"
            ));
            return; // Stop further processing
        }

        // No errors, update filter settings and show success
        _stateManager.SetNewFilterOptions(settings);
        _statusManager.Enqueue(new OperationLog(
            "UPDATE_SETTINGS",
            Result.SUCCESS,
            TimeSpan.Zero,
            "Settings updated successfully"
        ));
    }

    private void Main_FormClosing(object? sender, FormClosingEventArgs e) {
        if (sender is null)
            return;
        _statusManager.SaveLogsToJson();
    }
}

