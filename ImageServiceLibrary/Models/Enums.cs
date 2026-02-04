namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents the available image filter types that can be applied to an image.
/// Each value tells the system which filter to create and use in processing,
/// such as sharpening edges, pixelating, or adjusting contrast.
/// </summary>
public enum FilterType {
    /// <summary>No filter is applied.</summary>
    NONE = 0,

    /// <summary>Sharpens edges in the image.</summary>
    SHARPEN,

    /// <summary>Pixelates the image.</summary>
    PIXELATE,

    /// <summary>Applies a Kuwahara filter for smoothing.</summary>
    KUWAHARA,

    /// <summary>Adjusts the image contrast.</summary>
    CONTRAST
}

/// <summary>
/// Represents the outcome of an operation or action in the application.
/// </summary>
public enum Result : byte {
    /// <summary>The operation failed with an error.</summary>
    ERROR,

    /// <summary>The operation completed with warnings.</summary>
    WARNING,

    /// <summary>The operation was successful.</summary>
    SUCCESS
}

/// <summary>
/// Determines how pixel size is modified in pixelation or zoom operations.
/// </summary>
public enum PixelSizeMode : byte {
    /// <summary>Pixel size grows exponentially. Multiplied by a certain factor</summary>
    EXPONETNIAL,
    /// <summary>Pixel size increases linearly (incrementally) by a factor.</summary>
    INCREMENT
}

/// <summary>
/// Specifies the shape or pattern of a kernel used in filters like sharpening.
/// </summary>
public enum KernelShape : byte {
    /// <summary>Only direct neighbors (4-connected) are used.</summary>
    CROSS,

    /// <summary>All neighbors including diagonals (8-connected) are used.</summary>
    FULL,

    /// <summary>User-defined or custom pattern.</summary>
    CHEBYSHEV
}

/// <summary>
/// Represents actions or operations within the application.
/// Used to identify commands, filter actions, file operations, and lifecycle events.
/// </summary>
public enum AppOperation : ushort {
    /// <summary>Unknown operation.</summary>
    UNKNOWN = 0,

    // File operations
    /// <summary>Load a file into the application.</summary>
    LOAD_FILE,

    /// <summary>Save the current file.</summary>
    SAVE_FILE,

    /// <summary>Save the current file under a new name.</summary>
    SAVE_FILE_AS,

    /// <summary>Open an image file.</summary>
    OPEN_IMAGE,

    /// <summary>Remove an image from the workspace.</summary>
    REMOVE_IMAGE,

    /// <summary>Check if there are unsaved changes in the work.</summary>
    WORK_UNSAVED_CHECK,

    // Edit / History
    /// <summary>Undo the last operation.</summary>
    UNDO,

    /// <summary>Redo the last undone operation.</summary>
    REDO,

    // Filters
    /// <summary>Apply sharpen filter.</summary>
    SHARPEN_FILTER,

    /// <summary>Apply pixelate filter.</summary>
    PIXELATE_FILTER,

    /// <summary>Apply Kuwahara filter.</summary>
    KUWAHARA_FILTER,

    /// <summary>Apply contrast filter.</summary>
    CONTRAST_FILTER,

    // Settings
    /// <summary>Update application settings.</summary>
    UPDATE_FILTER_SETTINGS,

    // Application lifecycle
    /// <summary>Application startup operation.</summary>
    STARTUP,

    /// <summary>Application shutdown operation.</summary>
    SHUTDOWN
}
