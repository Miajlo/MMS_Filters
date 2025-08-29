using ImageServiceLibrary.Models;
using System.Drawing;

namespace ImageServiceLibrary.Interfaces;
public abstract class NonLinearOperation : IOperation {
    protected readonly Bitmap previousState;
    public FilterSettings Settings { get; init; }

    protected NonLinearOperation(Bitmap previousState, FilterSettings filterSettings) {
        this.previousState = new(previousState); // clone once here
        this.Settings = filterSettings;
    }

    public abstract FilterType Type { get; }

    public Bitmap Execute(Bitmap input) {
        ArgumentNullException.ThrowIfNull(input);        
        return ApplyInternal(input);
    }

    public Bitmap Undo() {
        ArgumentNullException.ThrowIfNull(previousState, "Previous State");

        return new(previousState);
    }

    protected abstract Bitmap ApplyInternal(Bitmap input);
}
