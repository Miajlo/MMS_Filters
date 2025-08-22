using System.Drawing;

namespace ImageServiceLibrary.Interfaces; 

public enum OperationType {
    NONE = 0,
    SHARPEN,
    PIXELATE,
    KUWAHARA,
    GAUSSIAN_BLUR
}

public interface IOperation {
    OperationType Type { get; }
    Bitmap Execute(Bitmap input);
    Bitmap Undo(Bitmap input);
}
