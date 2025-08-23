using ImageServiceLibrary.Models;
using System.Drawing;

namespace ImageServiceLibrary.Interfaces;
public abstract class NonLinearOperation : IOperation {
    protected readonly Bitmap previousState;


    protected NonLinearOperation(Bitmap previousState) {
        this.previousState = new(previousState); // clone once here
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
