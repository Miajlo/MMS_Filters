using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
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

    public FilterType Type => FilterType.NONE;

    public FilterSettings Settings => throw new InvalidOperationException("Tried to execute NoOperation");

    public Bitmap Execute(Bitmap input) => new Bitmap(image);

    public Bitmap Undo() => new Bitmap(image);
}
