using ImageServiceLibrary.Models;
using System.Drawing;

namespace ImageServiceLibrary.Interfaces; 

public interface IOperation {
    FilterType Type { get; }
    FilterSettings Settings { get; }
    Bitmap Execute(Bitmap input);
    Bitmap Undo();
}
