using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Operations;
using System.Drawing;


namespace ImageServiceLibrary.Core;
public static class OperationFactory {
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

