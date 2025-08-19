using ImageServiceLibrary.Interfaces;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations;
public class NoOperation : IOperation {
    private readonly Bitmap image;
    public NoOperation(Bitmap image) => this.image = new Bitmap(image);

    public OperationType Type => throw new NotImplementedException();

    public Bitmap Execute(Bitmap input) => new Bitmap(image);

    public Bitmap Undo(Bitmap input) => new Bitmap(image);
}
