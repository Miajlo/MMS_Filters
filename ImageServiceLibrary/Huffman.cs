using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class Huffman {
    private class Node {
        public byte? Value;
        public int Frequency;
        public Node Left;
        public Node Right;
        public bool IsLeaf => Value.HasValue;
    }

    public static (byte[] CompressedData, byte[] TreeData, int OriginalLength) Compress(byte[] input) {
        if (input == null || input.Length == 0) return (Array.Empty<byte>(), Array.Empty<byte>(), 0);

        // Build frequency table
        var freq = new int[256];
        foreach (var b in input) freq[b]++;

        // Build Huffman tree
        var nodes = new List<Node>();
        for (int i = 0; i < 256; i++)
            if (freq[i] > 0) nodes.Add(new Node { Value = (byte)i, Frequency = freq[i] });

        while (nodes.Count > 1) {
            nodes.Sort((a, b) => a.Frequency - b.Frequency);
            var left = nodes[0];
            var right = nodes[1];
            nodes.RemoveRange(0, 2);
            nodes.Add(new Node { Left = left, Right = right, Frequency = left.Frequency + right.Frequency });
        }

        var root = nodes[0];

        // Build code table
        var codes = new Dictionary<byte, List<bool>>();
        void BuildCodes(Node node, List<bool> prefix) {
            if (node.IsLeaf) { codes[node.Value.Value] = new List<bool>(prefix); return; }
            prefix.Add(false); BuildCodes(node.Left, prefix); prefix.RemoveAt(prefix.Count - 1);
            prefix.Add(true); BuildCodes(node.Right, prefix); prefix.RemoveAt(prefix.Count - 1);
        }
        BuildCodes(root, new List<bool>());

        // Encode data
        var bitList = new List<bool>();
        foreach (var b in input) bitList.AddRange(codes[b]);

        // Convert bits to bytes
        int byteLen = (bitList.Count + 7) / 8;
        var compressed = new byte[byteLen];
        for (int i = 0; i < bitList.Count; i++) {
            if (bitList[i]) compressed[i / 8] |= (byte)(1 << (7 - (i % 8)));
        }

        // Serialize tree (simple pre-order)
        var treeBytes = new List<byte>();
        void Serialize(Node node) {
            if (node.IsLeaf) {
                treeBytes.Add(1);
                treeBytes.Add(node.Value.Value);
            }
            else {
                treeBytes.Add(0);
                Serialize(node.Left);
                Serialize(node.Right);
            }
        }
        Serialize(root);

        return (compressed, treeBytes.ToArray(), input.Length);
    }

    public static byte[] Decompress(byte[] compressed, byte[] treeData, int originalLength) {
        if (compressed == null || compressed.Length == 0) return Array.Empty<byte>();

        // Deserialize tree
        int pos = 0;
        Node Deserialize() {
            if (treeData[pos++] == 1) return new Node { Value = treeData[pos++] };
            var left = Deserialize();
            var right = Deserialize();
            return new Node { Left = left, Right = right };
        }
        var root = Deserialize();

        // Read bits
        var output = new byte[originalLength];
        int outIndex = 0;
        Node current = root;
        for (int i = 0; i < compressed.Length * 8 && outIndex < originalLength; i++) {
            bool bit = (compressed[i / 8] & (1 << (7 - (i % 8)))) != 0;
            current = bit ? current.Right : current.Left;
            if (current.IsLeaf) {
                output[outIndex++] = current.Value.Value;
                current = root;
            }
        }

        return output;
    }
}
