using ImageServiceLibrary.Models;
using System.Drawing;

namespace ImageServiceLibrary.Interfaces;
/// <summary>
/// Represents an image processing operation that can be applied to a bitmap.
/// </summary>  
public interface IOperation {

    /// <summary>
    /// Gets the type of filter or operation.
    /// </summary>
    FilterType Type { get; }

    /// <summary>
    /// Gets the settings used to configure this operation.
    /// </summary>
    FilterSettings Settings { get; }

    /// <summary>
    /// Applies the operation to the specified <see cref="Bitmap"/> and returns the resulting bitmap.
    /// </summary>
    /// <param name="input">The bitmap to which the operation will be applied.</param>
    /// <returns>A new <see cref="Bitmap"/> representing the result of the operation.</returns>
    Bitmap Execute(Bitmap input);

    /// <summary>
    /// Reverts the operation and returns the bitmap to its previous state.
    /// </summary>
    /// <returns>A <see cref="Bitmap"/> representing the state before the operation was applied.</returns>
    Bitmap Undo();
}
