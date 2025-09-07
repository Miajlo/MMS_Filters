namespace ImageServiceLibrary.Extensions;
/// <summary>
/// Represents errors that occur when an operation encounters an invalid pixel size
/// for the <see cref="Operations.Pixelate"/> operation
/// </summary>
public class PixelSizeException : Exception {
    /// <summary>
    /// Initializes a new instance of the <see cref="PixelSizeException"/> class
    /// with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public PixelSizeException(string message) : base(message) { }
}

