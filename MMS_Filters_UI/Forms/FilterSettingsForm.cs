using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
using ImageServiceLibrary.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4;

/// <summary>
/// Form for adjusting filter settings, including pixelation and kernel parameters.
/// </summary>
public partial class FilterSettingsForm : Form {

    /// <summary>
    /// Gets the current filter settings being edited.
    /// </summary>
    public FilterSettings CurrentSettings { get; private set; }
    private readonly StatusManager _statusManager;

    /// <summary>
    /// Gets the operation logs from the status manager.
    /// </summary>
    public IReadOnlyList<OperationLog> GetLogs => _statusManager.LogHistory;

    /// <summary>
    /// Initializes a new instance of the <see cref="FilterSettingsForm"/> class.
    /// </summary>
    /// <param name="previousUsedSettings">The filter settings to initialize the form with.</param>
    public FilterSettingsForm(FilterSettings previousUsedSettings) {
        InitializeComponent();
        cbxPixelSizeMode.DataSource = Enum.GetValues(typeof(PixelSizeMode));
        cbxKernelShape.DataSource = Enum.GetValues(typeof(KernelShape));
        nudPixelSizeModifier.Minimum = 1;       // always at least 1

        _statusManager = new(this, 1000);

        this.CurrentSettings = previousUsedSettings;

        InitControls();

        InitControlValues();
     
        UpdatePixelModiferLimits();
    }

    private void InitControls() {
        //Set limits and all of that so we dont input invalid values
        nudPixelSizeModifier.Minimum = FilterSettingsLimits.GetMinPixelSize(CurrentSettings.PixelSizeMode);
        nudPixelSizeModifier.Maximum = FilterSettingsLimits.MaxPixelModifierSize;
        nudPixelSizeModifier.Value = CurrentSettings.PixelModifier;
        nudPixelSizeModifier.Increment = 1;
        nudPixelSizeModifier.DecimalPlaces = 0;
        nudSharpenMiddleFactor.Minimum = (decimal)FilterSettingsLimits.MinSharpenMiddleFactor;
        nudSharpenMiddleFactor.Maximum = FilterSettingsLimits.MaxSharpenMiddleFactor;
        nudKuwaharaWindowSize.Minimum = FilterSettingsLimits.MinKuwaharaWindowSize;
        nudSharpenKernelSize.Minimum = FilterSettingsLimits.MinSharpenKernelSize;
        nudSharpenKernelSize.Maximum = FilterSettingsLimits.MaxSharpenKernelSize;
        nudContrastFactor.Minimum = (decimal)FilterSettingsLimits.MinContrastFactor;
        nudChebyshevOrder.Minimum = FilterSettingsLimits.MinSharpenChebyshevOrder;
        nudChebyshevOrder.Maximum = FilterSettingsLimits.MaxSharpenChebyshevOrder;
        nudKuwaharaWindowSize.Maximum = FilterSettingsLimits.MaxKuwaharaWindowSize;
        nudSharpenKernelSize.Increment = 2;
        nudKuwaharaWindowSize.Increment = 2;

        nudKuwaharaWindowSize.ValueChanged += NumericUpDownOddOnly;
        nudSharpenKernelSize.ValueChanged += NumericUpDownOddOnly;

        cbxPixelSizeMode.SelectedIndexChanged += CbxPixelSizeMode_SelectedIndexChanged;
        CbxPixelSizeMode_SelectedIndexChanged(cbxKernelShape, EventArgs.Empty);
        cbxKernelShape.SelectedIndexChanged += CbxKernelShape_SelectedIndexChanged;
        CbxKernelShape_SelectedIndexChanged(cbxKernelShape, EventArgs.Empty);
    }

    private void InitControlValues() {
        //set current settings on load
        cbxPixelSizeMode.SelectedItem = CurrentSettings.PixelSizeMode;
        nudPixelSizeModifier.Value = CurrentSettings.PixelModifier;
        nudContrastFactor.Value = (decimal)CurrentSettings.ContrastFactor;
        nudSharpenKernelSize.Value = CurrentSettings.SharpenKernelSize;
        nudKuwaharaWindowSize.Value = CurrentSettings.KuwaharaWindowSize;
        nudSharpenMiddleFactor.Value = (decimal)CurrentSettings.SharpenIntensity;
        nudChebyshevOrder.Value = CurrentSettings.SharpenChebyshevOrder;
        cbxKernelShape.SelectedItem = CurrentSettings.SharpenKernelShape;
        chxNormlizeKernel.Checked = CurrentSettings.SharpenNormalize;
    }

    // Event handler to adjust NumericUpDown when mode changes
    private void CbxPixelSizeMode_SelectedIndexChanged(object? sender, EventArgs e) {
        UpdatePixelModiferLimits();
    }
    
    private void CbxKernelShape_SelectedIndexChanged(object? sender, EventArgs e) {
        if (cbxKernelShape.SelectedItem is KernelShape kernelShape) {
            if (Enum.IsDefined(typeof(KernelShape), kernelShape)) {
                nudChebyshevOrder.Enabled = kernelShape == KernelShape.CHEBYSHEV;

                if (!nudChebyshevOrder.Enabled)
                    nudChebyshevOrder.Value = CurrentSettings.SharpenChebyshevOrder;
            }
            else {
                nudChebyshevOrder.Enabled = false;
                nudChebyshevOrder.Value = nudChebyshevOrder.Minimum;
            }
        }
        else {
            nudChebyshevOrder.Enabled = false;
            nudChebyshevOrder.Value = CurrentSettings.SharpenChebyshevOrder;
        }
    }

    private void UpdatePixelModiferLimits() {        
        if (nudPixelSizeModifier.Value < nudPixelSizeModifier.Minimum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Minimum;
        else if (nudPixelSizeModifier.Value > nudPixelSizeModifier.Maximum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Maximum;
    }
    

    private void btnOK_Click(object sender, EventArgs e) {
        //geting settings from controls.... quite a lot of stuff here
        int sharpenKernelSize = (int)nudSharpenKernelSize.Value;
        float middleFactor = (float)nudSharpenMiddleFactor.Value;
        if (cbxPixelSizeMode.SelectedItem != null && !Enum.IsDefined(typeof(PixelSizeMode), (PixelSizeMode)cbxPixelSizeMode.SelectedItem))
            return;
        PixelSizeMode pixelSizeMode = (PixelSizeMode)cbxPixelSizeMode.SelectedItem!;
        int pixelModifier = (int)nudPixelSizeModifier.Value;
        float contrastFactor = (float)nudContrastFactor.Value;
        int kuwaharaWindowSize = (int)nudKuwaharaWindowSize.Value;
        int pixelSize = CurrentSettings.CurrentPixelBlockSize;
        KernelShape kernelShape = (KernelShape)cbxKernelShape.SelectedItem!;
        bool normalize = chxNormlizeKernel.Checked;
        byte chebushevOrder = (byte)nudChebyshevOrder.Value;
        FilterSettings setting = new FilterSettings(sharpenKernelSize, middleFactor, kernelShape, normalize, chebushevOrder,
                                                    pixelSizeMode, pixelModifier, pixelSize, contrastFactor, kuwaharaWindowSize);

        var settingsCheckResult = FilterSettings.GetInvalidSettings(setting);

        if (settingsCheckResult.IsValid) {
            CurrentSettings = setting;
            DialogResult = DialogResult.OK;
            return;
        }
        OperationLog log = new OperationLog(AppOperation.UPDATE_FILTER_SETTINGS,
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

        if (nud.Value % 2 == 0) {
            // Decide whether to go up or down depending on user action
            if (nud.Value > nud.Minimum)
                nud.Value--; // go to previous odd
            else
                nud.Value++; // go to next odd
        }
    }

}
