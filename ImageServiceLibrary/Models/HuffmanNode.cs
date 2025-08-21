namespace ImageServiceLibrary.Models;
public struct HuffmanNode {
    public byte Value;      // valid only when IsLeaf == true
    public int Frequency;
    public int Left;        // index of left child or -1
    public int Right;       // index of right child or -1
    public bool IsLeaf;
}
