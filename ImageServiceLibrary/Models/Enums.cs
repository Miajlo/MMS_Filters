namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents the available image filter types that can be applied to an image.
/// Each value tells the system which filter to create and use in processing,
/// such as sharpening edges, pixelating, or adjusting contrast.
/// </summary>
public enum FilterType {
    NONE = 0,
    SHARPEN,
    PIXELATE,
    KUWAHARA,
    CONTRAST
}

/// <summary>
/// Represents the outcome of an operation or action in the application.
/// </summary>
public enum Result : byte {
    ERROR,
    WARNING,
    SUCCESS
}

/// <summary>
/// Determines how pixel size is modified in pixelation or zoom operations.
/// </summary>
public enum PixelSizeMode : byte {
    EXPONETNIAL,
    INCREMENT
}

/// <summary>
/// Specifies the shape or pattern of a kernel used in filters like sharpening.
/// </summary>
public enum KernelShape : byte {
    CROSS,      // Only direct neighbors (4-connected)
    FULL,       // All neighbors including diagonals (8-connected)
    CHEBYSHEV     // User-defined pattern
}

/// <summary>
/// Represents actions or operations within the application.
/// Used to identify commands, filter actions, file operations, and lifecycle events.
/// </summary>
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
