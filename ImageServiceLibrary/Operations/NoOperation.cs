using ImageServiceLibrary.Interfaces;
using ImageServiceLibrary.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations;

/// <inheritdoc/>
public class NoOperation : IOperation {
    private readonly Bitmap image;
    /// <inheritdoc/>
    public NoOperation(Bitmap image) => this.image = new Bitmap(image);
    /// <inheritdoc/>
    public FilterType Type => FilterType.NONE;
    /// <inheritdoc/>
    public FilterSettings Settings => throw new InvalidOperationException("Tried to execute NoOperation");
    /// <inheritdoc/>
    public Bitmap Execute(Bitmap input) => new Bitmap(image);
    /// <inheritdoc/>
    public Bitmap Undo() => new Bitmap(image);
}
