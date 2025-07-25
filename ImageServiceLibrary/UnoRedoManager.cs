using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Operations;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary;
public class UndoRedoManager : IDisposable {
    private readonly Stack<IOperation> undoStack = new();
    private readonly Stack<IOperation> redoStack = new();

    private Bitmap currentImage;

    public UndoRedoManager(Bitmap initialImage) {
        currentImage = initialImage ?? throw new ArgumentNullException(nameof(initialImage));
        undoStack.Push(new NoOperation(currentImage));
    }

    public Bitmap CurrentImage => currentImage;

    public bool CanUndo => undoStack.Count > 1;
    public bool CanRedo => redoStack.Count > 0;

    public event EventHandler? StateChanged;

    private void OnStateChanged() {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ExecuteOperation(IOperation command) {
        Bitmap newImage = command.Execute(currentImage);

        currentImage.Dispose();
        currentImage = newImage;

        undoStack.Push(command);
        ClearStack(redoStack);

        OnStateChanged();
    }

    public void Undo() {
        if (!CanUndo) return;

        var command = undoStack.Pop();
        Bitmap undoImage = command.Undo(currentImage);

        currentImage.Dispose();
        currentImage = undoImage;

        redoStack.Push(command);

        OnStateChanged();
    }

    public void Redo() {
        if (!CanRedo) return;

        var command = redoStack.Pop();
        Bitmap redoImage = command.Execute(currentImage);

        currentImage.Dispose();
        currentImage = redoImage;

        undoStack.Push(command);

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
        currentImage.Dispose();
        ClearStack(undoStack);
        ClearStack(redoStack);
    }
}

