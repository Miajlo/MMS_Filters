using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Forms; 
public partial class AppSettingsForm : Form {
    public AppSettingsForm() {
        InitializeComponent();

        this.FormBorderStyle = FormBorderStyle.FixedDialog;

        // Remove minimize and maximize buttons
        this.MaximizeBox = false;
        this.MinimizeBox = false;

        AddShortcutSettings();
        AddControlButtons();
    }

    private void AddShortcutSettings() {
        grbShortcuts.Controls.Clear();
        grbShortcuts.AutoSize = true;
        grbShortcuts.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var mainPanel = new TableLayoutPanel {
            Dock = DockStyle.Fill,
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
                Text = $"{(currentShortcut.Ctrl ? "Ctrl+" : "")}{(currentShortcut.Shift ? "Shift+" : "")}{currentShortcut.Key}",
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



    private void HandleShortcutCapture(KeyEventArgs args, TextBox keyTextBox, ref bool isCapturing) {
        // Ignore modifier keys by themselves
        if (args.KeyCode == Keys.ControlKey || args.KeyCode == Keys.ShiftKey ||
            args.KeyCode == Keys.Menu || args.KeyCode == Keys.Alt) {
            return;
        }

        Keys newKeys = args.KeyCode;
        if (args.Control) newKeys |= Keys.Control;
        if (args.Shift) newKeys |= Keys.Shift;

        // Create the new shortcut combination
        char newKey = (char)args.KeyCode;
        bool newCtrl = args.Control;
        bool newShift = args.Shift;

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

    protected override void OnFormClosing(FormClosingEventArgs e) {
        base.OnFormClosing(e);

        if (this.DialogResult == DialogResult.OK) {
            // User clicked OK - save changes
            AppSettings.Instance.SaveToJSON();
        } else if (this.DialogResult == DialogResult.Cancel) {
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
}
