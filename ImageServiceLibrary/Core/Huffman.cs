using ImageServiceLibrary.Models;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ImageServiceLibrary.Core;

/// <summary>
/// Provides functionality for compressing and decompressing data using canonical Huffman coding.
/// </summary>
public static unsafe class Huffman {
    /// <summary>
    /// Maximum allowed length of Huffman codes.
    /// </summary>
    public static int MaxCodeLength = 39;

    /// <summary>
    /// Compresses the input data using canonical Huffman codes.
    /// </summary>
    /// <param name="input">The input byte array to compress.</param>
    /// <returns>
    /// A tuple containing three elements:
    /// 1. <c>CompressedData</c>: The compressed byte array.
    /// 2. <c>TreeData</c>: The serialized canonical Huffman tree used for decompression.
    /// 3. <c>OriginalLength</c>: The length of the original input array.
    /// </returns>
    public static (byte[] CompressedData, byte[] TreeData, int OriginalLength) Compress(byte[] input) {
        if (input == null || input.Length == 0)
            return (Array.Empty<byte>(), Array.Empty<byte>(), 0);

        // Build frequency table
        Span<int> freq = stackalloc int[256];
        if (input.Length < 1 << 20) { // < 1 MiB -> simple single-threaded count 
            for (int i = 0; i < input.Length; ++i) freq[input[i]]++;
        }
        else
        {
            int[] shared = new int[256];
            var ranges = Partitioner.Create(0, input.Length, 1 << 20); // 1 MiB chunks
            Parallel.ForEach(
                ranges,
                () => new int[256],
                (range, _, local) => {
                    int s = range.Item1, e = range.Item2;
                    for (int i = s; i < e; i++) local[input[i]]++;
                    return local;
                },
                local => {
                    for (int i = 0; i < 256; i++)
                        if (local[i] != 0) Interlocked.Add(ref shared[i], local[i]);
                });
            for (int i = 0; i < 256; i++) freq[i] = shared[i];
        }

        // Build leaves
        var nodes = new List<HuffmanNode>(256);
        var pq = new PriorityQueue<int, int>();
        for (int s = 0; s < 256; ++s) {
            int f = freq[s];
            if (f > 0) {
                nodes.Add(new HuffmanNode { Value = (byte)s, Frequency = f, Left = -1, Right = -1, IsLeaf = true });
                pq.Enqueue(nodes.Count - 1, f);
            }
        }

        if (nodes.Count == 0)
            return (Array.Empty<byte>(), Array.Empty<byte>(), 0);

        // Build internal nodes
        while (pq.Count > 1) {
            int left = pq.Dequeue();
            int right = pq.Dequeue();
            nodes.Add(new HuffmanNode {
                Left = left,
                Right = right,
                Frequency = nodes[left].Frequency + nodes[right].Frequency,
                IsLeaf = false
            });
            pq.Enqueue(nodes.Count - 1, nodes[^1].Frequency);
        }

        int rootIdx = pq.Dequeue();

        // Build raw codes
        Span<Code> codes = stackalloc Code[256];
        if (nodes[rootIdx].IsLeaf)
            codes[nodes[rootIdx].Value] = new Code(0, 1);
        else
            BuildCodesIterative(nodes, rootIdx, ref codes);

        // Limit lengths and canonicalize
        LimitAndCanonicalize(ref codes);

        // Encode input
        int inputLength = input.Length;
        ulong bitBuffer = 0;
        uint bitCount = 0;
        var output = new List<byte>(inputLength * 3 / 2);

        for (int i = 0; i < inputLength; ++i) {
            ref var c = ref codes[input[i]];
            bitBuffer = bitBuffer << (int)c.Length | c.Bits;
            bitCount += c.Length;

            while (bitCount >= 8) {
                int shift = (int)(bitCount - 8);
                output.Add((byte)(bitBuffer >> shift));
                bitCount -= 8;
                bitBuffer &= (1UL << shift) - 1;
            }
        }

        if (bitCount > 0)
            output.Add((byte)(bitBuffer << (int)(8 - bitCount)));

        // Serialize canonical tree (matches emitted codes)
        var treeData = SerializeTreeFromCodes(codes);

        return (output.ToArray(), treeData.ToArray(), inputLength);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static void LimitAndCanonicalize(ref Span<Code> codes) {
        Span<int> lengthCounts = stackalloc int[MaxCodeLength + 1];

        for (int i = 0; i < codes.Length; i++) {
            ref var c = ref codes[i];
            if (c.Length > 0) {
                if (c.Length > MaxCodeLength) c.Length = (uint)MaxCodeLength;
                lengthCounts[(int)c.Length]++;
            }
        }

        Span<ulong> nextCode = stackalloc ulong[MaxCodeLength + 1];
        ulong code = 0;
        for (int bits = 1; bits <= MaxCodeLength; bits++) {
            code = code + (ulong)lengthCounts[bits - 1] << 1;
            nextCode[bits] = code;
        }

        for (int i = 0; i < codes.Length; i++) {
            ref var c = ref codes[i];
            if (c.Length > 0) {
                int len = (int)c.Length;
                c.Bits = nextCode[len];
                nextCode[len]++;
            }
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static void BuildCodesIterative(List<HuffmanNode> nodes, int rootIdx, ref Span<Code> codes) {
        var stack = new Stack<StackItem>(32);
        stack.Push(new StackItem(rootIdx, 0, 0));
        var span = CollectionsMarshal.AsSpan(nodes);

        while (stack.Count > 0) {
            var item = stack.Pop();
            ref var node = ref span[item.NodeIndex];
            if (node.IsLeaf) {
                uint len = item.Length == 0 ? 1u : item.Length;
                codes[node.Value] = new Code(item.Bits, len);
                continue;
            }
            uint nextLen = item.Length + 1;
            if (node.Right != -1)
                stack.Push(new StackItem(node.Right, item.Bits << 1 | 1, nextLen));
            if (node.Left != -1)
                stack.Push(new StackItem(node.Left, item.Bits << 1, nextLen));
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static List<byte> SerializeTreeFromCodes(Span<Code> codes) {
        var (nodes, rootIdx) = BuildTreeFromCodes(codes);
        return SerializeTree(nodes, rootIdx);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static (List<HuffmanNode> nodes, int rootIdx) BuildTreeFromCodes(Span<Code> codes) {
        var nodes = new List<HuffmanNode> { new HuffmanNode { Left = -1, Right = -1, IsLeaf = false } };
        int rootIdx = 0;

        for (int sym = 0; sym < codes.Length; sym++) {
            uint L = codes[sym].Length;
            if (L == 0) 
                continue;
            ulong val = codes[sym].Bits;
            int cur = rootIdx;

            for (int b = (int)L - 1; b >= 0; b--) {
                int bit = (int)(val >> b & 1UL);
                var span = CollectionsMarshal.AsSpan(nodes);
                ref var n = ref span[cur];
                int next = bit == 0 ? n.Left : n.Right;
                if (next == -1) {
                    next = nodes.Count;
                    if (bit == 0) 
                        n.Left = next;
                    else
                        n.Right = next;
                    nodes.Add(new HuffmanNode { Left = -1, Right = -1, IsLeaf = false });
                }
                cur = next;
            }

            var span2 = CollectionsMarshal.AsSpan(nodes);
            ref var leaf = ref span2[cur];
            leaf.IsLeaf = true;
            leaf.Value = (byte)sym;
        }

        return (nodes, rootIdx);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static List<byte> SerializeTree(List<HuffmanNode> nodes, int rootIdx) {
        var outBytes = new List<byte>(nodes.Count * 2);
        var st = new Stack<int>();
        st.Push(rootIdx);
        var span = CollectionsMarshal.AsSpan(nodes);

        while (st.Count > 0) {
            int idx = st.Pop();
            ref var n = ref span[idx];

            if (n.IsLeaf) {
                outBytes.Add(1);
                outBytes.Add(n.Value);
            }
            else {
                outBytes.Add(0);
                if (n.Right != -1) st.Push(n.Right);
                if (n.Left != -1) st.Push(n.Left);
            }
        }

        return outBytes;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static List<HuffmanNode> DeserializeToPool(byte[] treeData, out int rootIdx) {
        if (treeData == null) 
            throw new ArgumentNullException(nameof(treeData));
        var nodes = new List<HuffmanNode>(treeData.Length);
        var stack = new Stack<int>();
        int i = 0;
        rootIdx = -1;

        while (i < treeData.Length) {
            int idx = nodes.Count;
            byte marker = treeData[i++];
            if (marker == 1) {
                if (i >= treeData.Length)
                    throw new ArgumentException("Invalid tree data");
                byte value = treeData[i++];
                nodes.Add(new HuffmanNode { Value = value, Left = -1, Right = -1, IsLeaf = true });
            }
            else {
                nodes.Add(new HuffmanNode { Value = 0, Left = -1, Right = -1, IsLeaf = false });
            }

            if (rootIdx == -1)
                rootIdx = idx;
            var span = CollectionsMarshal.AsSpan(nodes);

            if (stack.Count > 0) {
                int parent = stack.Peek();
                ref var p = ref span[parent];
                if (p.Left == -1) 
                    p.Left = idx;
                else 
                    { p.Right = idx; stack.Pop(); }
            }

            if (!nodes[idx].IsLeaf) 
                stack.Push(idx);
        }

        return nodes;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static void RefillBuffer(byte[] compressed, ref int readPos, ref ulong bitBuffer, ref int bitCount) {
        while (bitCount <= 56 && readPos < compressed.Length) {
            bitBuffer |= (ulong)compressed[readPos++] << 56 - bitCount;
            bitCount += 8;
        }
    }

    // Fast lookup-based decompression
    /// <summary>
    /// Decompresses data that was compressed using canonical Huffman coding.
    /// </summary>
    /// <param name="compressed">
    /// The compressed byte array. Can be <c>null</c>, in which case it is treated as empty.
    /// </param>
    /// <param name="treeData">
    /// The serialized canonical Huffman tree used during compression. Must not be <c>null</c>.
    /// </param>
    /// <param name="originalLength">
    /// The length of the original uncompressed data.
    /// </param>
    /// <returns>
    /// A byte array containing the decompressed data. The length of the returned array
    /// is equal to <paramref name="originalLength"/>.
    /// </returns>
    /// <remarks>
    /// This method uses a fast lookup-based Huffman decompression algorithm. It reconstructs
    /// the Huffman tree from <paramref name="treeData"/> and decodes the <paramref name="compressed"/>
    /// byte array accordingly. For performance, it leverages a bit buffer and precomputed
    /// lookup table for the first 12 bits of the Huffman codes.
    /// </remarks>
    public static byte[] Decompress(byte[] compressed, byte[] treeData, int originalLength) {
        if (originalLength == 0) 
            return Array.Empty<byte>();
        ArgumentNullException.ThrowIfNull(treeData);
        if (compressed == null)
            compressed = Array.Empty<byte>();

        var nodes = DeserializeToPool(treeData, out int rootIdx);

        if (nodes[rootIdx].IsLeaf) {
            var output = new byte[originalLength];
            byte v = nodes[rootIdx].Value;
            for (int j = 0; j < originalLength; j++)
                output[j] = v;
            return output;
        }

        const int LOOKUP_BITS = 12;
        int LOOKUP_SIZE = 1 << LOOKUP_BITS;
        var lookup = new (byte symbol, byte length)[LOOKUP_SIZE];

        for (int prefix = 0; prefix < LOOKUP_SIZE; ++prefix) {
            int nodeIdx = rootIdx;
            bool matched = false;
            for (int b = 0; b < LOOKUP_BITS; ++b) {
                int bit = prefix >> LOOKUP_BITS - 1 - b & 1;
                nodeIdx = bit == 0 ? nodes[nodeIdx].Left : nodes[nodeIdx].Right;
                if (nodeIdx < 0) { 
                    nodeIdx = rootIdx;
                    break;
                }
                if (nodes[nodeIdx].IsLeaf) { 
                    lookup[prefix] = (nodes[nodeIdx].Value, (byte)(b + 1));
                    matched = true; 
                    break; 
                }
            }
            if (!matched)
                lookup[prefix] = (0, 0);
        }

        var outBuf2 = new byte[originalLength];
        int outIdx2 = 0, readPos2 = 0;
        ulong bitBuffer2 = 0;
        int bitCount2 = 0;

        RefillBuffer(compressed, ref readPos2, ref bitBuffer2, ref bitCount2);

        while (outIdx2 < originalLength) {
            if (bitCount2 >= LOOKUP_BITS) {
                int idx = (int)(bitBuffer2 >> 64 - LOOKUP_BITS);
                var entry = lookup[idx];
                if (entry.length > 0 && entry.length <= bitCount2) {
                    outBuf2[outIdx2++] = entry.symbol;
                    bitBuffer2 <<= entry.length;
                    bitCount2 -= entry.length;
                    if (bitCount2 < LOOKUP_BITS && readPos2 < compressed.Length) 
                        RefillBuffer(compressed, ref readPos2, ref bitBuffer2, ref bitCount2);
                    continue;
                }
            }

            int nodeIdx = rootIdx;
            while (!nodes[nodeIdx].IsLeaf) {
                int bit = bitCount2 > 0 ? (int)(bitBuffer2 >> 63 & 1UL) : 0;
                if (bitCount2 > 0) { 
                    bitBuffer2 <<= 1;
                    bitCount2--; 
                }
                nodeIdx = bit == 0 
                        ? nodes[nodeIdx].Left 
                        : nodes[nodeIdx].Right;
                if (bitCount2 < 32 && readPos2 < compressed.Length) 
                    RefillBuffer(compressed, ref readPos2, ref bitBuffer2, ref bitCount2);
            }
            outBuf2[outIdx2++] = nodes[nodeIdx].Value;
        }
        return outBuf2;
    }
}
