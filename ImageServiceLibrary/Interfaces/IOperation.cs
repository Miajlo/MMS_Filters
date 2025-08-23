using ImageServiceLibrary.Models;
using System.Drawing;

namespace ImageServiceLibrary.Interfaces; 

public interface IOperation {
    FilterType Type { get; }
    Bitmap Execute(Bitmap input);
    Bitmap Undo();
}
