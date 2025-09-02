namespace ImageServiceLibrary.Models;

public readonly record struct FilterSettings {
    public int SharpenKernelSize { get; init; }
    public float SharpenIntensity { get; init; }
    public KernelShape SharpenKernelShape { get; init; }
    public bool SharpenNormalize { get; init; }
    public byte SharpenChebyshevOrder { get; init; }
    public PixelSizeMode PixelSizeMode { get; init; }
    public int PixelModifier { get; init; }
    public int CurrentPixelSize { get; init; }
    public float ContrastFactor { get; init; }
    public int KuwaharaWindowSize { get; init; }

    // Default constructor (called by new FilterSettings())
    public FilterSettings() {
        SharpenKernelSize = 3;
        SharpenKernelShape = KernelShape.CROSS;
        SharpenIntensity = 2;
        SharpenNormalize = true;
        SharpenChebyshevOrder = 4;
        PixelSizeMode = PixelSizeMode.EXPONETNIAL;
        PixelModifier = 2;
        CurrentPixelSize = 2;
        ContrastFactor = 1.0f;
        KuwaharaWindowSize = 5;
    }

    // Optional full constructor if you want to override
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
        CurrentPixelSize = currentPixelSize;
        ContrastFactor = contrastFactor;
        KuwaharaWindowSize = kuwaharaWindowSize;
    }

    public static bool IsValid(FilterSettings settings) {
        if (settings.SharpenKernelSize < FilterSettingsLimits.MinSharpenKernelSize)
            return false;
        if (settings.SharpenIntensity < 0)
            return false;
        if (!Enum.IsDefined(typeof(PixelSizeMode), settings.PixelSizeMode))
            return false;
        if (settings.CurrentPixelSize < FilterSettingsLimits.MinPixelSize)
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

    public static SettingsCheckResult GetInvalidSettings(FilterSettings settings) {
        List<string> errors = [];

        if (settings.SharpenKernelSize < FilterSettingsLimits.MinSharpenKernelSize 
            && settings.SharpenKernelSize % 2 == 0)
            errors.Add($"SharpenKernelSize={settings.SharpenKernelSize}");

        if (settings.SharpenIntensity < 0)
            errors.Add($"SharpenMiddleFactor={settings.SharpenIntensity}");

        if (!Enum.IsDefined(typeof(PixelSizeMode), settings.PixelSizeMode))
            errors.Add($"PixelSizeMode={settings.PixelSizeMode}");

        if (settings.CurrentPixelSize < FilterSettingsLimits.MinPixelSize)
            errors.Add($"CurrentPixelSize={settings.CurrentPixelSize}");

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



    public static FilterSettings Default => new();
}
