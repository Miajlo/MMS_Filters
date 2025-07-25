using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Models;
public class TileUndoRedoManager : IDisposable {
    private readonly Stack<Tile[,]> _undoStack = new();
    private readonly Stack<Tile[,]> _redoStack = new();
    public ImageGrid CurrentGrid { get; private set; }

    public TileUndoRedoManager(ImageGrid initial) {
        CurrentGrid = initial;
        // push an initial shallow‑copy of pointers
        _undoStack.Push(CloneTileRefs(initial.Tiles));
    }

    // when you apply a filter, call this:
    public void ExecuteFilter(Action<ImageGrid> filter) {
        // 1) snapshot current tile refs
        _undoStack.Push(CloneTileRefs(CurrentGrid.Tiles));
        _redoStack.Clear();

        // 2) run filter in-place—but with copy-on-write
        filter(CurrentGrid);
    }

    public void Undo() {
        if (_undoStack.Count <= 1) return;
        _redoStack.Push(CloneTileRefs(CurrentGrid.Tiles));
        var prev = _undoStack.Pop();
        CurrentGrid.Tiles = prev;
    }

    public void Redo() {
        if (_redoStack.Count == 0) return;
        _undoStack.Push(CloneTileRefs(CurrentGrid.Tiles));
        CurrentGrid.Tiles = _redoStack.Pop();
    }

    private Tile[,] CloneTileRefs(Tile[,] src) {
        int sx = src.GetLength(0), sy = src.GetLength(1);
        var copy = new Tile[sx, sy];
        for (int x = 0; x < sx; x++)
            for (int y = 0; y < sy; y++) {
                var t = src[x, y];
                t.RefCount++;
                copy[x, y] = t;
            }
        return copy;
    }

    public void Dispose() {
        // dispose all unique tiles
        var seen = new HashSet<Tile>();
        void Collect(Tile[,] stack) {
            int sx = stack.GetLength(0), sy = stack.GetLength(1);
            for (int x = 0; x < sx; x++)
                for (int y = 0; y < sy; y++)
                    seen.Add(stack[x, y]);
        }
        foreach (var s in _undoStack) Collect(s);
        foreach (var s in _redoStack) Collect(s);
        Collect(CurrentGrid.Tiles);

        foreach (var t in seen)
            if (--t.RefCount == 0)
                ; // allow GC to reclaim PixelData
    }
}
