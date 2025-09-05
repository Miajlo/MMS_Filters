using ImageServiceLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Extensions; 
public static class EnumExtensions {
    public static FilterType ToFilter(this AppOperation op) => op switch {
        AppOperation.SHARPEN_FILTER => FilterType.SHARPEN,
        AppOperation.PIXELATE_FILTER => FilterType.PIXELATE,
        AppOperation.KUWAHARA_FILTER => FilterType.KUWAHARA,
        AppOperation.CONTRAST_FILTER => FilterType.CONTRAST,
        _ => throw new InvalidOperationException($"No FilterType mapping for App_Operation {op}")
    };
}
