namespace ImageServiceLibrary.Models;

public readonly record struct FilterSettings {
    public int SharpenKernelSize { get; init; }
    public int SharpenMiddleFactor { get; init; }
    public PixelSizeMode PixelSizeMode { get; init; }
    public int PixelModifier { get; init; }
    public int CurrentPixelSize { get; init; }
    public float ContrastFactor { get; init; }
    public int KuwaharaWindowSize { get; init; }

    // Default constructor (called by new FilterSettings())
    public FilterSettings() {
        SharpenKernelSize = 3;
        SharpenMiddleFactor = 5;
        PixelSizeMode = PixelSizeMode.EXPONETNIAL;
        PixelModifier = 2;
        CurrentPixelSize = 2;
        ContrastFactor = 1.0f;
        KuwaharaWindowSize = 27;
    }

    // Optional full constructor if you want to override
    public FilterSettings(
        int sharpenKernelSize,
        int sharpenMiddleFactor,
        PixelSizeMode pixelSizeMode,
        int pixelModifier,
        int currentPixelSize,
        float contrastFactor,
        int kuwaharaWindowSize) {
        SharpenKernelSize = sharpenKernelSize;
        SharpenMiddleFactor = sharpenMiddleFactor;
        PixelSizeMode = pixelSizeMode;
        PixelModifier = pixelModifier;
        CurrentPixelSize = currentPixelSize;
        ContrastFactor = contrastFactor;
        KuwaharaWindowSize = kuwaharaWindowSize;
    }

    public static bool IsValid(FilterSettings settings) {
        if (settings.SharpenKernelSize <= 0)
            return false;
        if (settings.SharpenMiddleFactor < 0)
            return false;
        if (!Enum.IsDefined(typeof(PixelSizeMode), settings.PixelSizeMode))
            return false;
        if (settings.CurrentPixelSize <= 0)
            return false;
        if (settings.ContrastFactor <= 0f)
            return false;
        if (settings.KuwaharaWindowSize <= 0 || settings.KuwaharaWindowSize % 2 == 0)
            return false;

        // PixelModifier rules depending on mode
        if (settings.PixelSizeMode == PixelSizeMode.INCREMENT && settings.PixelModifier <= 1)
            return false;
        if (settings.PixelSizeMode != PixelSizeMode.EXPONETNIAL && settings.PixelModifier <= 0)
            return false;

        return true;
    }

    public static FilterSettings Default => new();
}
