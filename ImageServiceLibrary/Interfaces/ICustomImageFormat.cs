using System.Drawing;

namespace ImageServiceLibrary.Interfaces; 

public interface ICustomImageFormat {
    string Extension { get; }

    void FromBitmap(Bitmap bmp);
    Bitmap ToBitmap();

    void Save(string filePath);

    void Load(string filePath);
}
