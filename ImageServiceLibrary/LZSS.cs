using System;
using System.Runtime.CompilerServices;

public static unsafe class LZSS {
    private const int MAX_OFFSET = 0x0FFF; // 4095
    private const int MIN_MATCH = 3;
    private const int MAX_MATCH = 18;
    private const int MAX_CHAIN = 32;      // tune: smaller -> faster, slightly worse compression
    private const int HASH_BITS = 16;
    private const int HASH_SIZE = 1 << HASH_BITS;
    private const int HASH_MASK = HASH_SIZE - 1;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Hash3(byte a, byte b, byte c) => ((a << 16) ^ (b << 8) ^ c) & HASH_MASK;

    public static byte[] Compress(byte[] src) {
        if (src == null || src.Length == 0) return Array.Empty<byte>();
        int n = src.Length;

        // Preallocate a bit larger output buffer (worst case slightly bigger than input)
        int outCap = n + (n >> 3) + 256;
        byte[] outBuf = new byte[outCap];
        int outPos = 0;

        // hash table + next arrays (classic LZ approach)
        int[] head = new int[HASH_SIZE];
        int[] next = new int[n];
        for (int i = 0; i < HASH_SIZE; ++i) head[i] = -1;
        for (int i = 0; i < n; ++i) next[i] = -1;

        fixed (byte* sp = src)
        fixed (byte* op = outBuf) {
            int i = 0;
            while (i < n) {
                // reserve flag byte
                int flagIndex = outPos++;
                op[flagIndex] = 0; // placeholder
                byte flags = 0;
                int tokens = 0;

                for (int t = 0; t < 8 && i < n; t++) {
                    int bestLen = 0;
                    int bestPos = 0;

                    if (i + MIN_MATCH <= n) {
                        int key = Hash3(sp[i], sp[i + 1], sp[Math.Min(i + 2, n - 1)]);
                        int cand = head[key];
                        int scanned = 0;

                        while (cand != -1 && scanned++ < MAX_CHAIN) {
                            int offset = i - cand;
                            if (offset > 0 && offset <= MAX_OFFSET) {
                                int len = 0;
                                // compare up to MAX_MATCH bytes
                                byte* p1 = sp + cand;
                                byte* p2 = sp + i;
                                int limit = Math.Min(MAX_MATCH, Math.Min(n - cand, n - i));
                                // fast loop unrolled-ish
                                while (len < limit && p1[len] == p2[len]) len++;

                                if (len >= MIN_MATCH && len > bestLen) {
                                    bestLen = len;
                                    bestPos = cand;
                                    if (len == MAX_MATCH) break;
                                }
                            }
                            cand = next[cand];
                        }
                    }

                    if (bestLen >= MIN_MATCH) {
                        int offset = i - bestPos; // guaranteed <= MAX_OFFSET
                        int lenAdj = bestLen - MIN_MATCH; // 0..15
                        byte b1 = (byte)((lenAdj << 4) | ((offset >> 8) & 0x0F));
                        byte b2 = (byte)(offset & 0xFF);

                        op[outPos++] = b1;
                        op[outPos++] = b2;

                        // index the newly passed positions into hash table
                        int limitIndex = i + bestLen;
                        for (int k = i; k < limitIndex; k++) {
                            if (k + 2 >= n) break;
                            int key2 = Hash3(sp[k], sp[k + 1], sp[k + 2]);
                            next[k] = head[key2];
                            head[key2] = k;
                        }

                        i += bestLen;
                    }
                    else {
                        // literal
                        flags |= (byte)(1 << t);
                        op[outPos++] = sp[i];

                        // index position i
                        if (i + 2 < n) {
                            int key2 = Hash3(sp[i], sp[i + 1], sp[i + 2]);
                            next[i] = head[key2];
                            head[key2] = i;
                        }

                        i++;
                    }
                    tokens++;
                }

                // write flags byte
                op[flagIndex] = flags;
            }
        }

        // return exact-sized array
        byte[] result = new byte[outPos];
        Buffer.BlockCopy(outBuf, 0, result, 0, outPos);
        return result;
    }

    public static byte[] Decompress(byte[] comp, int originalLength) {
        if (comp == null || comp.Length == 0) return Array.Empty<byte>();
        byte[] dst = new byte[originalLength];

        fixed (byte* cp = comp)
        fixed (byte* dp = dst) {
            int ci = 0;
            int di = 0;
            int n = comp.Length;

            while (ci < n && di < originalLength) {
                byte flags = cp[ci++];

                for (int t = 0; t < 8 && di < originalLength; t++) {
                    bool isLiteral = (flags & (1 << t)) != 0;
                    if (isLiteral) {
                        if (ci >= n) throw new InvalidDataException("LZSS: truncated literal");
                        dp[di++] = cp[ci++];
                    }
                    else {
                        if (ci + 1 >= n) throw new InvalidDataException("LZSS: truncated match");
                        byte b1 = cp[ci++];
                        byte b2 = cp[ci++];
                        int len = (b1 >> 4) + MIN_MATCH;
                        int offset = ((b1 & 0x0F) << 8) | b2;
                        if (offset <= 0 || offset > di || offset > MAX_OFFSET)
                            throw new InvalidDataException("LZSS: bad offset");

                        int srcPos = di - offset;
                        // copy possibly overlapping region
                        for (int k = 0; k < len && di < originalLength; k++) {
                            dp[di] = dp[srcPos + k];
                            di++;
                        }
                    }
                }
            }
        }

        return dst;
    }
}
