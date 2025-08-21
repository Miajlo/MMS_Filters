using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace ImageServiceLibrary;
public struct Code { 
    public Code(int bits, int lenght) {
        Bits = bits;
        Length = lenght;
    }

    public int Bits { get; set; }
    public int Length { get; set; }
} // Bits = packed bits, Length = number of bits
public static unsafe class Huffman {
    private struct StackItem {
        public int NodeIndex;
        public int Bits;
        public int Length;
        public StackItem(int nodeIndex, int bits, int length) {
            NodeIndex = nodeIndex; Bits = bits; Length = length;
        }
    }
    private struct Node {
        public byte Value;      // valid only when IsLeaf == true
        public int Frequency;
        public int Left;        // index of left child or -1
        public int Right;       // index of right child or -1
        public bool IsLeaf;
    }
    public static (byte[] CompressedData, byte[] TreeData, int OriginalLength) Compress(byte[] input) {
        if (input == null || input.Length == 0) return (Array.Empty<byte>(), Array.Empty<byte>(), 0);

        // Build frequency table
        Span<int> freq = stackalloc int[256];
        for (int i = 0; i < input.Length; ++i) freq[input[i]]++;

        // Build leaves into node pool and priority queue of indices
        var nodes = new List<Node>(256);
        var pq = new PriorityQueue<int, int>(); // stores nodeIndex with priority = frequency

        for (int s = 0; s < 256; ++s) {
            int f = freq[s];
            if (f > 0) {
                nodes.Add(new Node { Value = (byte)s, Frequency = f, Left = -1, Right = -1, IsLeaf = true });
                pq.Enqueue(nodes.Count - 1, f);
            }
        }

        if (nodes.Count == 0) return (Array.Empty<byte>(), Array.Empty<byte>(), 0);

        // Build internal nodes
        while (pq.Count > 1) {
            int leftIdx = pq.Dequeue();
            int rightIdx = pq.Dequeue();

            var parent = new Node {
                Left = leftIdx,
                Right = rightIdx,
                Frequency = nodes[leftIdx].Frequency + nodes[rightIdx].Frequency,
                IsLeaf = false,
                Value = 0
            };

            nodes.Add(parent);
            pq.Enqueue(nodes.Count - 1, parent.Frequency);
        }

        int rootIdx = pq.Dequeue();

        // Build code table (span of 256 codes)
        Span<Code> codes = stackalloc Code[256];

        // Special-case: single symbol tree -> give it a 1-bit code (0)
        if (nodes[rootIdx].IsLeaf) {
            codes[nodes[rootIdx].Value] = new Code(0, 1);
        }
        else {
            BuildCodesIterative(nodes, rootIdx, ref codes);
        }

        // Encode input into bits (MSB-first per-code)
        int inputLength = input.Length;
        int bitCount = 0;
        ulong bitBuffer = 0;
        var output = new List<byte>((inputLength * 3) / 2); // heuristic reserve

        // using safe indexing loop — simple and efficient
        for (int i = 0; i < inputLength; ++i) {
            byte b = input[i];
            ref var code = ref codes[b];   // avoid struct copy
            int bits = code.Bits;
            int len = code.Length;

            bitBuffer = (bitBuffer << len) | (uint)bits;
            bitCount += len;

            // flush whole bytes
            while (bitCount >= 8) {
                bitCount -= 8;
                output.Add((byte)(bitBuffer >> bitCount));
                if (bitCount > 0)
                    bitBuffer &= (1UL << bitCount) - 1;
                else
                    bitBuffer = 0;
            }
        }

        // flush remaining bits (pad LSBs with zeros)
        if (bitCount > 0) {
            output.Add((byte)(bitBuffer << (8 - bitCount)));
        }

        var compressed = output.ToArray();

        // Serialize tree (pre-order) using indices stack
        var treeBytesList = SerializeTree(nodes, rootIdx);

        return (compressed, treeBytesList.ToArray(), input.Length);
    }

    // Iterative code builder using node indices and a small StackItem struct
    static void BuildCodesIterative(List<Node> nodes, int rootIdx, ref Span<Code> codes) {
        var stack = new Stack<StackItem>(32);
        stack.Push(new StackItem(rootIdx, 0, 0));
        var span = CollectionsMarshal.AsSpan(nodes);

        while (stack.Count > 0) {
            var item = stack.Pop();
            ref var node = ref span[item.NodeIndex];

            if (node.IsLeaf) {
                // For safety, if a leaf ended up with length 0 (single symbol), give length 1
                int length = item.Length == 0 ? 1 : item.Length;
                codes[node.Value] = new Code(item.Bits, length);
                continue;
            }

            int nextLength = item.Length + 1;
            // push right then left so left is processed first when popped
            if (node.Right != -1) stack.Push(new StackItem(node.Right, (item.Bits << 1) | 1, nextLength));
            if (node.Left != -1) stack.Push(new StackItem(node.Left, (item.Bits << 1), nextLength));
        }
    }

    // Serialize tree using index-based stack (preorder: 1,symbol for leaf; 0 for internal)
    static List<byte> SerializeTree(List<Node> nodes, int rootIdx) {
        var outBytes = new List<byte>(nodes.Count * 2);
        var st = new Stack<int>(32);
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
                // push right first so left is serialized first (pre-order)
                if (n.Right != -1) st.Push(n.Right);
                if (n.Left != -1) st.Push(n.Left);
            }
        }

        return outBytes;
    }



    // Helpers used by both decompressors
    // Deserializes preorder-format treeData (1, symbol) for leaves and 0 for internal nodes
    // into a pool (List<Node>) where children are indices and returns root index via out.
    static List<Node> DeserializeToPool(byte[] treeData, out int rootIdx) {
        if (treeData == null) throw new ArgumentNullException(nameof(treeData));
        var nodes = new List<Node>(treeData.Length);
        var stack = new Stack<int>();
        int i = 0;
        rootIdx = -1;

        while (i < treeData.Length) {
            int idx = nodes.Count;
            byte marker = treeData[i++];

            if (marker == 1) {
                if (i >= treeData.Length) throw new ArgumentException("Invalid tree data");
                byte value = treeData[i++];
                // Note: adapt this if your Node struct stores Value as nullable
                nodes.Add(new Node { Value = value, Left = -1, Right = -1, IsLeaf = true });
            }
            else {
                nodes.Add(new Node { Value = 0, Left = -1, Right = -1, IsLeaf = false });
            }

            if (rootIdx == -1) rootIdx = idx;

            var nodesSpan = CollectionsMarshal.AsSpan(nodes);

            if (stack.Count > 0) {
                int parent = stack.Peek();
                ref var p = ref nodesSpan[parent];
                if (p.Left == -1)
                    p.Left = idx;
                else {
                    p.Right = idx;
                    stack.Pop();
                }
            }

            if (!nodes[idx].IsLeaf) stack.Push(idx);
        }

        return nodes;
    }

    // Simple bit-buffer refill helper used below (loads bytes into MSB-aligned buffer)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void RefillBuffer(byte[] compressed, ref int readPos, ref ulong bitBuffer, ref int bitCount) {
        // Fill while we have room (keep highest bit of the next byte aligned at buffer MSB)
        while (bitCount <= 56 && readPos < compressed.Length) {
            bitBuffer |= (ulong)compressed[readPos++] << (56 - bitCount);
            bitCount += 8;
        }
    }

    // --------- Decompress (simple, robust, pool-based) ------------
    public static byte[] Decompress(byte[] compressed, byte[] treeData, int originalLength) {
        if (originalLength == 0) return Array.Empty<byte>();
        if (treeData == null) throw new ArgumentNullException(nameof(treeData));
        if (compressed == null) compressed = Array.Empty<byte>();

        // Rebuild pool and root index
        var nodes = DeserializeToPool(treeData, out int rootIdx);

        // Single-symbol tree: emit symbol repeatedly (works even if compressed is empty).
        if (nodes[rootIdx].IsLeaf) {
            var singleOut = new byte[originalLength];
            byte v = nodes[rootIdx].Value;
            for (int j = 0; j < originalLength; ++j) singleOut[j] = v;
            return singleOut;
        }

        var output = new byte[originalLength];
        int outIndex = 0;

        int readPos = 0;
        ulong bitBuffer = 0UL;
        int bitCount = 0;

        // initial fill
        RefillBuffer(compressed, ref readPos, ref bitBuffer, ref bitCount);

        // decode loop: for each output symbol, walk the tree until a leaf is reached
        while (outIndex < originalLength) {
            int nodeIdx = rootIdx;

            // traverse until leaf
            while (!nodes[nodeIdx].IsLeaf) {
                int bit;
                if (bitCount > 0) {
                    // take MSB
                    bit = (int)((bitBuffer >> 63) & 1UL);
                    bitBuffer <<= 1;
                    bitCount--;
                }
                else {
                    // no bits available: treat as zeros (padding)
                    bit = 0;
                }

                nodeIdx = (bit == 0) ? nodes[nodeIdx].Left : nodes[nodeIdx].Right;

                // If we still have compressed bytes, ensure buffer stays filled for performance
                if (bitCount < 32 && readPos < compressed.Length) RefillBuffer(compressed, ref readPos, ref bitBuffer, ref bitCount);
            }

            // leaf reached
            output[outIndex++] = nodes[nodeIdx].Value;
        }

        return output;
    }

    // --------- DecompressWithLookup (fast) ------------
    public static byte[] DecompressWithLookup(byte[] compressed, byte[] treeData, int originalLength) {
        if (originalLength == 0) return Array.Empty<byte>();
        if (treeData == null) throw new ArgumentNullException(nameof(treeData));
        if (compressed == null) compressed = Array.Empty<byte>();

        // Rebuild pool and root index
        var nodes = DeserializeToPool(treeData, out int rootIdx);

        // Single-symbol tree: emit symbol repeatedly (works even if compressed is empty).
        if (nodes[rootIdx].IsLeaf) {
            var singleOut = new byte[originalLength];
            byte v = nodes[rootIdx].Value;
            for (int j = 0; j < originalLength; ++j) singleOut[j] = v;
            return singleOut;
        }

        // Configure lookup table size (tune LOOKUP_BITS for memory/speed tradeoff)
        const int LOOKUP_BITS = 12;
        int LOOKUP_SIZE = 1 << LOOKUP_BITS;
        var lookup = new (byte symbol, byte length)[/*size*/ 1 << LOOKUP_BITS];

        // Build lookup table by walking the pool tree for every prefix
        // If a prefix maps to a leaf within <= LOOKUP_BITS bits, fill it with (symbol,length).
        for (int prefix = 0; prefix < LOOKUP_SIZE; ++prefix) {
            int nodeIdx = rootIdx;
            bool matched = false;
            for (int bitPos = 0; bitPos < LOOKUP_BITS; ++bitPos) {
                int bit = (prefix >> (LOOKUP_BITS - 1 - bitPos)) & 1;
                nodeIdx = (bit == 0) ? nodes[nodeIdx].Left : nodes[nodeIdx].Right;
                if (nodeIdx < 0) { nodeIdx = rootIdx; break; } // defensive
                if (nodes[nodeIdx].IsLeaf) {
                    lookup[prefix] = (nodes[nodeIdx].Value, (byte)(bitPos + 1));
                    matched = true;
                    break;
                }
            }
            if (!matched) lookup[prefix] = (0, 0); // length==0 means "no direct short mapping"
        }

        var output = new byte[originalLength];
        int outIndex = 0;

        int readPos = 0;
        ulong bitBuffer = 0UL;
        int bitCount = 0;

        // initial fill
        RefillBuffer(compressed, ref readPos, ref bitBuffer, ref bitCount);

        while (outIndex < originalLength) {
            if (bitCount >= LOOKUP_BITS) {
                int idx = (int)(bitBuffer >> (64 - LOOKUP_BITS));
                var entry = lookup[idx];
                if (entry.length > 0 && entry.length <= bitCount) {
                    output[outIndex++] = entry.symbol;
                    // consume entry.length bits
                    bitBuffer <<= entry.length;
                    bitCount -= entry.length;
                    if (bitCount < LOOKUP_BITS && readPos < compressed.Length) RefillBuffer(compressed, ref readPos, ref bitBuffer, ref bitCount);
                    continue;
                }
            }

            // fallback to bit-by-bit tree traversal
            int nodeIdx = rootIdx;
            while (!nodes[nodeIdx].IsLeaf) {
                int bit;
                if (bitCount > 0) {
                    bit = (int)((bitBuffer >> 63) & 1UL);
                    bitBuffer <<= 1;
                    bitCount--;
                }
                else {
                    // treat exhausted bytes as zeros (padding)
                    bit = 0;
                }

                nodeIdx = (bit == 0) ? nodes[nodeIdx].Left : nodes[nodeIdx].Right;

                if (bitCount < LOOKUP_BITS && readPos < compressed.Length) RefillBuffer(compressed, ref readPos, ref bitBuffer, ref bitCount);
            }

            output[outIndex++] = nodes[nodeIdx].Value;
        }

        return output;
    }


}
