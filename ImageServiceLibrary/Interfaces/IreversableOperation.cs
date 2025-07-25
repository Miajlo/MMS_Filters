using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Interfaces;
public abstract class IreversableOperation : IOperation {
    protected Bitmap? previousState;

    public Bitmap Execute(Bitmap input) {
        ArgumentNullException.ThrowIfNull(input);
        previousState = new Bitmap(input);
        return ApplyInternal(input);
    }

    public Bitmap Undo(Bitmap input) {
        ArgumentNullException.ThrowIfNull(previousState, "Previous State");
        return new Bitmap(previousState);
    }

    protected abstract Bitmap ApplyInternal(Bitmap input);
}
