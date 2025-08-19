using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Operations;
using System.Drawing;
using System.Drawing.Imaging;
namespace ImageServiceLibrary;

public class StateManager : IDisposable {
    private readonly Stack<IOperation> _undoStack = new();
    private readonly Stack<IOperation> redoStack = new();
    private Bitmap _currentImage;
    public string? ImagePath { get; private set; }
    public bool Dirty { get; private set; }

    public bool CanUndo => _undoStack.Count > 1;
    public bool CanRedo => redoStack.Count > 0;

    public event EventHandler? StateChanged;

    private void OnStateChanged() {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public StateManager(Bitmap initialImage, string imagePath) {

        _currentImage = initialImage ?? throw new ArgumentNullException(nameof(initialImage));
        _undoStack.Push(new NoOperation(_currentImage));
        ImagePath = imagePath;
    }


    public void SaveCurrentImage(string filePath) {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));
        
        if (_currentImage == null)
            throw new InvalidOperationException("There is no current image to save.");

        var builtinExtensions = GetSupportedImageExtensions();

        var imageExtension = Path.GetExtension(filePath);

        if (builtinExtensions.Contains(imageExtension))
            _currentImage.Save(filePath);
                    

        Dirty = false;
    }

    public void SetCurrentImage(Bitmap newImage, string? newImagePath = null) {
        if (newImage == null) 
            throw new ArgumentNullException(nameof(newImage));

        // Dispose old UndoRedoManager and image inside it

        Dispose();

        _currentImage = newImage;
        _undoStack.Push(new NoOperation(_currentImage));

        ImagePath = newImagePath;
        Dirty = false;
    }



    public void Undo() {
        if (!CanUndo) return;

        var command = _undoStack.Pop();
        Bitmap undoImage = command.Undo(_currentImage);

        _currentImage.Dispose();
        _currentImage = undoImage;

        //RestoreStateUndo(command.Type);

        redoStack.Push(command);

        OnStateChanged();
    }

    public void Redo() {
        if (!CanRedo) return;

        var command = redoStack.Pop();
        Bitmap redoImage = command.Execute(_currentImage);

        _currentImage.Dispose();
        _currentImage = redoImage;

        _undoStack.Push(command);

        //RestoreStateRedo(command.Type);

        OnStateChanged();
    }

    private void ClearStack(Stack<IOperation> stack) {
        while (stack.Count > 0) {
            if (stack.Peek() is IDisposable disposable)
                disposable.Dispose();
            stack.Pop();
        }
    }

    public void Dispose() {
        _currentImage.Dispose();
        ClearStack(_undoStack);
        ClearStack(redoStack);
    }

    public static List<string> GetSupportedImageExtensions() {
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();

        foreach (ImageCodecInfo codec in codecs) {
            string[] codecExtensions = codec!.FilenameExtension!.Split(';');
            foreach (string ext in codecExtensions) {
                string cleanExt = ext.Replace("*", "").ToLowerInvariant().Trim();
                if (!string.IsNullOrEmpty(cleanExt)) {
                    extensions.Add(cleanExt);
                }
            }
        }

        var result = extensions.ToList();
        result.Sort();
        return result;
    }
}