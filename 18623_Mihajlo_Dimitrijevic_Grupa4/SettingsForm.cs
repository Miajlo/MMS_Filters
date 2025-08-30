using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4;
public partial class SettingsForm : Form {
    public FilterSettings PreviousSettings { get; private set; }
    private readonly StatusManager _statusManager;

    public IReadOnlyList<OperationLog> GetLogs => _statusManager.LogHistory;

    public SettingsForm(FilterSettings previoisSettings) {
        InitializeComponent();
        cbxPixelSizeMode.DataSource = Enum.GetValues(typeof(PixelSizeMode));
        nudPixelSizeModifier.Minimum = 1;       // always at least 1

        _statusManager = new(this, 1000);

        this.PreviousSettings = previoisSettings;

        cbxPixelSizeMode.SelectedItem = PixelSizeMode.EXPONETNIAL;
        nudPixelSizeModifier.Minimum = 2;
        nudPixelSizeModifier.Maximum = 10;
        nudPixelSizeModifier.Value = 2;
        nudPixelSizeModifier.Increment = 1;
        nudPixelSizeModifier.DecimalPlaces = 0;


        cbxPixelSizeMode.SelectedIndexChanged += CbxPixelSizeMode_SelectedIndexChanged;

        UpdateNumericUpDownLimits();
    }

    // Event handler to adjust NumericUpDown when mode changes
    private void CbxPixelSizeMode_SelectedIndexChanged(object? sender, EventArgs e) {
        UpdateNumericUpDownLimits();
    }

    private void UpdateNumericUpDownLimits() {
        var mode = (PixelSizeMode)cbxPixelSizeMode.SelectedItem!;

        if (mode == PixelSizeMode.EXPONETNIAL) {
            nudPixelSizeModifier.Minimum = 2;  // or 1 if you want first pass to do something
        }
        else // INCREMENT
        {
            nudPixelSizeModifier.Minimum = 1;
        }

        // Ensure the current value is within the new limits
        if (nudPixelSizeModifier.Value < nudPixelSizeModifier.Minimum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Minimum;
        else if (nudPixelSizeModifier.Value > nudPixelSizeModifier.Maximum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Maximum;
    }

    private void btnOK_Click(object sender, EventArgs e) {
        int sharpenKernelSize = (int)nudSharpenKernelSize.Value;
        int middleFactor = (int)nudSharpenMiddleFactor.Value;
        if (cbxPixelSizeMode.SelectedItem != null && !Enum.IsDefined(typeof(PixelSizeMode), (PixelSizeMode)cbxPixelSizeMode.SelectedItem))
            return;
        PixelSizeMode pixelSizeMode = (PixelSizeMode)cbxPixelSizeMode.SelectedItem!;
        int pixelModifier = (int)nudPixelSizeModifier.Value;
        float contrastFactor = (float)nudContrastFactor.Value;
        int kuwaharaWindowSize = (int)nudKuwaharaWindowSize.Value;
        int pixelSize = PreviousSettings.CurrentPixelSize;
        FilterSettings setting = new FilterSettings(sharpenKernelSize, middleFactor, pixelSizeMode, pixelModifier, pixelSize, contrastFactor, kuwaharaWindowSize);

        var settingsCheckResult = FilterSettings.GetInvalidSettings(setting);

        if (settingsCheckResult.IsValid) {
            PreviousSettings = setting;
            DialogResult = DialogResult.OK;
            return;
        }
        OperationLog log = new OperationLog("UPDATE_SETTINGS",
                                            Result.ERROR,
                                            TimeSpan.Zero,
                                            string.Join(" ", settingsCheckResult.InvalidSettings)
        );

        _statusManager.Enqueue(log);
        this.DialogResult = DialogResult.None;
    }
}
