namespace ImageServiceLibrary.Models; 
public enum FilterType {
    NONE = 0,
    SHARPEN,
    PIXELATE,
    KUWAHARA,
    CONTRAST
}

public enum Result : byte {
    SUCCESS,
    WARNING,
    ERROR
}

public enum PixelSizeMode : byte {
    EXPONETNIAL,
    INCREMENT
}

public enum KernelShape : byte {
    Cross,      // Only direct neighbors (4-connected)
    Full,       // All neighbors including diagonals (8-connected)
    Laplacian,
    Chebyshev     // User-defined pattern
}
