namespace ImageServiceLibrary.Models; 
public enum FilterType {
    NONE = 0,
    SHARPEN,
    PIXELATE,
    KUWAHARA,
    CONTRAST
}

public enum Result : byte {
    ERROR,
    WARNING,
    SUCCESS
}

public enum PixelSizeMode : byte {
    EXPONETNIAL,
    INCREMENT
}

public enum KernelShape : byte {
    CROSS,      // Only direct neighbors (4-connected)
    FULL,       // All neighbors including diagonals (8-connected)
    CHEBYSHEV     // User-defined pattern
}

public enum AppOperation : ushort {
    UNKNOWN = 0,

    // File
    LOAD_FILE,
    SAVE_FILE,
    SAVE_FILE_AS,
    OPEN_IMAGE,
    REMOVE_IMAGE,
    WORK_UNSAVED_CHECK,

    // Edit / History
    UNDO,
    REDO,

    // Filters
    SHARPEN_FILTER,
    PIXELATE_FILTER,
    KUWAHARA_FILTER,
    CONTRAST_FILTER,

    // Settings
    UPDATE_SETTINGS,

    // Application lifecycle
    STARTUP,
    SHUTDOWN
}
