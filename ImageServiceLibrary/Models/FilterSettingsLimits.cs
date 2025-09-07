namespace ImageServiceLibrary.Models;

/// <summary>
/// Provides limits and minimum/maximum values for various image filter settings.
/// </summary>
public static class FilterSettingsLimits {

    /// <summary>
    /// Minimum pixel size allowed for pixelation operations.
    /// </summary>
    public const int MinPixelSize = 2;

    /// <summary>
    /// Minimum kernel size allowed for sharpen operations.
    /// </summary>
    public const int MinSharpenKernelSize = 3;

    /// <summary>
    /// Maximum kernel size allowed for sharpen operations.
    /// </summary>
    public const int MaxSharpenKernelSize = 11;

    /// <summary>
    /// Minimum middle factor allowed for sharpen operations.
    /// </summary>
    public const float MinSharpenMiddleFactor = 0.1f;

    /// <summary>
    /// Maximum middle factor allowed for sharpen operations.
    /// </summary>
    public const int MaxSharpenMiddleFactor = 7;

    /// <summary>
    /// Minimum window size allowed for Kuwahara filter operations.
    /// </summary>
    public const int MinKuwaharaWindowSize = 3;

    /// <summary>
    /// Minimum contrast factor allowed for contrast adjustment.
    /// </summary>
    public const float MinContrastFactor = 0;

    /// <summary>
    /// Maximum pixel modifier size allowed for filters that modify pixels.
    /// </summary>
    public const int MaxPixelModifierSize = 10;

    /// <summary>
    /// Maximum Chebyshev order allowed for sharpen operations.
    /// </summary>
    public const int MaxSharpenChebyshevOrder = 16;

    /// <summary>
    /// Minimum Chebyshev order allowed for sharpen operations.
    /// </summary>
    public const int MinSharpenChebyshevOrder = 0;

    /// <summary>
    /// Maximum window size allowed for Kuwahara filter operations.
    /// Even at 55, execution is acceptable.
    /// </summary>
    public const int MaxKuwaharaWindowSize = 45;

    /// <summary>
    /// Gets the minimum pixel size based on the specified <see cref="PixelSizeMode"/>.
    /// </summary>
    /// <param name="mode">The mode used to determine pixel size increments.</param>
    /// <returns>The minimum pixel size allowed for the given mode.</returns>
    /// <example>
    /// <code>
    /// int minExponential = FilterSettingsLimits.GetMinPixelSize(PixelSizeMode.EXPONETNIAL); // returns 2
    /// int minIncrement = FilterSettingsLimits.GetMinPixelSize(PixelSizeMode.INCREMENT); // returns 1
    /// </code>
    /// </example>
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
