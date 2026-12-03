using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Operations;
using ImageServiceLibrary.Utils;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
namespace ImageServiceLibrary.Core;

/// <summary>
/// Manages the state of the currently loaded image, including its pixel data,
/// applied filters, undo/redo history, and file path.
/// </summary>
/// <remarks>
/// This class handles loading and saving images, executing image filter operations,
/// managing undo/redo stacks, and keeping track of filter settings.
/// It raises <see cref="StateChanged"/> whenever the state changes.
/// </remarks>
public class StateManager : IDisposable {
    #region PROPERIES
    private readonly Stack<IOperation> _undoStack = new();
    private readonly Stack<IOperation> _redoStack = new();

    /// <summary>
    /// Gets the currently loaded image as a <see cref="Bitmap"/>.
    /// </summary>
    public Bitmap CurrentImage { get; private set; }

    /// <summary>
    /// Gets or sets the filter settings currently applied to the image.
    /// </summary>
    public FilterSettings FilterSettings { get; private set; }

    /// <summary>
    /// Gets the file path of the currently loaded image.
    /// </summary>
    public string ImagePath { get; private set; }

    /// <summary>
    /// Indicates whether the current image has unsaved changes.
    /// </summary>
    public bool Dirty => _undoStack.Count != _savedUndoCount;

    /// <summary>
    /// Indicates whether the <see cref="StateManager"/> currently has an image loaded.
    /// Returns <c>true</c> if <see cref="CurrentImage"/> has been set via <see cref="LoadImage"/> or constructor; otherwise <c>false</c>.
    /// </summary>
    public bool ImageLoaded { get; private set; }

    /// <summary>
    /// Returns true if there are operations available to undo.
    /// </summary>
    public bool CanUndo => _undoStack.Count > 1;

    /// <summary>
    /// Returns true if there are operations available to redo.
    /// </summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>
    /// Returns true if pixelation is possible with the current settings and image size.
    /// </summary>
    public bool CanPixelate { get; private set; }
    private int _savedUndoCount;

    /// <summary>
    /// Event triggered whenever the state changes (image, filter, or undo/redo stack).
    /// </summary>
    public event EventHandler? StateChanged;
    #endregion

    #region INIT_METHODS
    private void OnStateChanged() {
        CanPixelate = !IsPixelSizeTooLarge();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Initializes a new <see cref="StateManager"/> without a preloaded image.
    /// </summary>
    public StateManager() {
        ImagePath = string.Empty;
        CurrentImage = null!;
        ImageLoaded = false;
        CanPixelate = true;        
        FilterSettings = FilterSettings.Default;
    }

    /// <summary>
    /// Initializes a new <see cref="StateManager"/> and loads the specified image.
    /// </summary>
    /// <param name="imagePath">Path to the image file to load.</param>
    /// <exception cref="InvalidOperationException">Thrown if the image format is invalid.</exception>
    public StateManager(string imagePath) : this() {
        LoadImage(imagePath);
    }
    #endregion

    #region IO_METHODS

    /// <summary>
    /// Loads an image from the specified file path and initializes undo history.
    /// Supports built-in and custom image formats.
    /// </summary>
    /// <param name="imagePath">Path to the image file to load.</param>
    /// <exception cref="ArgumentException">Thrown if <paramref name="imagePath"/> is null or empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown if the image format is not supported.</exception>
    [MemberNotNull(nameof(CurrentImage)), MemberNotNull(nameof(ImagePath))]
    public void LoadImage(string imagePath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        var imageExtension = Path.GetExtension(imagePath);

        var builtinExtensions = ImageUtils.GetBuiltinImageExtensions();



        if (builtinExtensions.Contains(imageExtension)) {
            CurrentImage = new Bitmap(imagePath);
            ImageLoaded = true;
        }
        else if (FormatManager.TryGetFormat(imageExtension, out var format))
        {
            format.Load(imagePath);
            CurrentImage = format.ToBitmap();
            ImageLoaded = true;
        }
        else
            throw new InvalidOperationException("Invalid image format detected");
        ImagePath = imagePath;
        _undoStack.Push(new NoOperation(CurrentImage));
        FilterSettings = FilterSettings.Default;
        MarkSaved();
        OnStateChanged();
    }

    /// <summary>
    /// Saves the current image to its existing file path, using the appropriate format.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if <see cref="ImagePath"/> is null or empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown if there is no loaded image or the format is invalid.</exception>
    public void SaveCurrentImage() {
        if (string.IsNullOrWhiteSpace(ImagePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(ImagePath));

        if (CurrentImage == null)
            throw new InvalidOperationException("There is no current image to save.");

        var builtinExtensions = ImageUtils.GetBuiltinImageExtensions();

        var imageExtension = Path.GetExtension(ImagePath);

        if (builtinExtensions.Contains(imageExtension))
            CurrentImage.Save(ImagePath, imageExtension.ToImageFormat());
        else if (FormatManager.TryGetFormat(imageExtension, out var format))
        {
            format.FromBitmap(CurrentImage);
            format.Save(ImagePath);
        }
        else
            throw new InvalidOperationException("Invalid image format detected");
        MarkSaved();
    }

    /// <summary>
    /// Saves the current image to a new file path, using the appropriate format.
    /// </summary>
    /// <param name="filePath">Destination file path for the image.</param>
    /// <exception cref="ArgumentException">Thrown if <paramref name="filePath"/> is null or empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown if there is no loaded image or the format is invalid.</exception>
    public void SaveAsCurrentImage(string filePath) {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        if (CurrentImage == null)
            throw new InvalidOperationException("There is no current image to save.");

        var builtinExtensions = ImageUtils.GetBuiltinImageExtensions();

        var imageExtension = Path.GetExtension(filePath);

        if (builtinExtensions.Contains(imageExtension))
            CurrentImage.Save(filePath, imageExtension.ToImageFormat());
        else if (FormatManager.TryGetFormat(imageExtension, out var format))
        {
            format.FromBitmap(CurrentImage);
            format.Save(filePath);
        }
        else
            throw new InvalidOperationException("Invalid image format detected");
        MarkSaved();
    }
    #endregion

    #region STATE_UPDATE_METHODS

    /// <summary>
    /// Replaces the current image with a new image and resets the undo/redo history.
    /// </summary>
    /// <param name="newImage">The new <see cref="Bitmap"/> to set as current.</param>
    /// <param name="newImagePath">The file path associated with the new image.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="newImage"/> is null.</exception>
    public void SetCurrentImage(Bitmap newImage, string newImagePath) {
        ArgumentNullException.ThrowIfNull(newImage);

        // Dispose old UndoRedoManager and image inside it

        Dispose();

        CurrentImage = newImage;
        _undoStack.Push(new NoOperation(CurrentImage));

        ImagePath = newImagePath;
        MarkSaved();
    }

    /// <summary>
    /// Updates the filter settings to new values.
    /// </summary>
    /// <param name="settings">The new <see cref="FilterSettings"/> to apply.</param>
    /// <exception cref="ArgumentException">Thrown if <paramref name="settings"/> are invalid.</exception>
    public void SetNewFilterOptions(FilterSettings settings) {
        if (!FilterSettings.IsValid(settings))
            throw new ArgumentException("Invalid filter settings.", nameof(settings));
        FilterSettings = settings;
    }


    #endregion

    #region OPERATIONS

    /// <summary>
    /// Executes the specified filter operation on the current image,
    /// updates filter settings, and manages undo/redo stacks.
    /// </summary>
    /// <param name="type">The <see cref="FilterType"/> operation to execute.</param>
    /// <exception cref="PixelSizeException">Thrown if the pixel size is too large during pixelation.</exception>
    public void ExecuteOperation(FilterType type) {
        var command = OperationFactory.Create(type, CurrentImage, FilterSettings);

        Bitmap newImage = command.Execute(CurrentImage);

        UpdateFilterSettingsExecute(command.Type);

        CurrentImage = newImage;

        _undoStack.Push(command);
        ClearStack(_redoStack);

        OnStateChanged();
    }

    /// <summary>
    /// Returns true when the pixel size from FilterSettings would be absurdly large
    /// for the current image (i.e. larger than maxAllowed = max(width,height) * 4).
    /// Defensive: never throws, returns false if there is no image or settings or
    /// Pixelate.GetPixelSize fails.
    /// </summary>
    private bool IsPixelSizeTooLarge() {
        if (CurrentImage == null)
            return false; // nothing to check => allow pixelation

        try {
            // Effective pixel size, exactly as used in pixelation
            int pixelSize = Pixelate.GetPixelSize(FilterSettings);

            // Maximum meaningful pixel size is the largest image dimension
            int maxAllowed = Math.Max(CurrentImage.Width, CurrentImage.Height);

            // Allow pixelation up to fully covering the image
            return pixelSize >= maxAllowed;
        }
        catch {
            return false; // permissive on error
        }
    }

    private void MarkSaved() => _savedUndoCount = _undoStack.Count;

    #endregion

    #region UNDO_REDO

    /// <summary>
    /// Undoes the last executed operation, restoring the previous image and filter settings.
    /// </summary>
    public void Undo() {
        if (!CanUndo)
            return;

        var command = _undoStack.Pop();
        Bitmap undoImage = command.Undo();

        CurrentImage.Dispose();
        CurrentImage = undoImage;

        FilterSettings = command.Settings;

        _redoStack.Push(command);

        OnStateChanged();
    }

    /// <summary>
    /// Redoes the last undone operation, applying it again to the current image.
    /// </summary>
    public void Redo() {
        if (!CanRedo)
            return;

        var command = _redoStack.Pop();
        Bitmap redoImage = command.Execute(CurrentImage);

        CurrentImage.Dispose();
        CurrentImage = redoImage;

        _undoStack.Push(command);

        UpdateFilterSettingsExecute(command.Type);

        OnStateChanged();
    }

    private void UpdateFilterSettingsExecute(FilterType type) {
        switch (type) {
            case FilterType.PIXELATE:

                if (IsPixelSizeTooLarge()) {
                    
                    throw new PixelSizeException(
                             $"Whoa! Pixel size {FilterSettings.CurrentPixelBlockSize} is absurd for image {CurrentImage.Width}x{CurrentImage.Height}. " +
                             $"You've turned it into a single color.");
                }
                FilterSettings = FilterSettings with { CurrentPixelBlockSize = Pixelate.GetPixelSize(FilterSettings) };
                break;
            default:
                break;
        }
    }

    #endregion

    #region CLEANUP
    private void ClearStack(Stack<IOperation> stack) {
        while (stack.Count > 0) {
            if (stack.Peek() is IDisposable disposable)
                disposable.Dispose();
            stack.Pop();
        }
    }

    /// <summary>
    /// Disposes the current image and clears all undo/redo history.
    /// </summary>
    public void Dispose() {
        CurrentImage.Dispose();
        ClearStack(_undoStack);
        ClearStack(_redoStack);
        ImageLoaded = false;
        MarkSaved();
    }
    #endregion
}