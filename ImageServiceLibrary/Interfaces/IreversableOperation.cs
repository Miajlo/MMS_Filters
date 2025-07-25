using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Interfaces;
public abstract class IreversableOperation : IOperation {
    protected readonly Bitmap previousState;


    protected IreversableOperation(Bitmap previousState) {
        this.previousState = new Bitmap(previousState); // clone once here
    }

    public Bitmap Execute(Bitmap input) {
        ArgumentNullException.ThrowIfNull(input);        
        return ApplyInternal(input);
    }

    public Bitmap Undo(Bitmap input) {
        ArgumentNullException.ThrowIfNull(previousState, "Previous State");
        return new Bitmap(previousState);
    }

    protected abstract Bitmap ApplyInternal(Bitmap input);
}
