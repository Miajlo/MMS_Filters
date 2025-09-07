namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents the configuration settings for various image filters,
/// including:
/// <list type="bullet">
///   <item><see cref="Operations.Sharpen"/></item>
///   <item><see cref="Operations.Pixelate"/></item>
///   <item><see cref="Operations.Contrast"/></item>
///   <item><see cref="Operations.Kuwahara"/></item>
/// </list>
/// </summary>
public readonly record struct FilterSettings {

    /// <summary>
    /// Gets the size of the kernel used in sharpening operations.
    /// Must be odd and greater than or equal to <see cref="FilterSettingsLimits.MinSharpenKernelSize"/>.
    /// </summary>
    public int SharpenKernelSize { get; init; }

    /// <summary>
    /// Gets the sharpening intensity factor. 
    /// Values less than zero are invalid.
    /// </summary>
    public float SharpenIntensity { get; init; }

    /// <summary>
    /// Gets the shape of the sharpening kernel.
    /// </summary>
    public KernelShape SharpenKernelShape { get; init; }

    /// <summary>
    /// Gets a value indicating whether the sharpening kernel should be normalized.
    /// </summary>
    public bool SharpenNormalize { get; init; }

    /// <summary>
    /// Gets the Chebyshev order used in sharpening.
    /// Must not exceed <see cref="FilterSettingsLimits.MaxSharpenChebyshevOrder"/>.
    /// </summary>
    public byte SharpenChebyshevOrder { get; init; }

    /// <summary>
    /// Rules depend on the selected <see cref="PixelSizeMode"/>.
    /// </summary>
    public PixelSizeMode PixelSizeMode { get; init; }

    /// <summary>
    /// Gets the pixel size modification factor. 
    /// Rules depend on the selected <see cref="PixelSizeMode"/>.
    /// </summary>
    public int PixelModifier { get; init; }

    /// <summary>
    /// Gets the current pixel size used in pixelation. 
    /// Must be greater than or equal to <see cref="FilterSettingsLimits.MinPixelSize"/>.
    /// </summary>
    public int CurrentPixelBlockSize { get; init; }

    /// <summary>
    /// Gets the factor by which image contrast is adjusted. 
    /// Must not be negative.
    /// </summary>
    public float ContrastFactor { get; init; }

    /// <summary>
    /// Gets the window size used for the Kuwahara filter. 
    /// Must be odd and greater than or equal to <see cref="FilterSettingsLimits.MinKuwaharaWindowSize"/>.
    /// </summary>
    public int KuwaharaWindowSize { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FilterSettings"/> struct
    /// with default values.
    /// </summary>
    public FilterSettings() {
        SharpenKernelSize = 3;
        SharpenKernelShape = KernelShape.CROSS;
        SharpenIntensity = 2;
        SharpenNormalize = true;
        SharpenChebyshevOrder = 4;
        PixelSizeMode = PixelSizeMode.EXPONETNIAL;
        PixelModifier = 2;
        CurrentPixelBlockSize = 2;
        ContrastFactor = 1.0f;
        KuwaharaWindowSize = 5;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FilterSettings"/> struct
    /// with explicit parameter values.
    /// </summary>
    public FilterSettings(
        int sharpenKernelSize,
        float sharpenMiddleFactor,
        KernelShape shape,
        bool normalize,
        byte chebeshyevOrder,
        PixelSizeMode pixelSizeMode,
        int pixelModifier,
        int currentPixelSize,
        float contrastFactor,
        int kuwaharaWindowSize) {
        SharpenKernelSize = sharpenKernelSize;
        SharpenIntensity = sharpenMiddleFactor;
        SharpenNormalize = normalize;
        SharpenChebyshevOrder = chebeshyevOrder;
        SharpenKernelShape = shape;
        PixelSizeMode = pixelSizeMode;
        PixelModifier = pixelModifier;
        CurrentPixelBlockSize = currentPixelSize;
        ContrastFactor = contrastFactor;
        KuwaharaWindowSize = kuwaharaWindowSize;
    }

    /// <summary>
    /// Gets a <see cref="FilterSettings"/> instance with default values.
    /// </summary>
    public static FilterSettings Default => new();

    /// <summary>
    /// Validates the provided filter settings against defined limits and rules.
    /// </summary>
    /// <param name="settings">The settings to validate.</param>
    /// <returns>
    /// <see langword="true"/> if the settings are valid; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool IsValid(FilterSettings settings) {
        if (settings.SharpenKernelSize < FilterSettingsLimits.MinSharpenKernelSize)
            return false;
        if (settings.SharpenIntensity < 0)
            return false;
        if (!Enum.IsDefined(typeof(PixelSizeMode), settings.PixelSizeMode))
            return false;
        if (settings.CurrentPixelBlockSize < FilterSettingsLimits.MinPixelSize)
            return false;
        if (settings.ContrastFactor < 0f)
            return false;
        if (settings.KuwaharaWindowSize < FilterSettingsLimits.MinKuwaharaWindowSize || 
            settings.KuwaharaWindowSize % 2 == 0)
            return false;

        if (settings.SharpenChebyshevOrder > FilterSettingsLimits.MaxSharpenChebyshevOrder)
            return false;

        // PixelModifier rules depending on mode
        if (settings.PixelSizeMode == PixelSizeMode.INCREMENT && settings.PixelModifier <= 1)
            return false;
        if (settings.PixelSizeMode != PixelSizeMode.EXPONETNIAL && settings.PixelModifier <= 0)
            return false;

        return true;
    }

    /// <summary>
    /// Checks the provided settings and returns a detailed result indicating
    /// whether they are valid, along with any specific errors.
    /// </summary>
    /// <param name="settings">The settings to check.</param>
    /// <returns>
    /// A <see cref="SettingsCheckResult"/> object:
    /// <list type="bullet">
    ///   <item>
    ///     <description>If all settings are valid: <see cref="SettingsCheckResult.IsValid"/> is <see langword="true"/> 
    ///     and <see cref="SettingsCheckResult.InvalidSettings"/> is an empty array.</description>
    ///   </item>
    ///   <item>
    ///     <description>If any settings are invalid: <see cref="SettingsCheckResult.IsValid"/> is <see langword="false"/> 
    ///     and <see cref="SettingsCheckResult.InvalidSettings"/> contains one or more error messages describing the invalid settings.</description>
    ///   </item>
    /// </list>
    /// </returns>
    public static SettingsCheckResult GetInvalidSettings(FilterSettings settings) {
        List<string> errors = [];

        if (settings.SharpenKernelSize < FilterSettingsLimits.MinSharpenKernelSize 
            && settings.SharpenKernelSize % 2 == 0)
            errors.Add($"SharpenKernelSize={settings.SharpenKernelSize}");

        if (settings.SharpenIntensity < 0)
            errors.Add($"SharpenMiddleFactor={settings.SharpenIntensity}");

        if (!Enum.IsDefined(typeof(PixelSizeMode), settings.PixelSizeMode))
            errors.Add($"PixelSizeMode={settings.PixelSizeMode}");

        if (settings.CurrentPixelBlockSize < FilterSettingsLimits.MinPixelSize)
            errors.Add($"CurrentPixelSize={settings.CurrentPixelBlockSize}");

        if (settings.ContrastFactor < FilterSettingsLimits.MinContrastFactor)
            errors.Add($"ContrastFactor={settings.ContrastFactor}");

        if (settings.KuwaharaWindowSize < FilterSettingsLimits.MinKuwaharaWindowSize 
            || settings.KuwaharaWindowSize % 2 == 0)
            errors.Add($"KuwaharaWindowSize={settings.KuwaharaWindowSize}");

        // PixelModifier rules depending on mode
        if (settings.PixelSizeMode == PixelSizeMode.INCREMENT && settings.PixelModifier <= 1)
            errors.Add($"PixelModifier={settings.PixelModifier}");

        if (settings.PixelSizeMode != PixelSizeMode.EXPONETNIAL && settings.PixelModifier <= 0)
            errors.Add($"PixelModifier={settings.PixelModifier}");

        if (settings.SharpenChebyshevOrder > FilterSettingsLimits.MaxSharpenChebyshevOrder)
            errors.Add($"ChebyshevOrder={settings.SharpenChebyshevOrder}");

        return new SettingsCheckResult(errors.Count == 0, errors.ToArray());
    }
}
