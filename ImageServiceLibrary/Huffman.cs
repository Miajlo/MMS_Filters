using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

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
    private class Node {
        public byte? Value;
        public int Frequency;
        public Node Left;
        public Node Right;
        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsLeaf => Value.HasValue;
    }

   

    public static (byte[] CompressedData, byte[] TreeData, int OriginalLength) Compress(byte[] input) {
        if (input == null || input.Length == 0) return (Array.Empty<byte>(), Array.Empty<byte>(), 0);

        // Build frequency table
        Span<int> freq = stackalloc int[256];

        unsafe {
            fixed (byte* p = input) // pin the array in memory
            {
                byte* ptr = p;
                for (int i = 0; i < input.Length; ++i) {
                    ++freq[*ptr];

                    ++ptr;               // move pointer
                }
            }
        }
        
        // Build Huffman tree
        var pq = new PriorityQueue<Node, int>();
        for (int i = 0; i < 256; i++) {
            var frq = freq[i];
            if (freq[i] > 0) {
                pq.Enqueue(new Node { Value = (byte)i, Frequency = frq}, frq);
                
            }
        }

        int nodeCount = pq.Count;

        while (pq.Count > 1) {
            var left = pq.Dequeue();
            var right = pq.Dequeue();
            pq.Enqueue(new Node { Left = left, Right = right, Frequency = left.Frequency + right.Frequency },
                       left.Frequency + right.Frequency);
            ++nodeCount;
        }
        var root = pq.Dequeue();

        // Build code table
        Span<Code> codes = stackalloc Code[256];

        BuildCodesIterative(root, ref codes);


        int inputLength = input.Length;
        int bitCount = 0;
        ulong bitBuffer = 0; // buffer to accumulate bits
        var output = new List<byte>(inputLength); // preallocate roughly

        unsafe {
            fixed (byte* p = input) {
                byte* ptr = p;
                byte* end = p + inputLength;

                while (ptr < end) {
                    byte b = *ptr;
                    var code = codes[b];
                    int bits = code.Bits;
                    int len = code.Length;

                    // append code to bit buffer (MSB-first)
                    bitBuffer = (bitBuffer << len) | (uint)bits;
                    bitCount += len;

                    // flush whole bytes from buffer
                    while (bitCount >= 8) {
                        bitCount -= 8;
                        output.Add((byte)(bitBuffer >> bitCount));
                        bitBuffer &= (1UL << bitCount) - 1; // keep remaining bits
                    }

                    ++ptr;
                }
            }
        }

        // flush remaining bits
        if (bitCount > 0) {
            output.Add((byte)(bitBuffer << (8 - bitCount)));
        }

        var compressed = output.ToArray();

        // Serialize tree (simple pre-order)
        Span<byte> treeBytes = stackalloc byte[nodeCount << 1];

        int length = 0;
        SerializeTree(root, ref treeBytes, ref length) ;

        return (compressed, treeBytes.Slice(0, length).ToArray(), input.Length);
    }

    static void BuildCodesIterative(Node root, ref Span<Code> codes) {
        var stack = new Stack<(Node node, int bits, int length)>();
        stack.Push((root, 0, 0));

        while (stack.Count > 0) {
            var (node, bits, length) = stack.Pop();

            if (node.IsLeaf) {
                codes[node.Value.Value] = new Code(bits, length);
            }
            else {
                stack.Push((node.Right, (bits << 1) | 1, length + 1));
                stack.Push((node.Left, bits << 1, length + 1));
            }
        }
    }

    static void SerializeTree(Node root, ref Span<byte> buffer, ref int offset) {
        if (root == null) return;

        var stack = new Stack<Node>();
        stack.Push(root);

        while (stack.Count > 0) {
            var node = stack.Pop();

            if (node.IsLeaf) {
                buffer[offset++] = 1;
                buffer[offset++] = node.Value.Value;
            }
            else {
                buffer[offset++] = 0;
                // push right first so left is processed first (pre-order)
                if (node.Right != null) stack.Push(node.Right);
                if (node.Left != null) stack.Push(node.Left);
            }
        }
    }

    public static unsafe byte[] Decompress(byte[] compressed, byte[] treeData, int originalLength) {
        if (compressed == null || compressed.Length == 0) return Array.Empty<byte>();

        // Deserialize tree
        int pos = 0;
        Node Deserialize() {
            if (treeData[pos++] == 1) return new Node { Value = treeData[pos++] };
            var left = Deserialize();
            var right = Deserialize();
            return new Node { Left = left, Right = right };
        }
        Node root = Deserialize();

        var output = new byte[originalLength];

        fixed (byte* compressedPtr = compressed)
        fixed (byte* outputPtr = output) {
            byte* readPtr = compressedPtr;
            byte* endPtr = compressedPtr + compressed.Length;
            byte* outPtr = outputPtr;
            byte* outEndPtr = outputPtr + originalLength;

            Node current = root;
            ulong bitBuffer = 0;
            int bitCount = 0;

            // Bulk load initial buffer
            void RefillBuffer() {
                while (bitCount <= 56 && readPtr < endPtr) {
                    bitBuffer |= (ulong)(*readPtr++) << (56 - bitCount);
                    bitCount += 8;
                }
            }

            RefillBuffer();

            while (outPtr < outEndPtr) {
                // Navigate tree
                while (!current.IsLeaf) {
                    if (bitCount == 0) {
                        RefillBuffer();
                        if (bitCount == 0) goto Exit; // No more bits
                    }

                    current = (bitBuffer & 0x8000000000000000UL) != 0 ?
                             current.Right : current.Left;
                    bitBuffer <<= 1;
                    bitCount--;
                }

                *outPtr++ = current.Value.Value;
                current = root;
            }

        Exit:;
        }

        return output;
    }

    // Alternative version with lookup table for small trees
    public static byte[] DecompressWithLookup(byte[] compressed, byte[] treeData, int originalLength) {
        if (compressed == null || compressed.Length == 0) return Array.Empty<byte>();

        // Build tree first
        int pos = 0;
        Node Deserialize() {
            if (treeData[pos++] == 1) return new Node { Value = treeData[pos++] };
            var left = Deserialize();
            var right = Deserialize();
            return new Node { Left = left, Right = right };
        }
        Node root = Deserialize();

        // Create lookup table for up to 12-bit prefixes (4KB table)
        const int LOOKUP_BITS = 12;
        const int LOOKUP_SIZE = 1 << LOOKUP_BITS;
        var lookup = new (byte value, int codeLength)[LOOKUP_SIZE];

        // Build lookup table
        void BuildLookup(Node node, int code, int depth) {
            if (node.IsLeaf) {
                // Fill all entries that start with this code
                int shift = LOOKUP_BITS - depth;
                if (shift >= 0) {
                    int start = code << shift;
                    int count = 1 << shift;
                    for (int i = 0; i < count; i++) {
                        lookup[start + i] = (node.Value.Value, depth);
                    }
                }
                return;
            }

            if (depth < LOOKUP_BITS) {
                BuildLookup(node.Left, code << 1, depth + 1);
                BuildLookup(node.Right, (code << 1) | 1, depth + 1);
            }
        }

        BuildLookup(root, 0, 0);

        var output = new byte[originalLength];
        int outIndex = 0;
        int readPos = 0;
        ulong bitBuffer = 0;
        int bitCount = 0;

        // Refill buffer helper
        void RefillBuffer() {
            while (bitCount <= 56 && readPos < compressed.Length) {
                bitBuffer |= (ulong)compressed[readPos++] << (56 - bitCount);
                bitCount += 8;
            }
        }

        RefillBuffer();

        while (outIndex < originalLength && bitCount > 0) {
            // Try lookup table first
            if (bitCount >= LOOKUP_BITS) {
                int lookupIndex = (int)(bitBuffer >> (64 - LOOKUP_BITS));
                var entry = lookup[lookupIndex];

                if (entry.codeLength > 0 && entry.codeLength <= bitCount) {
                    output[outIndex++] = entry.value;
                    bitBuffer <<= entry.codeLength;
                    bitCount -= entry.codeLength;

                    if (bitCount < LOOKUP_BITS) RefillBuffer();
                    continue;
                }
            }

            // Fallback to tree traversal for longer codes
            Node current = root;
            while (!current.IsLeaf && bitCount > 0) {
                current = (bitBuffer & 0x8000000000000000UL) != 0 ?
                         current.Right : current.Left;
                bitBuffer <<= 1;
                bitCount--;
            }

            if (current.IsLeaf) {
                output[outIndex++] = current.Value.Value;
            }

            if (bitCount < LOOKUP_BITS) RefillBuffer();
        }

        return output;
    }

}
