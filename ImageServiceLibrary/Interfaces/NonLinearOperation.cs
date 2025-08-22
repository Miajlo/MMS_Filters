using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Interfaces;
public abstract class NonLinearOperation : IOperation {
    protected readonly Bitmap previousState;


    protected NonLinearOperation(Bitmap previousState) {
        this.previousState = new(previousState); // clone once here
    }

    public abstract OperationType Type { get; }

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
