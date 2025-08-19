using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Operations;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
namespace ImageServiceLibrary; 
public class StateManager_r : IDisposable {
    private UndoRedoManager undoRedoManager { get; set; }
    public event EventHandler? StateChanged;
    private int CurrentPixelSize => undoRedoManager.CurrentPixelSize;
    public string? ImagePath { get; private set; }
    public bool Dirty { get; private set; }
    public bool CanUndo => undoRedoManager?.CanUndo ?? false;
    public bool CanRedo => undoRedoManager?.CanRedo ?? false;
    public Bitmap CurrentImage => undoRedoManager?.CurrentImage
                                  ?? throw new InvalidOperationException("No image loaded.");
    private void UndoRedoManager_StateChanged(object? sender, EventArgs e) {
        Dirty = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public StateManager_r(Bitmap initialImage, string? initialPath = null) {
        undoRedoManager = new(initialImage);
        undoRedoManager = new UndoRedoManager(initialImage);
        ImagePath = initialPath;
        Dirty = false;

        undoRedoManager.StateChanged += UndoRedoManager_StateChanged;
    }
    private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);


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



    public void ExecuteSharpen(int kernelSize=3, int middleFactor=5) {
        Sharpen sharpenOperation = new(CurrentImage, kernelSize, middleFactor);
        undoRedoManager.ExecuteOperation(sharpenOperation);
    }

    public void ExecutePixelate() {
        Pixelate pixelateOperation = new(CurrentImage, CurrentPixelSize);
        undoRedoManager.ExecuteOperation(pixelateOperation);
    }

    public void ExecuteKuwahara() {

    }

    public void Dispose() {
        undoRedoManager?.Dispose();
        ImagePath = null;
    }
}
