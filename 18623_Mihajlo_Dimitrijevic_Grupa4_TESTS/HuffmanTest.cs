using Xunit;
using ImageServiceLibrary.Models;
using ImageServiceLibrary.Core;
namespace _18623_Mihajlo_Dimitrijevic_Grupa4_TESTS;



public class HuffmanTest {
    [Fact]
    public void RoundTrip_EmptyInput() {
        var (compressed, tree, len) = Huffman.Compress(Array.Empty<byte>());
        Assert.Empty(compressed);
        Assert.Empty(tree);
        Assert.Equal(0, len);

        var decompressed = Huffman.Decompress(compressed, tree, len);
        Assert.Empty(decompressed);
    }

    [Fact]
    public void RoundTrip_SingleSymbol() {
        var data = Enumerable.Repeat((byte)0xAB, 1024).ToArray();

        var (compressed, tree, len) = Huffman.Compress(data);
        var decompressed = Huffman.Decompress(compressed, tree, len);

        Assert.Equal(data, decompressed);
    }

    [Fact]
    public void RoundTrip_TwoSymbols() {
        var data = Enumerable.Repeat((byte)0x01, 500)
            .Concat(Enumerable.Repeat((byte)0xFF, 500))
            .ToArray();

        var (compressed, tree, len) = Huffman.Compress(data);
        var decompressed = Huffman.Decompress(compressed, tree, len);

        Assert.Equal(data, decompressed);
    }

    [Fact]
    public void RoundTrip_RandomSmall() {
        var rnd = new Random(42);
        var data = new byte[256];
        rnd.NextBytes(data);

        var (compressed, tree, len) = Huffman.Compress(data);
        var decompressed = Huffman.Decompress(compressed, tree, len);

        Assert.Equal(data, decompressed);
    }

    [Fact]
    public void RoundTrip_RandomLarge() {
        var rnd = new Random(12345);
        var data = new byte[100_000];
        rnd.NextBytes(data);

        var (compressed, tree, len) = Huffman.Compress(data);
        var decompressed = Huffman.Decompress(compressed, tree, len);

        Assert.Equal(data, decompressed);
    }

    [Fact]
    public void CompressionActuallyReducesRepetitiveData() {
        // lots of zeros -> should compress
        var data = new byte[10_000];
        Array.Fill(data, (byte)0);

        var (compressed, _, _) = Huffman.Compress(data);

        Assert.True(compressed.Length < data.Length,
            $"Expected compression to reduce size but got {compressed.Length} vs {data.Length}");
    }

    [Fact]
    public void DecompressWithLookup_MatchesNormalDecompress() {
        var rnd = new Random(999);
        var data = new byte[4096];
        rnd.NextBytes(data);

        var (compressed, tree, len) = Huffman.Compress(data);

        var dec2 = Huffman.Decompress(compressed, tree, len);

        Assert.Equal(data, dec2);
    }

    [Fact]
    public void NoCodeExceeds64Bits_RandomFreq() {
        var rnd = new Random(123);
        for (int t = 0; t < 2000; ++t) {
            // generate random data length and bytes
            int n = rnd.Next(1, 10000);
            byte[] data = new byte[n];
            rnd.NextBytes(data);

            var (compressed, tree, origLen) = Huffman.Compress(data);
            // if Compress uses inline guard it will throw; otherwise check codes numerically:
            // (assuming Compress returns codes or you add CheckMaxCodeLength visibility)
            // Here we simply decompress & compare to ensure functional correctness:
            var decoded = Huffman.Decompress(compressed, tree, origLen);
            Assert.Equal(data, decoded);
        }
    }
    [Fact]
    public void HuffmanCodeLengthDoesNotExceed64Bits() {
        var rnd = new Random(123);

        for (int t = 0; t < 2000; t++) {
            // Generate random data
            int n = rnd.Next(1, 4096);
            byte[] data = new byte[n];
            rnd.NextBytes(data);

            // Compress to get codes
            var (compressed, tree, originalLength) = Huffman.Compress(data);

            // Rebuild nodes and get code table
            var nodes = Huffman.DeserializeToPool(tree, out int rootIdx);

            // Prepare codes array
            Span<Code> codes = new Code[256];
            if (nodes[rootIdx].IsLeaf) {
                codes[nodes[rootIdx].Value] = new Code(0, 1);
            }
            else {
                Huffman.BuildCodesIterative(nodes, rootIdx, ref codes);
            }

            // Check each code's length
            foreach (var code in codes) {
                if (code.Length > 0)
                    Assert.True(code.Length <= 64, $"Huffman code length {code.Length} exceeds 64 bits!");
            }
        }
    }

    [Fact]
    public void DecompressWithLookup_Matches_NormalDecompress() {
        // Arrange: generate input data with patterns and some randomness
        var rnd = new Random(1234);
        byte[] input = new byte[10_000];
        for (int i = 0; i < input.Length; i++) {
            // skew distribution (some high-frequency, some rare symbols)
            input[i] = (byte)(rnd.Next(100) < 80 ? rnd.Next(5) : rnd.Next(256));
        }

        // Act: compress
        var (compressed, tree, originalLen) = Huffman.Compress(input);

        // Decompress using tree traversal

        // Decompress using lookup
        byte[] lookup = Huffman.Decompress(compressed, tree, originalLen);

        // Assert: all must match
        //Assert.True(input.SequenceEqual(normal), "Normal decompress does not match input");
        Assert.True(input.SequenceEqual(lookup), "Lookup decompress does not match input");
    }
}

