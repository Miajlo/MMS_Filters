using ImageServiceLibrary.Models;
using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
using ImageServiceLibrary.Core;
using ImageServiceLibrary.Utils;
using ImageServiceLibrary.Extensions;
using System.Diagnostics;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4;

/// <summary>
/// The main application form for image processing.
/// Manages state, status updates, undo/redo functionality, and UI tooltips.
/// </summary>
public partial class MainForm : Form {
    private readonly StateManager _stateManager;
    private readonly StatusManager _statusManager;
    private readonly ToolTip _toolTip;
    #region SETUP

    /// <summary>
    /// Initializes a new instance of the <see cref="MainForm"/> class.
    /// Sets up the state manager, status manager, undo/redo buttons, key preview, and tooltips.
    /// </summary>
    public MainForm() {
        InitializeComponent();
        FormClosing += Main_FormClosing;
        btnUndo.Enabled = false;
        btnRedo.Enabled = false;
        _stateManager = new StateManager();
        _stateManager.StateChanged += UndoRedoManager_StateChanged;
        KeyPreview = true; // Important to capture key events at the form level
        _statusManager = new StatusManager(this);
        
        _toolTip = new ToolTip();

        InitToolTips();  
    }

    private void InitToolTips() {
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
    #endregion

    #region UI_HANDLES
    private void btnSharpen_Click(object sender, EventArgs e) => ExecuteFilter(AppOperation.SHARPEN_FILTER);

    private void btnPixelate_Click(object sender, EventArgs e) => ExecuteFilter(AppOperation.PIXELATE_FILTER);

    private void btnKuwahara_Click(object sender, EventArgs e) => ExecuteFilter(AppOperation.KUWAHARA_FILTER);

    private void btnContrast_Click(object sender, EventArgs e) => ExecuteFilter(AppOperation.CONTRAST_FILTER);
    private void btnUndo_Click(object sender, EventArgs e) => UndoOperation();
    //108MB
    private void btnRedo_Click(object sender, EventArgs e) => RedoOperation();

    private void pbxWorkArea_Click(object sender, MouseEventArgs e) {
        if (e.Button == MouseButtons.Left && ModifierKeys == Keys.Control)
            RemoveImage();

        else if (e.Button == MouseButtons.Left)
            LoadImageInteractive();

    }

    private void btnSave_Click(object sender, EventArgs e) => SaveImageInteractive();

    private void btnSaveAs_Click(object sender, EventArgs e) => SaveCurrentImageAs();

    private void btnOpenFile_Click(object sender, EventArgs e)
        => LoadImageInteractive();

    private void btnOptions_Click(object sender, EventArgs e) {
        using var optionsForm = new SettingsForm(_stateManager.FilterSettings);

        // Show modal settings dialog
        if (optionsForm.ShowDialog() != DialogResult.OK)
            return;

        // Get updated settings and any validation logs
        var settings = optionsForm.CurrentSettings;
        var logs = optionsForm.GetLogs;

        // If there are validation errors, store them and notify
        if (logs != null && logs.Count > 0) {
            _statusManager.AddToHistory(logs);
            _statusManager.Enqueue(new OperationLog(
                AppOperation.UPDATE_SETTINGS,
                Result.ERROR,
                TimeSpan.Zero,
                "Invalid settings detected"
            ));
            return; // Stop further processing
        }
        // No errors, update filter settings and show success
        _stateManager.SetNewFilterOptions(settings);
        _statusManager.Enqueue(new OperationLog(
            AppOperation.UPDATE_SETTINGS,
            Result.SUCCESS,
            TimeSpan.Zero,
            "Settings updated successfully"
        ));
    }

    #endregion

    #region IO_HANDLES

    private void SaveImageInteractive() {
        ExecuteOperation(AppOperation.SAVE_FILE_AS, () => {
            if (!_stateManager.ImageLoaded) {
                return OperationResult.Warning("IMAGE NOT LOADED");
            }

            _stateManager.SaveCurrentImage();

            return OperationResult.Success(_stateManager.ImagePath);
        });
    }

    private void SaveCurrentImageAs() {
        using SaveFileDialog sfd = new();
        sfd.Filter = GetFileDialogFilter();

        if (sfd.ShowDialog() != DialogResult.OK) {
            // Log user cancellation without going through ExecuteOperation
            _statusManager.Enqueue(new OperationLog(
                AppOperation.SAVE_FILE_AS,
                Result.WARNING,          // or SUCCESS, depending on how you want to treat cancellation
                TimeSpan.Zero,
                "User cancelled save"
            ));
            return;
        }

        ExecuteOperation(AppOperation.SAVE_FILE_AS, () => {
            if (!_stateManager.ImageLoaded) {
                return OperationResult.Warning("IMAGE NOT LOADED");
            }

            bool fileExists = File.Exists(sfd.FileName);
            _stateManager.SaveAsCurrentImage(sfd.FileName);

            return fileExists
                ? OperationResult.Warning($"Overwritten existing file: {sfd.FileName}")
                : OperationResult.Success(sfd.FileName);
        });
    }

    private void LoadImageInteractive() {
        CheckUnsavedChanges(AppOperation.LOAD_FILE);

        using OpenFileDialog ofd = new();
        ofd.Filter = GetFileDialogFilter();

        if (ofd.ShowDialog() == DialogResult.OK) {
            ExecuteOperation(AppOperation.SAVE_FILE_AS, () => {
                if (_stateManager.ImageLoaded)
                    _stateManager.Dispose();
                _stateManager.LoadImage(ofd.FileName);

                return OperationResult.Success(ofd.FileName);
            }, updateImage: true);
        }
    }

    #endregion

    #region OPERATION_HANDLES

    private void UndoOperation() {
        ExecuteOperation(AppOperation.UNDO, () => {
            if (!_stateManager.CanUndo)
                return OperationResult.Warning("Nothing to UNDO");

            _stateManager.Undo();

            return OperationResult.Success();
        }, updateImage: true);
    }

    private void RedoOperation() {
        ExecuteOperation(AppOperation.REDO, () => {
            if (!_stateManager.CanRedo)
                return OperationResult.Warning("Nothing to REDO");

            _stateManager.Redo();

            return OperationResult.Success();
        }, updateImage: true);
    }

    private void RemoveImage() {
        // Always run unsaved changes check first
        CheckUnsavedChanges(AppOperation.REMOVE_IMAGE);

        ExecuteOperation(AppOperation.REMOVE_IMAGE, () => {
            if (!_stateManager.ImageLoaded) {
                return OperationResult.Warning("No image loaded, nothing to remove.");
            }

            _stateManager.Dispose();

            string removedPath = _stateManager.ImagePath;

            pbxWorkArea.Image?.Dispose();
            pbxWorkArea.Image = null;

            btnUndo.Enabled = false;
            btnRedo.Enabled = false;

            pbxWorkArea.Invalidate(); // show placeholder text

            return OperationResult.Success($"Removed: {removedPath}");
        });
    }

    private void CheckUnsavedChanges(AppOperation operation) {
        ExecuteOperation(AppOperation.WORK_UNSAVED_CHECK, () => {
            if (!_stateManager.Dirty) {
                return OperationResult.Success("No unsaved changes");
            }

            string currentFilePath = _stateManager?.ImagePath ?? "Untitled";
            var dialogResult = MessageBox.Show(
                "Do you want to save changes to the file?",
                "Save File",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (dialogResult == DialogResult.Yes) {
                // Save is itself an operation -> you can either inline, or just call SaveCurrentImageAs
                SaveCurrentImageAs();
                return OperationResult.Success($"{operation} Changes saved to: {currentFilePath}");
            }
            else {
                return OperationResult.Warning($"{operation} Unsaved changes discarded - File: {currentFilePath}");
            }
        });
    }

    private void ExecuteFilter(AppOperation type) {
        ExecuteOperation(type, () => {
            if (!_stateManager.ImageLoaded)
                return OperationResult.Success(); // skip execution


            _stateManager.ExecuteOperation(type.ToFilter());

            return OperationResult.Success();
        }, updateImage: true);
    }

    private void ExecuteOperation(AppOperation op, Func<OperationResult> work, bool updateImage = false) {
        var sw = Stopwatch.StartNew();
        OperationResult result = OperationResult.Success();

        try {
            result = work() ?? OperationResult.Success();
            // Update image in UI only for successful operations that need it.
            if (result.Result == Result.SUCCESS && updateImage && _stateManager.ImageLoaded) {
                var oldImage = pbxWorkArea.Image;
                pbxWorkArea.Image = NativeCopy.FastCloneManaged(_stateManager.CurrentImage);
                oldImage?.Dispose();
            }
        }
        catch (PixelSizeException pse) {
            result = OperationResult.Error(pse.Message);
        }
        catch (Exception ex) {
            // unexpected exceptions -> ERROR
            result = OperationResult.Error(ex.Message);
        }
        finally {
            sw.Stop();
            _statusManager.Enqueue(new OperationLog(op, result.Result, sw.Elapsed, result.Description));
        }
    }

    #endregion

    #region USER_INPUT_HANDLES

    /// <summary>
    /// Handles keyboard shortcuts for the main form.
    /// Supports Ctrl, Ctrl+Shift, and other combinations for image operations:
    /// <list type="bullet">
    /// <item><description>Ctrl+Shift+S — Save current image as (SaveCurrentImageAs).</description></item>
    /// <item><description>Ctrl + S — Save current image (SaveImageInteractive).</description></item>
    /// <item><description>Ctrl + O — Open an image (LoadImageInteractive).</description></item>
    /// <item><description>Ctrl + R — Remove the current image (RemoveImage).</description></item>
    /// <item><description>Ctrl + K — Apply Kuwahara filter (ExecuteFilter).</description></item>
    /// <item><description>Ctrl + C — Apply Contrast filter (ExecuteFilter).</description></item>
    /// <item><description>Ctrl + P — Apply Pixelate filter (ExecuteFilter).</description></item>
    /// <item><description>Ctrl + H — Apply Sharpen filter (ExecuteFilter).</description></item>
    /// <item><description>Ctrl + Z — Undo last operation (UndoOperation).</description></item>
    /// <item><description>Ctrl + Y — Redo last undone operation (RedoOperation).</description></item>
    /// </list>
    /// </summary>
    /// <param name="msg">The Windows <see cref="Message"/> being processed.</param>
    /// <param name="keyData">The key combination pressed.</param>
    /// <returns>
    /// <c>true</c> if the key was handled; otherwise, <c>false</c> to allow default processing.
    /// </returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
        // Handle Ctrl+Shift+S
        if (keyData == (Keys.Control | Keys.Shift | Keys.S)) {
            SaveCurrentImageAs();
            return true;
        }

        // Handle Ctrl+ combos
        if ((keyData & Keys.Control) == Keys.Control && (keyData & Keys.KeyCode) != Keys.Control) {
            switch (keyData & Keys.KeyCode) {
                case Keys.S:
                    SaveImageInteractive();
                    return true;
                case Keys.O:
                    LoadImageInteractive();
                    return true;
                case Keys.R:
                    RemoveImage();
                    return true;
                case Keys.K:
                    ExecuteFilter(AppOperation.KUWAHARA_FILTER);
                    return true;
                case Keys.C:
                    ExecuteFilter(AppOperation.CONTRAST_FILTER);
                    return true;
                case Keys.P:
                    ExecuteFilter(AppOperation.PIXELATE_FILTER);
                    return true;
                case Keys.H:
                    ExecuteFilter(AppOperation.SHARPEN_FILTER);
                    return true;
                case Keys.Z:
                    UndoOperation();
                    return true;
                case Keys.Y:
                    RedoOperation();
                    return true;
            }
        }

        // Let other keys pass through
        return base.ProcessCmdKey(ref msg, keyData);
    }

    #endregion

    #region STATE_HANDLERS

    private void Main_FormClosing(object? sender, FormClosingEventArgs e) {
        if (sender is null)
            return;

        if (e.CloseReason == CloseReason.UserClosing)
            CheckUnsavedChanges(AppOperation.SHUTDOWN);

        _statusManager.SaveLogsToJson();
    }

    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        btnUndo.Enabled = _stateManager!.CanUndo;
        btnRedo.Enabled = _stateManager!.CanRedo;
        btnPixelate.Enabled = _stateManager!.CanPixelate;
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

    #endregion

    /// <summary>
    /// Generates a filter string suitable for use in <see cref="System.Windows.Forms.OpenFileDialog"/>
    /// or <see cref="System.Windows.Forms.SaveFileDialog"/>. The filter includes:
    /// <list type="bullet">
    /// <item><description>All Files (*.*) — matches all files.</description></item>
    /// <item><description>Individual supported extensions — each as a separate entry (e.g., PNG files (*.png)).</description></item>
    /// </list>
    /// </summary>
    /// <returns>
    /// A <see cref="string"/> representing the file dialog filter. Each filter entry is
    /// separated by a <c>|</c>, as required by Windows file dialogs.
    /// </returns>
    public static string GetFileDialogFilter() {
        var extensions = ImageUtils.GetAllSupportedExtensions();

        // Start with literal "All Files" entry
        List<string> filters = [
            "All Files (*.*)|*.*"
        ];

        // Add all individual extensions
        filters.AddRange(extensions.Select(ext =>
            $"{ext.TrimStart('.').ToUpper()} files (*{ext})|*{ext}"
        ));

        return string.Join("|", filters);
    }
}
