namespace ImageServiceLibrary.Models;

/// <summary>
/// Represents an item on the traversal stack when generating Huffman codes.
/// </summary>
public struct StackItem(int nodeIndex, ulong bits, uint length) {

    /// <summary>
    /// Gets or sets the index of the current node in the Huffman tree.
    /// </summary>
    public int NodeIndex = nodeIndex;

    /// <summary>
    /// Gets or sets the accumulated bit pattern for the Huffman code.
    /// Only the least significant <see cref="Length"/> bits are valid.
    /// </summary>
    public ulong Bits = bits;

    /// <summary>
    /// Gets or sets the number of valid bits in the Huffman code.
    /// </summary>
    public uint Length = length;
}
