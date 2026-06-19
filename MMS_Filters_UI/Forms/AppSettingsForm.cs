using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
using ImageServiceLibrary.Models;
using System.Diagnostics.CodeAnalysis;
using System.Xml.Linq;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Forms; 
public partial class AppSettingsForm : Form {
    private GroupBox _grbLoggingSettings;
    private CheckBox _cbxEnableLogging;
    private CheckBox _cbxDeleteOldLogs;
    private NumericUpDown _nudDays;
    private NumericUpDown _nudHours;
    private Button _btnCleanLogs;
    private Button _btnResetSettings;
    private FlowLayoutPanel _pnlPeriod;

    /// <summary>
    /// Initialises the app settings form and sets value to once from <see cref="AppSettings" /> to all 
    /// controls
    /// </summary>
    public AppSettingsForm() {
        InitializeComponent();

        this.FormBorderStyle = FormBorderStyle.FixedDialog;

        // Remove minimize and maximize buttons
        this.MaximizeBox = false;
        this.MinimizeBox = false;

        SetupLoggingSettingsGroupBox();
        AddShortcutSettings();
        this.AutoScroll = true;
        AddControlButtons();
    }

    [MemberNotNull(nameof(_grbLoggingSettings), nameof(_btnResetSettings))]
    private void AddShortcutSettings() {
        grbShortcuts.Controls.Clear();
        grbShortcuts.AutoSize = true;
        grbShortcuts.AutoSizeMode = AutoSizeMode.GrowOnly;

        var mainPanel = new TableLayoutPanel {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 3,
            Padding = new Padding(10),
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };

        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));

        // Add reset button for shortcuts section
        var resetShortcutsButton = new Button {
            Text = "Reset Shortcuts",
            Width = 120,
            Height = 30,
            Margin = new Padding(10, 5, 10, 10)
        };

        resetShortcutsButton.Click += (s, e) => {
            var result = MessageBox.Show(
                "Are you sure you want to reset all shortcuts to their default values?",
                "Reset Shortcuts",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes) {
                AppSettings.Instance.Shortcuts.ResetToDefaults();
                AddShortcutSettings(); // Refresh the shortcuts UI
            }
        };

        foreach (var shortcut in AppSettings.Instance.Shortcuts.ToList()) {
            var currentShortcut = shortcut;

            var label = new Label {
                Text = currentShortcut.Operation.ToString().Replace("_", " "),
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 5, 10, 5)
            };

            var keyTextBox = new TextBox {
                Width = 120,
                ReadOnly = true,
                TabStop = false,
                Text = $"{(currentShortcut.Ctrl ? "Ctrl+" : "")}{(currentShortcut.Shift ? "Shift+" : "")}{KeyToDisplayString(currentShortcut.Key)}",
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 5, 10, 5),
                Tag = currentShortcut.Operation
            };

            bool isCapturing = false;

            var changeButton = new Button {
                Text = "Change",
                Width = 80,
                Height = 30,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 5, 0, 5)
            };

            changeButton.Click += (s, e) => {
                isCapturing = true;
                keyTextBox.TabStop = true;
                keyTextBox.Text = "Press keys...";
                keyTextBox.BackColor = SystemColors.Window;
                keyTextBox.Focus();
            };

            keyTextBox.KeyDown += (sender, args) => {
                if (isCapturing) {
                    HandleShortcutCapture(args, keyTextBox, ref isCapturing);
                }
            };

            mainPanel.Controls.Add(label);
            mainPanel.Controls.Add(keyTextBox);
            mainPanel.Controls.Add(changeButton);
        }

        grbShortcuts.Controls.Add(mainPanel);
        var resetPanel = new FlowLayoutPanel {
            Dock = DockStyle.Bottom,
            Height = 45,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0)
        };
        resetPanel.Controls.Add(resetShortcutsButton);
        grbShortcuts.Controls.Add(resetPanel);        
    }

    private static string KeyToDisplayString(Keys key) {
        var name = key.ToString();
        if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]))
            return name[1].ToString(); // "D1" -> "1"
        return name;
    }

    private void HandleShortcutCapture(KeyEventArgs args, TextBox keyTextBox, ref bool isCapturing) {
        // Ignore modifier keys by themselves
        if (args.KeyCode == Keys.ControlKey || args.KeyCode == Keys.ShiftKey ||
            args.KeyCode == Keys.Menu || args.KeyCode == Keys.Alt) {
            return;
        }

        Keys newKeys = args.KeyCode;

        // Create the new shortcut combination
        var newKey = KeyToDisplayString(args.KeyCode);
        bool newCtrl = args.Control;
        bool newShift = args.Shift;

        if (args.Control) newKeys |= Keys.Control;
        if (args.Shift) newKeys |= Keys.Shift;


        // Check for conflicts with other shortcuts
        var conflictingShortcut = AppSettings.Instance.Shortcuts.TryGetOperation(newKeys, out var conflictOperation);


        if (keyTextBox.Tag is not AppOperation)
            return;

        var currOperation = (AppOperation)keyTextBox.Tag;

        if (!AppSettings.Instance.Shortcuts.TryFindApplicationShortcut(currOperation, out var currShortcut))
            return;

        if (conflictingShortcut) {
            // Mark as conflicting
            keyTextBox.BackColor = Color.LightCoral;
            keyTextBox.Text = $"{(newCtrl ? "Ctrl+" : "")}{(newShift ? "Shift+" : "")}{newKey} (Conflict!)";

            // Show message
            MessageBox.Show(
                $"This shortcut is already used for: {currShortcut!.Operation.ToString().Replace("_", " ")}",
                "Shortcut Conflict",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );

            // Reset to original value
            keyTextBox.BackColor = SystemColors.Window;
            keyTextBox.Text = $"{(currShortcut!.Ctrl ? "Ctrl+" : "")}{(currShortcut!.Shift ? "Shift+" : "")}{currShortcut!.Key}";
        } else {
            if (!AppSettings.Instance.Shortcuts.TrySetShortcut(currShortcut!, newKeys))
                return;

            keyTextBox.BackColor = Color.LightGreen;
            keyTextBox.Text = $"{(newCtrl ? "Ctrl+" : "")}{(newShift ? "Shift+" : "")}{newKey}";

            // Reset color after a short delay
            Task.Delay(500).ContinueWith(_ => {
                keyTextBox.Invoke(() => keyTextBox.BackColor = SystemColors.Window);
            });
        }

        keyTextBox.TabStop = false;
        isCapturing = false;
        args.Handled = true;
        args.SuppressKeyPress = true;
    }

    private void AddControlButtons() {
        var buttonPanel = new FlowLayoutPanel {
            Dock = DockStyle.Bottom,
            Height = 50,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10)
        };

        var saveButton = new Button {
            Text = "Save",
            Width = 80,
            Height = 30,
            DialogResult = DialogResult.OK
        };

        var cancelButton = new Button {
            Text = "Cancel",
            Width = 80,
            Height = 30,
            DialogResult = DialogResult.Cancel
        };

        buttonPanel.Controls.Add(saveButton);
        buttonPanel.Controls.Add(cancelButton);

        this.Controls.Add(buttonPanel);
    }

    /// <summary>
    /// Handles Application Settings form closing
    /// </summary>
    /// <param name="e">Event that is send when form is closing</param>
    protected override void OnFormClosing(FormClosingEventArgs e) {
        base.OnFormClosing(e);

        if (this.DialogResult == DialogResult.OK) {
            // User clicked OK - save changes
            AppSettings.Instance.SaveToJSON();
        } 
        else if (this.DialogResult == DialogResult.Cancel) {
            // User clicked Cancel - ask if they want to discard
            var result = MessageBox.Show(
                "Discard all changes?",
                "Discard Changes",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.No)
                // User said NO to discarding - CANCEL the close, stay in form
                e.Cancel = true;
             
            else 
                // User said YES to discarding - reload old settings
                AppSettings.Instance.LoadFromJSON();
            
        }
    }

    [MemberNotNull(nameof(_grbLoggingSettings), nameof(_nudDays), nameof(_nudHours), nameof(_cbxEnableLogging),
                   nameof(_cbxDeleteOldLogs), nameof(_btnCleanLogs), nameof(_pnlPeriod), nameof(_grbLoggingSettings))]
    private void SetupLoggingSettingsGroupBox() {
        bool logingEnabled = AppSettings.Instance.Logs.DoLogging;
        _grbLoggingSettings = new GroupBox();
        _grbLoggingSettings.Text = "Logging Settings";
        _grbLoggingSettings.Location = new Point(grbShortcuts.Left, grbShortcuts.Bottom + 10);
        _grbLoggingSettings.Size = new Size(grbShortcuts.Width, 200);

        // --- Enable Logging Checkbox ---
        _cbxEnableLogging = new CheckBox();
        _cbxEnableLogging.Name = "chkEnableLogging";
        _cbxEnableLogging.Text = "Enable logging";
        _cbxEnableLogging.Location = new Point(10, 25);
        _cbxEnableLogging.AutoSize = true;
        _cbxEnableLogging.Checked = logingEnabled;
        _cbxEnableLogging.CheckedChanged += ChangeDoLogging;

        // --- Delete Old Logs on Save Checkbox ---
        _cbxDeleteOldLogs = new CheckBox();
        _cbxDeleteOldLogs.Name = "chkDeleteOldLogs";
        _cbxDeleteOldLogs.Text = "Delete old logs on save";
        _cbxDeleteOldLogs.Location = new Point(25, 55);
        _cbxDeleteOldLogs.AutoSize = true;
        _cbxDeleteOldLogs.Enabled = logingEnabled;
        _cbxDeleteOldLogs.Checked = AppSettings.Instance.Logs.DoCleanup;

        _pnlPeriod = new FlowLayoutPanel();
        _pnlPeriod.Location = new Point(40, 80);
        _pnlPeriod.AutoSize = false;
        _pnlPeriod.Size = new Size(_grbLoggingSettings.Width - 50, 30);
        _pnlPeriod.FlowDirection = FlowDirection.LeftToRight;
        _pnlPeriod.WrapContents = false;
        _pnlPeriod.Enabled = logingEnabled;

        Label lblDeleteOlderThan = new Label();
        lblDeleteOlderThan.Text = "Delete logs older than:";
        lblDeleteOlderThan.AutoSize = true;
        lblDeleteOlderThan.Margin = new Padding(0, 3, 5, 0);

        _nudDays = new NumericUpDown();
        _nudDays.Width = 45;
        _nudDays.Minimum = 0;
        _nudDays.Maximum = 365;
        _nudDays.Value = 7;

        Label lblDays = new Label();
        lblDays.Text = "d";
        lblDays.AutoSize = true;
        lblDays.Margin = new Padding(2, 3, 8, 0);

        _nudHours = new NumericUpDown();
        _nudHours.Width = 45;
        _nudHours.Minimum = 0;
        _nudHours.Maximum = 23;
        _nudHours.Value = 0;

        Label lblHours = new Label();
        lblHours.Text = "h";
        lblHours.AutoSize = true;
        lblHours.Margin = new Padding(2, 3, 0, 0);

        _pnlPeriod.Controls.AddRange([lblDeleteOlderThan, _nudDays, lblDays, _nudHours, lblHours]);

        _btnCleanLogs = new Button();
        _btnCleanLogs.Name = "btnCleanLogs";
        _btnCleanLogs.Text = "Clean Logs";
        _btnCleanLogs.Location = new Point(10, 155);
        _btnCleanLogs.Size = new Size(100, 30);
        _btnCleanLogs.Click += HandleDeleteAllLogs;

        _btnResetSettings = new Button();
        _btnResetSettings.Name = "btnResetSettings";
        _btnResetSettings.Text = "Reset Settings";
        _btnResetSettings.Size = new Size(110, 30);
        // Pin to right edge of groupbox
        _btnResetSettings.Location = new Point(_grbLoggingSettings.Width - _btnResetSettings.Width - 10, 155);
        _btnResetSettings.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

        // --- Add all to GroupBox ---
        _grbLoggingSettings.Controls.AddRange([
            _cbxEnableLogging,
            _cbxDeleteOldLogs,
            _pnlPeriod,
            _btnCleanLogs, _btnResetSettings
        ]);

        this.Controls.Add(_grbLoggingSettings);
    }

    private void ChangeDoLogging(object? sender, EventArgs e) {
        bool doLoging = !AppSettings.Instance.Logs.DoLogging;
        AppSettings.Instance.Logs.DoLogging = doLoging;
        _pnlPeriod.Enabled = doLoging;
        _cbxDeleteOldLogs.Enabled = doLoging;
    }

    private void HandleDeleteAllLogs(object? sender, EventArgs e) {
        var result = MessageBox.Show(
                "Delete all logs?",
                "Delete logs",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
        if (result == DialogResult.Yes)
            DeleteLogs();
    }

    private void DeleteLogs(TimeSpan olderThan = default) {
        foreach (var file in Directory.GetFiles(AppConstants.Paths.LogsFolderPath, "*.json")) {
            try {
                if (File.GetLastWriteTime(file) < DateTime.Now - olderThan) {
                    File.Delete(file);
                }
            }
            catch (IOException ex) {
                Console.WriteLine("ERROR ERROR", ex.Message);
            }
        }
    }
}
