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
        cbxKernelShape.DataSource = Enum.GetValues(typeof(KernelShape));
        nudPixelSizeModifier.Minimum = 1;       // always at least 1

        _statusManager = new(this, 1000);

        this.PreviousSettings = previoisSettings;

        InitControls();

        InitControlValues();
     
        UpdatePixelModiferLimits();
    }

    private void InitControls() {

        nudPixelSizeModifier.Minimum = FilterSettingsLimits.GetMinPixelSize(PreviousSettings.PixelSizeMode);
        nudPixelSizeModifier.Maximum = FilterSettingsLimits.MaxPixelModifierSize;
        nudPixelSizeModifier.Value = PreviousSettings.PixelModifier;
        nudPixelSizeModifier.Increment = 1;
        nudPixelSizeModifier.DecimalPlaces = 0;
        nudSharpenMiddleFactor.Minimum = (decimal)FilterSettingsLimits.MinSharpenMiddleFactor;
        nudSharpenMiddleFactor.Maximum = FilterSettingsLimits.MaxSharpenMiddleFactor;
        nudKuwaharaWindowSize.Minimum = FilterSettingsLimits.MinKuwaharaWindowSize;
        nudSharpenKernelSize.Minimum = FilterSettingsLimits.MinSharpenKernelSize;
        nudContrastFactor.Minimum = (decimal)FilterSettingsLimits.MinContrastFactor;
        nudChebyshevOrder.Minimum = FilterSettingsLimits.MinSharpenChebyshevOrder;
        nudChebyshevOrder.Maximum = FilterSettingsLimits.MaxSharpenChebyshevOrder;
        nudSharpenKernelSize.Increment = 2;
        nudKuwaharaWindowSize.Increment = 2;

        nudKuwaharaWindowSize.ValueChanged += NumericUpDownOddOnly;
        nudSharpenKernelSize.ValueChanged += NumericUpDownOddOnly;

        cbxPixelSizeMode.SelectedIndexChanged += CbxPixelSizeMode_SelectedIndexChanged;
    }

    private void InitControlValues() {
        cbxPixelSizeMode.SelectedItem = PreviousSettings.PixelSizeMode;
        nudPixelSizeModifier.Value = PreviousSettings.PixelModifier;
        nudContrastFactor.Value = (decimal)PreviousSettings.ContrastFactor;
        nudSharpenKernelSize.Value = PreviousSettings.SharpenKernelSize;
        nudKuwaharaWindowSize.Value = PreviousSettings.KuwaharaWindowSize;
        nudSharpenMiddleFactor.Value = (decimal)PreviousSettings.SharpenIntensity;
        nudChebyshevOrder.Value = PreviousSettings.SharpenChebyshevOrder;
        cbxKernelShape.SelectedItem = PreviousSettings.SharpenKernelShape;
        chxNormlizeKernel.Checked = PreviousSettings.SharpenNormalize;
    }

    // Event handler to adjust NumericUpDown when mode changes
    private void CbxPixelSizeMode_SelectedIndexChanged(object? sender, EventArgs e) {
        UpdatePixelModiferLimits();
    }

    private void UpdatePixelModiferLimits() {        
        // Ensure the current value is within the new limits
        if (nudPixelSizeModifier.Value < nudPixelSizeModifier.Minimum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Minimum;
        else if (nudPixelSizeModifier.Value > nudPixelSizeModifier.Maximum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Maximum;
    }
    

    private void btnOK_Click(object sender, EventArgs e) {
        int sharpenKernelSize = (int)nudSharpenKernelSize.Value;
        float middleFactor = (float)nudSharpenMiddleFactor.Value;
        if (cbxPixelSizeMode.SelectedItem != null && !Enum.IsDefined(typeof(PixelSizeMode), (PixelSizeMode)cbxPixelSizeMode.SelectedItem))
            return;
        PixelSizeMode pixelSizeMode = (PixelSizeMode)cbxPixelSizeMode.SelectedItem!;
        int pixelModifier = (int)nudPixelSizeModifier.Value;
        float contrastFactor = (float)nudContrastFactor.Value;
        int kuwaharaWindowSize = (int)nudKuwaharaWindowSize.Value;
        int pixelSize = PreviousSettings.CurrentPixelSize;
        KernelShape kernelShape = (KernelShape)cbxKernelShape.SelectedItem!;
        bool normalize = chxNormlizeKernel.Checked;
        byte chebushevOrder = (byte)nudChebyshevOrder.Value;
        FilterSettings setting = new FilterSettings(sharpenKernelSize, middleFactor, kernelShape, normalize, chebushevOrder,
                                                    pixelSizeMode, pixelModifier, pixelSize, contrastFactor, kuwaharaWindowSize);

        var settingsCheckResult = FilterSettings.GetInvalidSettings(setting);

        if (settingsCheckResult.IsValid) {
            PreviousSettings = setting;
            DialogResult = DialogResult.OK;
            return;
        }
        OperationLog log = new OperationLog(AppOperation.UPDATE_SETTINGS,
                                            Result.ERROR,
                                            TimeSpan.Zero,
                                            string.Join(" ", settingsCheckResult.InvalidSettings)
        );

        _statusManager.Enqueue(log);
        DialogResult = DialogResult.None;
    }

    private void NumericUpDownOddOnly(object? sender, EventArgs e) {
        if (sender is null)
            return;

        var nud = (NumericUpDown)sender!;

        if (nud.Value % 2 == 0) // even
        {
            // Decide whether to go up or down depending on user action
            if (nud.Value > nud.Minimum)
                nud.Value--; // go to previous odd
            else
                nud.Value++; // go to next odd
        }
    }

}
