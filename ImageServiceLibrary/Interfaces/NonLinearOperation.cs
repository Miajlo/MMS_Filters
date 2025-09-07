using ImageServiceLibrary.Models;
using System.Drawing;

namespace ImageServiceLibrary.Interfaces;

/// <summary>
/// Represents a base class for non-linear image processing operations.
/// Implements <see cref="IOperation"/> and provides common functionality
/// such as storing the previous state of a bitmap and managing filter settings.
/// </summary>
public abstract class NonLinearOperation : IOperation {

    /// <summary>
    /// The bitmap representing the state before the operation was applied.
    /// </summary>
    protected readonly Bitmap previousState;

    /// <summary>
    /// Gets the settings used to configure operations at the moment of applying this operation.
    /// </summary>
    public FilterSettings Settings { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NonLinearOperation"/> class,
    /// storing a cloned copy of the previous image state and the associated filter settings.
    /// </summary>
    /// <param name="previousState">
    /// The bitmap representing the previous state of the image. It will be cloned internally
    /// to avoid modifying the original instance.
    /// </param>
    /// <param name="filterSettings">
    /// The settings that define how this non-linear filter operation should be applied.
    /// </param>
    protected NonLinearOperation(Bitmap previousState, FilterSettings filterSettings) {
        this.previousState = new(previousState); // clone once here
        this.Settings = filterSettings;
    }

    /// <summary>
    /// Gets the type of the filter. 
    /// Derived classes must override this property to specify their specific <see cref="FilterType"/>.
    /// </summary>
    public abstract FilterType Type { get; }

    /// <summary>
    /// Applies the operation to the specified <see cref="Bitmap"/> and returns the resulting bitmap.
    /// </summary>
    /// <param name="input">The bitmap to which the operation will be applied.</param>
    /// <returns>A new <see cref="Bitmap"/> representing the result of the operation.</returns>
    public Bitmap Execute(Bitmap input) {
        ArgumentNullException.ThrowIfNull(input);        
        return ApplyInternal(input);
    }

    /// <summary>
    /// Reverts the operation and returns the bitmap to its previous state, internaly saved bitmap.
    /// </summary>
    /// <returns>A new <see cref="Bitmap"/> representing the state before the operation was applied.</returns>
    public Bitmap Undo() {
        ArgumentNullException.ThrowIfNull(previousState, "Previous State");

        return new(previousState);
    }

    /// <summary>
    /// Applies the specific operation to the input bitmap.
    /// Derived classes must implement this to provide the actual image processing logic.
    /// </summary>
    /// <param name="input">The input bitmap to process.</param>
    /// <returns>A new <see cref="Bitmap"/> containing the result of the operation.</returns>
    protected abstract Bitmap ApplyInternal(Bitmap input);
}
