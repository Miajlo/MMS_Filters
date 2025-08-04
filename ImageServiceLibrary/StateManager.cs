using ImageServiceLibrary;
using System.Drawing;
using System.Drawing.Imaging;

public class StateManager : IDisposable {
    public UndoRedoManager? undoRedoManager;
    public event EventHandler? StateChanged;
    private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
    public string? ImagePath { get; private set; }
    public bool Dirty { get; private set; }

    public Bitmap CurrentImage => undoRedoManager?.CurrentImage
                                  ?? throw new InvalidOperationException("No image loaded.");
    public bool CanUndo => undoRedoManager?.CanUndo ?? false;
    public bool CanRedo => undoRedoManager?.CanRedo ?? false;

    public StateManager(Bitmap initialImage, string? initialPath = null) {
        undoRedoManager = new UndoRedoManager(initialImage);
        ImagePath = initialPath;
        Dirty = false;

        undoRedoManager.StateChanged += UndoRedoManager_StateChanged;
    }

    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        Dirty = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Replaces the current image and resets undo/redo stacks.
    /// </summary>
    public void SetCurrentImage(Bitmap newImage, string? newImagePath = null) {
        if (newImage == null) throw new ArgumentNullException(nameof(newImage));

        // Dispose old UndoRedoManager and image inside it
        undoRedoManager?.Dispose();

        // Create new UndoRedoManager with new image
        undoRedoManager = new UndoRedoManager(newImage);
        undoRedoManager.StateChanged += UndoRedoManager_StateChanged;

        ImagePath = newImagePath;
        Dirty = false;
    }

    // The rest of your StateManager methods, e.g., ExecuteOperation, Undo, Redo, Dispose, etc.

    public void SaveCurrentImage(string filePath, ImageFormat format) {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        if (CurrentImage == null)
            throw new InvalidOperationException("There is no current image to save.");

        CurrentImage.Save(filePath, format);
        Dirty = false;
    }


    public void UndoOperation() {
        if (undoRedoManager == null || !undoRedoManager.CanUndo)
            return;

        undoRedoManager.Undo();
        Dirty = true;
        OnStateChanged();
    }

    public void RedoOperation() {
        if (undoRedoManager == null || !undoRedoManager.CanRedo)
            return;

        undoRedoManager.Redo();
        Dirty = true;
        OnStateChanged();
    }



    public void Dispose() {
        undoRedoManager?.Dispose();
        ImagePath = null;
    }
}
