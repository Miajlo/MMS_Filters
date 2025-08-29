using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using ImageServiceLibrary.Models;

namespace ImageServiceLibrary.Operations;
internal class Kuwahara : NonLinearOperation {
    // Pre-calculated lookup tables for EXTREME speed
    private static readonly byte[] _lumR = new byte[256];
    private static readonly byte[] _lumG = new byte[256];
    private static readonly byte[] _lumB = new byte[256];

    static Kuwahara() {
        // Pre-calculate integer luminance components
        for (int i = 0; i < 256; i++) {
            _lumR[i] = (byte)(i * 77 >> 8);  // 77/256 ≈ 0.299
            _lumG[i] = (byte)(i * 150 >> 8); // 150/256 ≈ 0.587
            _lumB[i] = (byte)(i * 29 >> 8);  // 29/256 ≈ 0.114
        }
    }

    public Kuwahara(Bitmap previousState, FilterSettings settings) : base(previousState, settings) { }

    public override FilterType Type => FilterType.KUWAHARA;

    protected override unsafe Bitmap ApplyInternal(Bitmap input) {
        if (input == null) throw new ArgumentNullException(nameof(input));

        var rect = new Rectangle(0, 0, input.Width, input.Height);
        PixelFormat workingFmt = PixelFormat.Format32bppArgb;
        PixelFormat originalFmt = input.PixelFormat;

        Bitmap working = input.PixelFormat == workingFmt ? input : input.Clone(rect, workingFmt);
        bool createdWorking = !ReferenceEquals(working, input);

        try {
            int width = working.Width;
            int height = working.Height;
            int halfWindow = Settings.KuwaharaWindowSize >> 1;

            var srcData = working.LockBits(rect, ImageLockMode.ReadOnly, workingFmt);
            var resultBitmap = new Bitmap(width, height, workingFmt);
            var dstData = resultBitmap.LockBits(rect, ImageLockMode.WriteOnly, workingFmt);

            try {
                byte* srcPtr = (byte*)srcData.Scan0.ToPointer();
                byte* dstPtr = (byte*)dstData.Scan0.ToPointer();
                int stride = srcData.Stride;

                // Precompute minX/maxX per column once
                int[] minXs = new int[width];
                int[] maxXs = new int[width];
                for (int x = 0; x < width; x++) {
                    minXs[x] = Math.Max(0, x - halfWindow);
                    maxXs[x] = Math.Min(width - 1, x + halfWindow);
                }

                // HYBRID DECISION: for small windows use original direct-sum (cache-friendly),
                // for larger windows use integral images.
                const int WINDOW_THRESHOLD = 9; // tune this; 7..11 are good starting points

                if (Settings.KuwaharaWindowSize <= WINDOW_THRESHOLD) {
                    // SMALL WINDOW: direct sum (your original approach, tight and unsafe)
                    int threadCount = Environment.ProcessorCount;
                    int rowsPerThread = Math.Max(1, height / threadCount);
                    Parallel.For(0, threadCount, threadId => {
                        int startY = threadId * rowsPerThread;
                        int endY = (threadId == threadCount - 1) ? height : startY + rowsPerThread;

                        int startStride = startY * stride;
                        byte* srcRow = srcPtr + startStride;
                        byte* dstRow = dstPtr + startStride;

                        for (int y = startY; y < endY; y++) {
                            int minY = Math.Max(0, y - halfWindow);
                            int maxY = Math.Min(height - 1, y + halfWindow);

                            for (int x = 0, dstOffset = 0; x < width; ++x, dstOffset+=4) {
                                byte alpha = srcRow[dstOffset + 3];

                                int minX = minXs[x];
                                int maxX = maxXs[x];
                                int midX = (minX + maxX) >> 1;
                                int midY = (minY + maxY) >> 1;

                                int bestQuadrant = 0;
                                long minVariance = long.MaxValue;

                                // compute variance for each quadrant by scanning (small windows -> fast)
                                // Quadrant 0
                                if (minX <= midX && minY <= midY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    byte* rowPtr = srcPtr + minY * stride;
                                    for (int py = minY; py <= midY; py++) {
                                        byte* pixelPtr = rowPtr + (minX << 2);
                                        for (int px = minX; px <= midX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = _lumR[r] + _lumG[g] + _lumB[b];
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                        rowPtr += stride;
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 0; }
                                    }
                                }

                                // Quadrant 1
                                if (midX + 1 <= maxX && minY <= midY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    byte* rowPtr = srcPtr + minY * stride;
                                    for (int py = minY; py <= midY; py++) {
                                        byte* pixelPtr = rowPtr + ((midX + 1) << 2);
                                        for (int px = midX + 1; px <= maxX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = _lumR[r] + _lumG[g] + _lumB[b];
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                        rowPtr += stride;
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 1; }
                                    }
                                }

                                // Quadrant 2
                                if (minX <= midX && midY + 1 <= maxY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    byte* rowPtr = srcPtr + (midY + 1) * stride;
                                    for (int py = midY + 1; py <= maxY; py++) {
                                        byte* pixelPtr = rowPtr + (minX << 2);
                                        for (int px = minX; px <= midX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = _lumR[r] + _lumG[g] + _lumB[b];
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                        rowPtr += stride;
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 2; }
                                    }
                                }

                                // Quadrant 3
                                if (midX + 1 <= maxX && midY + 1 <= maxY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    byte* rowPtr = srcPtr + (midY + 1) * stride;
                                    for (int py = midY + 1; py <= maxY; py++) {
                                        byte* pixelPtr = rowPtr + ((midX + 1) << 2);
                                        for (int px = midX + 1; px <= maxX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = _lumR[r] + _lumG[g] + _lumB[b];
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                        rowPtr += stride;
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 3; }
                                    }
                                }

                                // Compute average color of chosen quadrant by scanning (small windows)
                                int qMinX, qMaxX, qMinY, qMaxY;
                                switch (bestQuadrant) {
                                    case 0: qMinX = minX; qMaxX = midX; qMinY = minY; qMaxY = midY; break;
                                    case 1: qMinX = midX + 1; qMaxX = maxX; qMinY = minY; qMaxY = midY; break;
                                    case 2: qMinX = minX; qMaxX = midX; qMinY = midY + 1; qMaxY = maxY; break;
                                    default: qMinX = midX + 1; qMaxX = maxX; qMinY = midY + 1; qMaxY = maxY; break;
                                }

                                if (qMinX > qMaxX || qMinY > qMaxY) {
                                    byte* srcPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride + ((minX + ((maxX - minX) >> 1)) << 2);
                                    byte* dstPixel1 = dstRow + (x << 2);
                                    dstPixel1[0] = srcPixel[0];
                                    dstPixel1[1] = srcPixel[1];
                                    dstPixel1[2] = srcPixel[2];
                                    dstPixel1[3] = alpha;
                                }
                                else {
                                    int sumR = 0, sumG = 0, sumB = 0, count = 0;
                                    byte* rowPtr = srcPtr + qMinY * stride;
                                    for (int py = qMinY; py <= qMaxY; py++) {
                                        byte* pixelPtr = rowPtr + (qMinX << 2);
                                        for (int px = qMinX; px <= qMaxX; px++) {
                                            sumB += pixelPtr[0];
                                            sumG += pixelPtr[1];
                                            sumR += pixelPtr[2];
                                            count++;
                                            pixelPtr += 4;
                                        }
                                        rowPtr += stride;
                                    }
                                    byte* dstPixel = dstRow + dstOffset;
                                    var inverseMultiply = 1.0f / count;
                                    dstPixel[0] = (byte)(sumB * inverseMultiply);
                                    dstPixel[1] = (byte)(sumG * inverseMultiply);
                                    dstPixel[2] = (byte)(sumR * inverseMultiply);
                                    dstPixel[3] = alpha;
                                }
                            } // x

                            srcRow += stride;
                            dstRow += stride;
                        } // y
                    }); // Parallel.For - small windows
                }
                else {
                    // LARGE WINDOW: integral images (inline rectangle sums, minimized overhead)

                    int pWidth = width + 1;
                    int pHeight = height + 1;
                    long areaSize = (long)pWidth * pHeight;

                    // Use long[] to avoid overflow for large images. If you know image bounds small, int[] is faster.
                    long[] sumR = new long[areaSize];
                    long[] sumG = new long[areaSize];
                    long[] sumB = new long[areaSize];
                    long[] sumL = new long[areaSize];
                    long[] sumL2 = new long[areaSize];

                    // Build integral images
                    for (int y = 1; y <= height; y++) {
                        byte* rowPtr = srcPtr + (y - 1) * stride;
                        int baseIdx = y * pWidth;
                        int baseIdxAbove = (y - 1) * pWidth;
                        for (int x = 1; x <= width; x++) {
                            int px = x - 1;
                            byte b = rowPtr[(px << 2) + 0];
                            byte g = rowPtr[(px << 2) + 1];
                            byte r = rowPtr[(px << 2) + 2];
                            int lum = _lumR[r] + _lumG[g] + _lumB[b];
                            long lum2 = (long)lum * lum;

                            int idx = baseIdx + x;
                            int idxLeft = idx - 1;
                            int idxAbove = baseIdxAbove + x;
                            int idxAboveLeft = idxAbove - 1;

                            sumR[idx] = sumR[idxAbove] + sumR[idxLeft] - sumR[idxAboveLeft] + r;
                            sumG[idx] = sumG[idxAbove] + sumG[idxLeft] - sumG[idxAboveLeft] + g;
                            sumB[idx] = sumB[idxAbove] + sumB[idxLeft] - sumB[idxAboveLeft] + b;
                            sumL[idx] = sumL[idxAbove] + sumL[idxLeft] - sumL[idxAboveLeft] + lum;
                            sumL2[idx] = sumL2[idxAbove] + sumL2[idxLeft] - sumL2[idxAboveLeft] + lum2;
                        }
                    }

                    // Local references for faster access
                    var localSumR = sumR; var localSumG = sumG; var localSumB = sumB;
                    var localSumL = sumL; var localSumL2 = sumL2;
                    int pw = pWidth;

                    // Partitioned parallel loop
                    var range = System.Collections.Concurrent.Partitioner.Create(0, height);
                    Parallel.ForEach(range, (rangeChunk) => {
                        int startY = rangeChunk.Item1;
                        int endY = rangeChunk.Item2;

                        int startStride = startY * stride;
                        byte* srcRow = srcPtr + startStride;
                        byte* dstRow = dstPtr + startStride;

                        for (int y = startY; y < endY; y++) {
                            int minY = Math.Max(0, y - halfWindow);
                            int maxY = Math.Min(height - 1, y + halfWindow);

                            for (int x = 0; x < width; x++) {
                                byte alpha = srcRow[(x << 2) + 3];

                                int minX = minXs[x];
                                int maxX = maxXs[x];
                                int midX = (minX + maxX) >> 1;
                                int midY = (minY + maxY) >> 1;

                                int bestQuadrant = 0;
                                long minVariance = long.MaxValue;

                                // assume pw, localSumL, localSumL2 already defined in outer scope
                                // compute common values once per pixel:
                                int leftX1 = minX;
                                int leftX2 = midX;
                                int rightX1 = midX + 1;
                                int rightX2 = maxX;

                                int topY1 = minY;
                                int topY2 = midY;
                                int botY1 = midY + 1;
                                int botY2 = maxY;

                                // widths / heights (may be 0 or negative at edges — we'll guard with Max)
                                int leftW = leftX2  - leftX1  + 1;
                                int rightW = rightX2 - rightX1 + 1;
                                int topH = topY2   - topY1   + 1;
                                int botH = botY2   - botY1   + 1;

                                // counts for the 4 quadrants
                                int q0count = Math.Max(0, leftW) * Math.Max(0, topH);   // top-left
                                int q1count = Math.Max(0, rightW) * Math.Max(0, topH);  // top-right
                                int q2count = Math.Max(0, leftW) * Math.Max(0, botH);   // bottom-left
                                int q3count = Math.Max(0, rightW) * Math.Max(0, botH);  // bottom-right

                                // Precompute row-base terms for prefix indices
                                int topRowA = (topY2 + 1) * pw; // used as "y2+1" row base for top
                                int topRowB = (topY1)     * pw; // used as "y1" row base for top
                                int botRowA = (botY2 + 1) * pw; // used as "y2+1" row base for bottom
                                int botRowB = (botY1)     * pw; // used as "y1" row base for bottom

                                // Precompute column offsets (x1 and x2+1) only once
                                int left_col_x1 = leftX1;        // this will be used as + x1
                                int left_col_x2p = leftX2 + 1;   // used for x2+1
                                int right_col_x1 = rightX1;      // x1 for right
                                int right_col_x2p = rightX2 + 1; // x2+1 for right

                                // Local array aliases to help the JIT
                                var L = localSumL;
                                var L2 = localSumL2;

                                // --- Quadrant 0: top-left ---
                                if (q0count > 1 && leftW > 0 && topH > 0) {
                                    int A = topRowA + left_col_x2p; // (y2+1, x2+1)
                                    int B = topRowB + left_col_x2p; // (y1,   x2+1)
                                    int C = topRowA + left_col_x1;  // (y2+1, x1)
                                    int D = topRowB + left_col_x1;  // (y1,   x1)
                                    long sL = L[A] - L[B] - L[C] + L[D];
                                    long sL2 = L2[A] - L2[B] - L2[C] + L2[D];
                                    long varNum = sL2 * (long)q0count - sL * sL;
                                    if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 0; }
                                }

                                // --- Quadrant 1: top-right ---
                                if (q1count > 1 && rightW > 0 && topH > 0) {
                                    int A = topRowA + right_col_x2p;
                                    int B = topRowB + right_col_x2p;
                                    int C = topRowA + right_col_x1;
                                    int D = topRowB + right_col_x1;
                                    long sL = L[A] - L[B] - L[C] + L[D];
                                    long sL2 = L2[A] - L2[B] - L2[C] + L2[D];
                                    long varNum = sL2 * (long)q1count - sL * sL;
                                    if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 1; }
                                }

                                // --- Quadrant 2: bottom-left ---
                                if (q2count > 1 && leftW > 0 && botH > 0) {
                                    int A = botRowA + left_col_x2p;
                                    int B = botRowB + left_col_x2p;
                                    int C = botRowA + left_col_x1;
                                    int D = botRowB + left_col_x1;
                                    long sL = L[A] - L[B] - L[C] + L[D];
                                    long sL2 = L2[A] - L2[B] - L2[C] + L2[D];
                                    long varNum = sL2 * (long)q2count - sL * sL;
                                    if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 2; }
                                }

                                // --- Quadrant 3: bottom-right ---
                                if (q3count > 1 && rightW > 0 && botH > 0) {
                                    int A = botRowA + right_col_x2p;
                                    int B = botRowB + right_col_x2p;
                                    int C = botRowA + right_col_x1;
                                    int D = botRowB + right_col_x1;
                                    long sL = L[A] - L[B] - L[C] + L[D];
                                    long sL2 = L2[A] - L2[B] - L2[C] + L2[D];
                                    long varNum = sL2 * (long)q3count - sL * sL;
                                    if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 3; }
                                }


                                int qMinX, qMaxX, qMinY, qMaxY;
                                switch (bestQuadrant) {
                                    case 0: qMinX = minX; qMaxX = midX; qMinY = minY; qMaxY = midY; break;
                                    case 1: qMinX = midX + 1; qMaxX = maxX; qMinY = minY; qMaxY = midY; break;
                                    case 2: qMinX = minX; qMaxX = midX; qMinY = midY + 1; qMaxY = maxY; break;
                                    default: qMinX = midX + 1; qMaxX = maxX; qMinY = midY + 1; qMaxY = maxY; break;
                                }

                                if (qMinX > qMaxX || qMinY > qMaxY) {
                                    byte* srcPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride + ((minX + ((maxX - minX) >> 1)) << 2);
                                    byte* dstPixel1 = dstRow + (x << 2);
                                    dstPixel1[0] = srcPixel[0];
                                    dstPixel1[1] = srcPixel[1];
                                    dstPixel1[2] = srcPixel[2];
                                    dstPixel1[3] = alpha;
                                }
                                else {
                                    int x1 = qMinX, y1 = qMinY, x2 = qMaxX, y2 = qMaxY;
                                    int A = (y2 + 1) * pw + (x2 + 1);
                                    int B = (y1)     * pw + (x2 + 1);
                                    int C = (y2 + 1) * pw + (x1);
                                    int D = (y1)     * pw + (x1);

                                    long sR = localSumR[A] - localSumR[B] - localSumR[C] + localSumR[D];
                                    long sG = localSumG[A] - localSumG[B] - localSumG[C] + localSumG[D];
                                    long sB = localSumB[A] - localSumB[B] - localSumB[C] + localSumB[D];

                                    int qCount = (x2 - x1 + 1) * (y2 - y1 + 1);
                                    byte outB = (byte)(sB / qCount);
                                    byte outG = (byte)(sG / qCount);
                                    byte outR = (byte)(sR / qCount);

                                    byte* dstPixel = dstRow + (x << 2);
                                    dstPixel[0] = outB;
                                    dstPixel[1] = outG;
                                    dstPixel[2] = outR;
                                    dstPixel[3] = alpha;
                                }
                            } // x

                            srcRow += stride;
                            dstRow += stride;
                        } // y
                    }); // Parallel.ForEach (integral)
                } // hybrid if
            }
            finally {
                working.UnlockBits(srcData);
                resultBitmap.UnlockBits(dstData);
            }

            if (originalFmt == workingFmt) {
                return resultBitmap;
            }
            else {
                var final = resultBitmap.Clone(rect, originalFmt);
                resultBitmap.Dispose();
                return final;
            }
        }
        finally {
            if (createdWorking) working.Dispose();
        }
    }

}