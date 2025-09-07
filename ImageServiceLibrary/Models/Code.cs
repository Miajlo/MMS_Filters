namespace ImageServiceLibrary.Models;


/// <summary>
/// Represents a Huffman code, consisting of a bit pattern and its effective length.
/// </summary>
public struct Code {
    /// <summary>
    /// Initializes a new instance of the <see cref="Code"/> struct.
    /// </summary>
    /// <param name="bits">
    /// The bit sequence representing the Huffman code. 
    /// Only the least significant <paramref name="length"/> bits are valid.
    /// </param>
    /// <param name="length">
    /// The number of valid bits in <paramref name="bits"/>.
    /// </param>
    public Code(ulong bits, uint length) {
        Bits = bits;
        Length = length;
    }

    /// <summary>
    /// Gets or sets the bit sequence representing the Huffman code.
    /// Only the least significant <see cref="Length"/> bits are valid.
    /// </summary>
    public ulong Bits { get; set; }

    /// <summary>
    /// Gets or sets the number of valid bits in the Huffman code.
    /// </summary>
    public uint Length { get; set; }
}
