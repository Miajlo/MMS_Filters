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
        KuwaharaWindowSize = 3;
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

    public static FilterSettings Default => new();
}
