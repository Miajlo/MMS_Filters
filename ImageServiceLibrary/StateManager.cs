using ImageServiceLibrary.Extensions;
using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Operations;
using ImageServiceLibrary.Utils;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Imaging;
namespace ImageServiceLibrary;

public class StateManager : IDisposable {
    private readonly Stack<IOperation> _undoStack = new();
    private readonly Stack<IOperation> _redoStack = new();
    public Bitmap CurrentImage { get; private set; }
    private int CurrentPixelSize { get; set; }
    public string? ImagePath { get; private set; }
    public bool Dirty { get; private set; }
    public bool ImageLoaded { get; private set; }
    public bool CanUndo => _undoStack.Count > 1;
    public bool CanRedo => _redoStack.Count > 0;

    public event EventHandler? StateChanged;

    private void OnStateChanged() {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        Dirty = true;
    }

    public StateManager() {
        ImagePath = string.Empty;
        CurrentImage = null!;
        CurrentPixelSize = 2;
        Dirty = false;
        ImageLoaded = false; 
        StateChanged += UndoRedoManager_StateChanged;
    }

    public StateManager(string imagePath) : this() {
        LoadImage(imagePath);                
    }

    [MemberNotNull(nameof(CurrentImage)), MemberNotNull(nameof(ImagePath))]
    public void LoadImage(string imagePath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        var imageExtension = Path.GetExtension(imagePath);

        var builtinExtensions = ImageUtils.GetBuiltinmageExtensions();

        if (builtinExtensions.Contains(imageExtension)) {
            CurrentImage = new Bitmap(imagePath);
            ImageLoaded = true;
        }
        else if (FormatManager.TryGetFormat(imageExtension, out var format)) {
            format.Load(imagePath);
            CurrentImage = format.ToBitmap();
            ImageLoaded = true;
        }
        else
            throw new InvalidOperationException("Invalid image format detected");
        ImagePath = imagePath;
        _undoStack.Push(new NoOperation(CurrentImage));
    }

    public void SaveCurrentImage() {
        if (string.IsNullOrEmpty(ImagePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(ImagePath));

        if (CurrentImage == null)
            throw new InvalidOperationException("There is no current image to save.");

        var builtinExtensions = ImageUtils.GetBuiltinmageExtensions();

        var imageExtension = Path.GetExtension(ImagePath);

        if (builtinExtensions.Contains(imageExtension))
            CurrentImage.Save(ImagePath, imageExtension.ToImageFormat());
        else if (FormatManager.TryGetFormat(imageExtension, out var format)) {
            format.FromBitmap(CurrentImage);
            format.Save(ImagePath);
        }
        else
            throw new InvalidOperationException("Invalid image format detected");
        Dirty = false;
    }

    public void SaveAsCurrentImage(string filePath) {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));
        
        if (CurrentImage == null)
            throw new InvalidOperationException("There is no current image to save.");

        var builtinExtensions = ImageUtils.GetBuiltinmageExtensions();

        var imageExtension = Path.GetExtension(filePath);

        if (builtinExtensions.Contains(imageExtension))
            CurrentImage.Save(filePath, imageExtension.ToImageFormat());
        else if (FormatManager.TryGetFormat(imageExtension, out var format)) {
            format.FromBitmap(CurrentImage);
            format.Save(filePath);
        }
        else
            throw new InvalidOperationException("Invalid image format detected");
        Dirty = false;
    }

    public void SetCurrentImage(Bitmap newImage, string? newImagePath = null) {
        if (newImage == null) 
            throw new ArgumentNullException(nameof(newImage));

        // Dispose old UndoRedoManager and image inside it

        Dispose();

        CurrentImage = newImage;
        _undoStack.Push(new NoOperation(CurrentImage));

        ImagePath = newImagePath;
        Dirty = false;
    }
   

    #region OPERATIONS

    public void ExecuteSharpen(int kernelSize = 3, int middleFactor = 5) {
        Sharpen sharpenOperation = new(CurrentImage, kernelSize, middleFactor);
        ExecuteOperation(sharpenOperation);
    }

    public void ExecutePixelate() {
        Pixelate pixelateOperation = new(CurrentImage, CurrentPixelSize);        
        ExecuteOperation(pixelateOperation);
    }

    public void ExecuteKuwahara(int kernelSize = 3) {
        Kuwahara kuwaharaOperation = new(CurrentImage, kernelSize);
        ExecuteOperation(kuwaharaOperation);
    }

    public void ExecuteContrast(float contrastFactor = -0.7f) {
        Contrast contrastOperation = new(CurrentImage, contrastFactor);
        ExecuteOperation(contrastOperation);
    }

    public void ExecuteOperation(IOperation command) {
        Bitmap newImage = command.Execute(CurrentImage);

        UpdateOperationStates(command.Type);

        CurrentImage.Dispose();
        CurrentImage = newImage;

        _undoStack.Push(command);
        ClearStack(_redoStack);

        OnStateChanged();
    }
    #endregion

    #region UNDO_REDO
    public void Undo() {
        if (!CanUndo) return;

        var command = _undoStack.Pop();
        Bitmap undoImage = command.Undo();

        CurrentImage.Dispose();
        CurrentImage = undoImage;

        RestoreStateUndo(command.Type);

        _redoStack.Push(command);

        OnStateChanged();
    }

    public void Redo() {
        if (!CanRedo) return;

        var command = _redoStack.Pop();
        Bitmap redoImage = command.Execute(CurrentImage);

        CurrentImage.Dispose();
        CurrentImage = redoImage;

        _undoStack.Push(command);

        RestoreStateRedo(command.Type);

        OnStateChanged();
    }

    private void UpdateOperationStates(FilterType type) {
        switch (type) {
            case FilterType.PIXELATE:
                CurrentPixelSize *= 2;
                break;
            default:
                break;
        }
    }

    private void RestoreStateUndo(FilterType type) {
        switch (type) {
            case FilterType.PIXELATE:
                CurrentPixelSize /=2;
                break;
            default:
                break;
        }
    }

    private void RestoreStateRedo(FilterType type) {
        switch (type) {
            case FilterType.PIXELATE:
                CurrentPixelSize *=2;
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