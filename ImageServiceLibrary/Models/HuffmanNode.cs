namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents a node in a Huffman coding tree, used for lossless data compression.
/// </summary>
public struct HuffmanNode {

    /// <summary>
    /// The symbol or byte value stored in the node. 
    /// This field is only valid when <see cref="IsLeaf"/> is  <see langword="true" />.
    /// </summary>
    public byte Value;

    /// <summary>
    /// The frequency (number of occurrences) of this symbol or 
    /// the cumulative frequency of all symbols in the subtree.
    /// </summary>
    public int Frequency;

    /// <summary>
    /// The index of the left child node in the node array, or <c>-1</c> if none exists.
    /// </summary>
    public int Left;

    /// <summary>
    /// The index of the right child node in the node array, or <c>-1</c> if none exists.
    /// </summary>
    public int Right;

    /// <summary>
    /// Indicates whether this node is a leaf node. 
    /// If <c>true</c>, <see cref="Value"/> holds a valid symbol.
    /// </summary>
    public bool IsLeaf;
}
