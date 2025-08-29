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
