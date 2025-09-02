namespace ImageServiceLibrary.Models; 
public static class FilterSettingsLimits {
    public const int MinPixelSize = 2;
    public const int MinSharpenKernelSize = 3;
    public const float MinSharpenMiddleFactor = 0.1f;
    public const int MaxSharpenMiddleFactor = 7;
    public const int MinKuwaharaWindowSize = 3;
    public const float MinContrastFactor = 0;
    public const int MaxPixelModifierSize = 10;
    public const int MaxSharpenChebyshevOrder = 16;
    public const int MinSharpenChebyshevOrder = 0;
    public static int GetMinPixelSize(PixelSizeMode mode) {
        int min = 2;
        switch (mode) {
            case PixelSizeMode.EXPONETNIAL:
                min = 2;
                break;
            case PixelSizeMode.INCREMENT:
                min = 1;
                break;
            default:
                break;
        }
        return min;
    }
}
