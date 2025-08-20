using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace ImageServiceLibrary;

public class HuffmanNode {
    public byte Symbol { get; set; }
    public int Frequency { get; set; }
    public HuffmanNode? Left { get; set; }
    public HuffmanNode? Right { get; set; }

    public bool IsLeaf => Left == null && Right == null;

    public readonly struct HuffmanCode {
        public readonly uint Bits;
        public readonly byte Length;

        public HuffmanCode(uint bits, byte length) {
            Bits = bits;
            Length = length;
        }
    }

    // Priority structure for deterministic ordering
    private readonly record struct NodePriority(int Frequency, int Order) : IComparable<NodePriority> {
        public int CompareTo(NodePriority other) {
            int cmp = Frequency.CompareTo(other.Frequency);
            return cmp != 0 ? cmp : Order.CompareTo(other.Order);
        }
    }

    public static HuffmanNode BuildTree(int[] frequencies) {
        // Count non-zero frequencies
        int nonZeroCount = 0;
        for (int i = 0; i < 256; i++) {
            if (frequencies[i] > 0) nonZeroCount++;
        }

        if (nonZeroCount == 0)
            throw new InvalidOperationException("Cannot build Huffman tree from empty data.");

        // Handle single symbol case
        if (nonZeroCount == 1) {
            for (int i = 0; i < 256; i++) {
                if (frequencies[i] > 0) {
                    return new HuffmanNode {
                        Left = new HuffmanNode { Symbol = (byte)i, Frequency = frequencies[i] },
                        Right = new HuffmanNode { Symbol = 0, Frequency = 0 }, // Dummy node
                        Frequency = frequencies[i]
                    };
                }
            }
        }

        var priorityQueue = new PriorityQueue<HuffmanNode, NodePriority>(nonZeroCount * 2);
        int order = 0;

        // Add leaf nodes to priority queue
        for (int i = 0; i < 256; i++) {
            if (frequencies[i] > 0) {
                var node = new HuffmanNode {
                    Symbol = (byte)i,
                    Frequency = frequencies[i]
                };
                priorityQueue.Enqueue(node, new NodePriority(frequencies[i], order++));
            }
        }

        // Build tree bottom-up
        while (priorityQueue.Count > 1) {
            var node1 = priorityQueue.Dequeue();
            var node2 = priorityQueue.Dequeue();

            var parent = new HuffmanNode {
                Left = node1,
                Right = node2,
                Frequency = node1.Frequency + node2.Frequency
            };

            priorityQueue.Enqueue(parent, new NodePriority(parent.Frequency, order++));
        }

        return priorityQueue.Dequeue();
    }

    public static HuffmanCode[] GenerateCodes(HuffmanNode root) {
        var codes = new HuffmanCode[256];

        if (root.IsLeaf) {
            // Single symbol case
            codes[root.Symbol] = new HuffmanCode(0, 1);
            return codes;
        }

        GenerateCodesRecursive(root, 0, 0, codes);
        return codes;
    }

    private static void GenerateCodesRecursive(HuffmanNode node, uint code, byte depth, HuffmanCode[] codes) {
        if (node.IsLeaf) {
            codes[node.Symbol] = new HuffmanCode(code, depth);
            return;
        }

        if (node.Left != null)
            GenerateCodesRecursive(node.Left, code << 1, (byte)(depth + 1), codes);
        if (node.Right != null)
            GenerateCodesRecursive(node.Right, (code << 1) | 1, (byte)(depth + 1), codes);
    }

    public static byte[] Compress(byte[] data, out HuffmanNode root) {
        // Calculate frequencies with better parallelization
        var frequencies = CalculateFrequencies(data);

        root = BuildTree(frequencies);
        var codes = GenerateCodes(root);

        // Calculate total bit length
        long totalBits = 0;
        for (int i = 0; i < data.Length; i++) {
            totalBits += codes[data[i]].Length;
        }

        int byteCount = (int)((totalBits + 7) / 8);
        var compressed = new byte[byteCount];

        // Compress data
        int bitPos = 0;
        for (int i = 0; i < data.Length; i++) {
            var code = codes[data[i]];
            WriteBits(compressed, ref bitPos, code.Bits, code.Length);
        }

        return compressed;
    }

    private static int[] CalculateFrequencies(byte[] data) {
        var frequencies = new int[256];

        if (data.Length < 10000) {
            // Single-threaded for small data
            for (int i = 0; i < data.Length; i++) {
                frequencies[data[i]]++;
            }
        }
        else {
            // Multi-threaded for large data
            int threadCount = Math.Min(Environment.ProcessorCount, 4);
            var localFreqs = new int[threadCount][];

            Parallel.For(0, threadCount, threadIndex => {
                localFreqs[threadIndex] = new int[256];
                var localFreq = localFreqs[threadIndex];

                int start = threadIndex * data.Length / threadCount;
                int end = (threadIndex + 1) * data.Length / threadCount;

                for (int i = start; i < end; i++) {
                    localFreq[data[i]]++;
                }
            });

            // Merge results
            for (int i = 0; i < 256; i++) {
                for (int t = 0; t < threadCount; t++) {
                    frequencies[i] += localFreqs[t][i];
                }
            }
        }

        return frequencies;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteBits(byte[] buffer, ref int bitPos, uint bits, int length) {
        for (int i = length - 1; i >= 0; i--) {
            int byteIndex = bitPos / 8;
            int bitIndex = 7 - (bitPos % 8);

            if (((bits >> i) & 1) == 1) {
                buffer[byteIndex] |= (byte)(1 << bitIndex);
            }
            bitPos++;
        }
    }

    public static byte[] Decompress(byte[] compressed, HuffmanNode root, int originalLength) {
        if (originalLength == 0) return Array.Empty<byte>();

        var result = new byte[originalLength];
        var node = root;
        int resultIndex = 0;

        // Handle single symbol case
        if (root.IsLeaf) {
            Array.Fill(result, root.Symbol);
            return result;
        }

        for (int byteIndex = 0; byteIndex < compressed.Length; byteIndex++) {
            byte compressedByte = compressed[byteIndex];
            for (int bit = 7; bit >= 0; bit--) {
                int bitValue = (compressedByte >> bit) & 1;
                node = bitValue == 0 ? node.Left! : node.Right!;

                if (node.IsLeaf) {
                    result[resultIndex++] = node.Symbol;
                    if (resultIndex == originalLength) {
                        return result;
                    }
                    node = root;
                }
            }
        }

        // Trim result if needed
        if (resultIndex < originalLength) {
            Array.Resize(ref result, resultIndex);
        }

        return result;
    }
}