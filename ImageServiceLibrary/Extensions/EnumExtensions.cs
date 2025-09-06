using ImageServiceLibrary.Models;
namespace ImageServiceLibrary.Extensions;

/// <summary>
/// Provides extension methods for converting or mapping between different enums used in the image service library.
/// </summary>
public static class EnumExtensions {

    /// <summary>
    /// Maps an <see cref="AppOperation"/> value representing a filter operation
    /// to its corresponding <see cref="FilterType"/>.
    /// </summary>
    /// <param name="op">The <see cref="AppOperation"/> to convert.</param>
    /// <returns>The corresponding <see cref="FilterType"/>.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown if the <paramref name="op"/> does not have a corresponding <see cref="FilterType"/>.
    /// </exception>
    public static FilterType ToFilter(this AppOperation op) => op switch {
        AppOperation.SHARPEN_FILTER => FilterType.SHARPEN,
        AppOperation.PIXELATE_FILTER => FilterType.PIXELATE,
        AppOperation.KUWAHARA_FILTER => FilterType.KUWAHARA,
        AppOperation.CONTRAST_FILTER => FilterType.CONTRAST,
        _ => throw new InvalidOperationException($"No FilterType mapping for App_Operation {op}")
    };
}
