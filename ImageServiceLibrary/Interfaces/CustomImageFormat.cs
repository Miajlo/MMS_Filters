using System.Drawing;

namespace ImageServiceLibrary.Interfaces;
/// <summary>
/// Defines a custom image format that can be converted to and from a <see cref="Bitmap"/>,
/// and supports saving and loading from files.
/// </summary>
public abstract class CustomImageFormat {

    /// <summary>
    /// Gets the width of the image in pixels.
    /// </summary>
    public int Width { get; protected set; }

    /// <summary>
    /// Gets the height of the image in pixels.
    /// </summary>
    public int Height { get; protected set; }

    /// <summary>
    /// Gets the file extension associated with this custom image format (e.g., ".jpg").
    /// </summary>
    public abstract string Extension { get; }

    /// <summary>
    /// Loads the custom image data from a <see cref="Bitmap"/>.
    /// </summary>
    /// <param name="bmp">The <see cref="Bitmap"/> to convert into the custom format.</param>
    public abstract void FromBitmap(Bitmap bmp);

    /// <summary>
    /// Converts the custom image data to a <see cref="Bitmap"/>.
    /// </summary>
    /// <returns>A <see cref="Bitmap"/> representing the custom image data.</returns>

    public abstract Bitmap ToBitmap();

    /// <summary>
    /// Saves the custom image data to a file.
    /// </summary>
    /// <param name="filePath">The path to the file where the image data should be saved.</param>
    public abstract void Save(string filePath);

    /// <summary>
    /// Loads the custom image data from a file.
    /// </summary>
    /// <param name="filePath">The path to the file to load the image data from.</param>
    public abstract void Load(string filePath);
}
