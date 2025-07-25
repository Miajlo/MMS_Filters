using System.Drawing;

namespace ImageServiceLibrary.Interfaces; 
public interface IOperation {
    Bitmap Execute(Bitmap input);
    Bitmap Undo(Bitmap input);
}
