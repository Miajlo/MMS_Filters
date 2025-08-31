using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Operations;
using ImageServiceLibrary.Utils;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Imaging;
namespace ImageServiceLibrary.Core;

public class StateManager : IDisposable
{
    private readonly Stack<IOperation> _undoStack = new();
    private readonly Stack<IOperation> _redoStack = new();
    private bool ThrownWarning;

    public Bitmap CurrentImage { get; private set; }

    public FilterSettings FilterSettings { get; private set; }
    public string? ImagePath { get; private set; }
    public bool Dirty { get; private set; }
    public bool ImageLoaded { get; private set; }
    public bool CanUndo => _undoStack.Count > 1;
    public bool CanRedo => _redoStack.Count > 0;

    public bool CanPixelate { get; private set; }

    public event EventHandler? StateChanged;
    #region INIT_METHODS
    private void OnStateChanged()
    {
        CanPixelate = !IsPixelSizeTooLarge();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UndoRedoManager_StateChanged(object? sender, EventArgs e)
    {
        Dirty = true;
    }

    public StateManager()
    {
        ImagePath = string.Empty;
        CurrentImage = null!;
        Dirty = false;
        ImageLoaded = false;
        CanPixelate = true;
        StateChanged += UndoRedoManager_StateChanged;
        FilterSettings = FilterSettings.Default;
    }

    public StateManager(string imagePath) : this()
    {
        LoadImage(imagePath);
    }
    #endregion
    #region IO_METHODS
    [MemberNotNull(nameof(CurrentImage)), MemberNotNull(nameof(ImagePath))]
    public void LoadImage(string imagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        var imageExtension = Path.GetExtension(imagePath);

        var builtinExtensions = ImageUtils.GetBuiltinImageExtensions();



        if (builtinExtensions.Contains(imageExtension))
        {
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
        OnStateChanged();
    }

    public void SaveCurrentImage()
    {
        if (string.IsNullOrEmpty(ImagePath))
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
        Dirty = false;
    }

    public void SaveAsCurrentImage(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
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
        Dirty = false;
    }
    #endregion

    #region STATE_UPDATE_METHODS
    public void SetCurrentImage(Bitmap newImage, string? newImagePath = null)
    {
        ArgumentNullException.ThrowIfNull(newImage);

        // Dispose old UndoRedoManager and image inside it

        Dispose();

        CurrentImage = newImage;
        _undoStack.Push(new NoOperation(CurrentImage));

        ImagePath = newImagePath;
        Dirty = false;
    }

    public void SetNewFilterOptions(FilterSettings settings)
    {
        if (!FilterSettings.IsValid(settings))
            throw new ArgumentException("Invalid filter settings.", nameof(settings));
        FilterSettings = settings;
    }

    
    #endregion

    #region OPERATIONS
    public void ExecuteOperation(FilterType type)
    {
        var command = OperationFactory.Create(type, CurrentImage, FilterSettings);

        Bitmap newImage = command.Execute(CurrentImage);

        UpdateFilterSettingsExecute(command.Type);

        CurrentImage.Dispose();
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


    #endregion

    #region UNDO_REDO
    public void Undo()
    {
        if (!CanUndo) return;

        var command = _undoStack.Pop();
        Bitmap undoImage = command.Undo();

        CurrentImage.Dispose();
        CurrentImage = undoImage;

        FilterSettings = command.Settings;

        _redoStack.Push(command);

        OnStateChanged();
    }

    public void Redo()
    {
        if (!CanRedo) return;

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
                             $"Whoa! Pixel size {FilterSettings.CurrentPixelSize} is absurd for image {CurrentImage.Width}x{CurrentImage.Height}. " +
                             $"You've turned it into a single color.");
                }
                FilterSettings = FilterSettings with { CurrentPixelSize = Pixelate.GetPixelSize(FilterSettings) };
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

    public void Dispose() {
        CurrentImage.Dispose();
        ClearStack(_undoStack);
        ClearStack(_redoStack);
        ImageLoaded = false;
        Dirty = false;
    }
    #endregion
}