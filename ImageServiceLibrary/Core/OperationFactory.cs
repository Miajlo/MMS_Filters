using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Operations;
using System.Drawing;

namespace ImageServiceLibrary.Core;

/// <summary>
/// Factory class for creating instances of <see cref="IOperation"/> 
/// implementations based on a <see cref="FilterType"/>.
/// </summary>
public static class OperationFactory {

    /// <summary>
    /// Creates a new <see cref="IOperation"/> instance corresponding to the specified <see cref="FilterType"/>.
    /// </summary>
    /// <param name="type">The type of filter operation to create.</param>
    /// <param name="image">The <see cref="Bitmap"/> that the operation will be applied to.</param>
    /// <param name="settings">The <see cref="FilterSettings"/> used to configure the operation.</param>
    /// <returns>An instance of <see cref="IOperation"/> corresponding to the requested <paramref name="type"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown if the provided <paramref name="type"/> is not a recognized <see cref="FilterType"/>.
    /// </exception>
    public static IOperation Create(FilterType type, Bitmap image, FilterSettings settings) {
        return type switch {
            FilterType.PIXELATE => new Pixelate(image, settings),
            FilterType.SHARPEN => new Sharpen(image, settings),
            FilterType.KUWAHARA => new Kuwahara(image, settings),
            FilterType.CONTRAST => new Contrast(image, settings),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}

