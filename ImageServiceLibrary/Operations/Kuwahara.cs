using ImageServiceLibrary.Interfaces;
using System;
using System.Buffers;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using ImageServiceLibrary.Models;
using System.Collections.Concurrent;

namespace ImageServiceLibrary.Operations;

internal class Kuwahara : NonLinearOperation {
    private static readonly byte[] _lumR = new byte[256];
    private static readonly byte[] _lumG = new byte[256];
    private static readonly byte[] _lumB = new byte[256];

    static Kuwahara() {
        for (int i = 0; i < 256; i++) {
            _lumR[i] = (byte)(i * 77 >> 8);  // ~0.299
            _lumG[i] = (byte)(i * 150 >> 8); // ~0.587
            _lumB[i] = (byte)(i * 29 >> 8);  // ~0.114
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

                // Precompute minX/maxX per column
                int[] minXs = new int[width];
                int[] maxXs = new int[width];
                for (int x = 0; x < width; x++) {
                    minXs[x] = Math.Max(0, x - halfWindow);
                    maxXs[x] = Math.Min(width - 1, x + halfWindow);
                }

                // HYBRID threshold: small windows -> direct sum; large -> integrals
                const int WINDOW_THRESHOLD = 9; // tune (7..11)

                if (Settings.KuwaharaWindowSize <= WINDOW_THRESHOLD) {
                    // SMALL windows: direct scanning (fast & cache-friendly for tiny kernels)
                    // SMALL windows: direct scanning (with halo & chunking for better locality)
                    int processors = Environment.ProcessorCount;
                    int windowHeight = Settings.KuwaharaWindowSize;           // full window height (e.g. 5,7,9)
                    int minRowsPerTask = Math.Max(windowHeight, Math.Max(1, height / processors)); // tuneable
                    var range = System.Collections.Concurrent.Partitioner.Create(0, height, minRowsPerTask);

                    Parallel.ForEach(range, (rangeChunk) =>
                    {
                        int taskStartY = rangeChunk.Item1;   // inclusive
                        int taskEndY = rangeChunk.Item2;     // exclusive

                        // halo read region (inclusive [haloStart, haloEndExclusive-1])
                        int haloStart = Math.Max(0, taskStartY - halfWindow);
                        int haloEndExclusive = Math.Min(height, taskEndY + halfWindow); // exclusive

                        // base pointers for the halo region (so we can index locally)
                        int srcHaloStartStride = haloStart * stride;
                        byte* srcHaloBase = srcPtr + srcHaloStartStride;

                        // local aliases to reduce captured variable cost
                        int localStride = stride;
                        byte* localSrcPtr = srcPtr;
                        byte* localDstPtr = dstPtr;
                        int localWidth = width;
                        int localHalfWindow = halfWindow;
                        int[] localMinXs = minXs;
                        int[] localMaxXs = maxXs;

                        // process only task-owned rows [taskStartY .. taskEndY-1]
                        for (int y = taskStartY; y < taskEndY; y++) {
                            int minY = Math.Max(0, y - localHalfWindow);
                            int maxY = Math.Min(height - 1, y + localHalfWindow);

                            // pointer to the current source row within the halo buffer:
                            // for any row py we use: byte* rowPtr = srcHaloBase + (py - haloStart) * localStride;
                            // but for top-level per-pixel alpha we also need a srcRow for y to read alpha quickly:
                            byte* srcRowForY = localSrcPtr + y * localStride;
                            byte* dstRowForY = localDstPtr + y * localStride;

                            for (int x = 0, dstOffset = 0; x < localWidth; ++x, dstOffset += 4) {
                                byte alpha = srcRowForY[dstOffset + 3];

                                int minX = localMinXs[x];
                                int maxX = localMaxXs[x];
                                int midX = (minX + maxX) >> 1;
                                int midY = (minY + maxY) >> 1;

                                int bestQuadrant = 0;
                                long minVariance = long.MaxValue;

                                // Quadrant 0
                                if (minX <= midX && minY <= midY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    for (int py = minY; py <= midY; py++) {
                                        // read row from halo base
                                        byte* rowPtr = srcHaloBase + (py - haloStart) * localStride;
                                        byte* pixelPtr = rowPtr + (minX << 2);
                                        for (int px = minX; px <= midX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = (77 * r + 150 * g + 29 * b) >> 8; // arithmetic luminance (faster)
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 0; }
                                    }
                                }

                                // Quadrant 1
                                if (midX + 1 <= maxX && minY <= midY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    for (int py = minY; py <= midY; py++) {
                                        byte* rowPtr = srcHaloBase + (py - haloStart) * localStride;
                                        byte* pixelPtr = rowPtr + ((midX + 1) << 2);
                                        for (int px = midX + 1; px <= maxX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = (77 * r + 150 * g + 29 * b) >> 8;
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 1; }
                                    }
                                }

                                // Quadrant 2
                                if (minX <= midX && midY + 1 <= maxY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    for (int py = midY + 1; py <= maxY; py++) {
                                        byte* rowPtr = srcHaloBase + (py - haloStart) * localStride;
                                        byte* pixelPtr = rowPtr + (minX << 2);
                                        for (int px = minX; px <= midX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = (77 * r + 150 * g + 29 * b) >> 8;
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 2; }
                                    }
                                }

                                // Quadrant 3
                                if (midX + 1 <= maxX && midY + 1 <= maxY) {
                                    int count = 0; long sumL = 0, sumL2 = 0;
                                    for (int py = midY + 1; py <= maxY; py++) {
                                        byte* rowPtr = srcHaloBase + (py - haloStart) * localStride;
                                        byte* pixelPtr = rowPtr + ((midX + 1) << 2);
                                        for (int px = midX + 1; px <= maxX; px++) {
                                            byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                                            int lum = (77 * r + 150 * g + 29 * b) >> 8;
                                            sumL += lum; sumL2 += (long)lum * lum; count++;
                                            pixelPtr += 4;
                                        }
                                    }
                                    if (count > 1) {
                                        long varNum = sumL2 * count - sumL * sumL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 3; }
                                    }
                                }

                                int qMinX, qMaxX, qMinY, qMaxY;
                                switch (bestQuadrant) {
                                    case 0: qMinX = minX; qMaxX = midX; qMinY = minY; qMaxY = midY; break;
                                    case 1: qMinX = midX + 1; qMaxX = maxX; qMinY = minY; qMaxY = midY; break;
                                    case 2: qMinX = minX; qMaxX = midX; qMinY = midY + 1; qMaxY = maxY; break;
                                    default: qMinX = midX + 1; qMaxX = maxX; qMinY = midY + 1; qMaxY = maxY; break;
                                }

                                if (qMinX > qMaxX || qMinY > qMaxY) {
                                    byte* srcPixel = srcHaloBase + ((minY + ((maxY - minY) >> 1)) - haloStart) * localStride
                                                     + ((minX + ((maxX - minX) >> 1)) << 2);
                                    dstRowForY[dstOffset + 0] = srcPixel[0];
                                    dstRowForY[dstOffset + 1] = srcPixel[1];
                                    dstRowForY[dstOffset + 2] = srcPixel[2];
                                    dstRowForY[dstOffset + 3] = alpha;
                                }
                                else {
                                    int sumR = 0, sumG = 0, sumB = 0, count = 0;
                                    for (int py = qMinY; py <= qMaxY; py++) {
                                        byte* rowPtr = srcHaloBase + (py - haloStart) * localStride;
                                        byte* pixelPtr = rowPtr + (qMinX << 2);
                                        for (int px = qMinX; px <= qMaxX; px++) {
                                            sumB += pixelPtr[0];
                                            sumG += pixelPtr[1];
                                            sumR += pixelPtr[2];
                                            count++;
                                            pixelPtr += 4;
                                        }
                                    }
                                    var inv = 1.0f / count;
                                    dstRowForY[dstOffset + 0] = (byte)(sumB * inv);
                                    dstRowForY[dstOffset + 1] = (byte)(sumG * inv);
                                    dstRowForY[dstOffset + 2] = (byte)(sumR * inv);
                                    dstRowForY[dstOffset + 3] = alpha;
                                }
                            } // x
                        } // y
                    }); // Parallel.ForEach

                }
                else {
                    // LARGE windows: integral image approach
                    int pw = width + 1;
                    int ph = height + 1;
                    long areaLong = (long)pw * ph;
                    if (areaLong > int.MaxValue) throw new InvalidOperationException("image too large for integral arrays");

                    int area = pw * ph;

                    // rent large arrays to avoid heap churn
                    var pool = ArrayPool<long>.Shared;
                    long[] sumR = pool.Rent(area);
                    long[] sumG = pool.Rent(area);
                    long[] sumB = pool.Rent(area);
                    long[] sumL = pool.Rent(area);
                    long[] sumL2 = pool.Rent(area);

                    // zero only the used portion
                    Array.Clear(sumR, 0, area);
                    Array.Clear(sumG, 0, area);
                    Array.Clear(sumB, 0, area);
                    Array.Clear(sumL, 0, area);
                    Array.Clear(sumL2, 0, area);

                    try {
                        // build integrals (row-major), 1-based indexing in integrals
                        for (int y = 1; y <= height; y++) {
                            byte* rowPtr = srcPtr + (y - 1) * stride;
                            int baseIdx = y * pw;
                            int baseAbove = (y - 1) * pw;
                            long rowSumR = 0, rowSumG = 0, rowSumB = 0, rowSumL = 0, rowSumL2 = 0;
                            for (int x = 1; x <= width; x++) {
                                int px = x - 1;
                                byte b = rowPtr[(px << 2) + 0];
                                byte g = rowPtr[(px << 2) + 1];
                                byte r = rowPtr[(px << 2) + 2];
                                int lum = _lumR[r] + _lumG[g] + _lumB[b];
                                long lum2 = (long)lum * lum;

                                rowSumR += r;
                                rowSumG += g;
                                rowSumB += b;
                                rowSumL += lum;
                                rowSumL2 += lum2;

                                int idx = baseIdx + x;
                                int idxAbove = baseAbove + x;
                                int idxLeft = idx - 1;
                                int idxAboveLeft = idxAbove - 1;

                                // standard integral: I[y,x] = I[y-1,x] + rowSum[x]
                                sumR[idx] = sumR[idxAbove] + rowSumR;
                                sumG[idx] = sumG[idxAbove] + rowSumG;
                                sumB[idx] = sumB[idxAbove] + rowSumB;
                                sumL[idx] = sumL[idxAbove] + rowSumL;
                                sumL2[idx] = sumL2[idxAbove] + rowSumL2;
                            }
                        }

                        // aliases for JIT
                        var localSumR = sumR;
                        var localSumG = sumG;
                        var localSumB = sumB;
                        var localSumL = sumL;
                        var localSumL2 = sumL2;

                        var range = Partitioner.Create(0, height, 2 * Settings.KuwaharaWindowSize);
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

                                    // precompute ranges and counts
                                    int leftX1 = minX, leftX2 = midX;
                                    int rightX1 = midX + 1, rightX2 = maxX;
                                    int topY1 = minY, topY2 = midY;
                                    int botY1 = midY + 1, botY2 = maxY;

                                    int leftW = leftX2 - leftX1 + 1;
                                    int rightW = rightX2 - rightX1 + 1;
                                    int topH = topY2 - topY1 + 1;
                                    int botH = botY2 - botY1 + 1;

                                    int q0count = Math.Max(0, leftW) * Math.Max(0, topH);
                                    int q1count = Math.Max(0, rightW) * Math.Max(0, topH);
                                    int q2count = Math.Max(0, leftW) * Math.Max(0, botH);
                                    int q3count = Math.Max(0, rightW) * Math.Max(0, botH);

                                    // helper to read integral rectangle sum quickly
                                    // integral indices are 1-based: use (y+1,x+1) mapping
                                    // We inline the arithmetic for speed below.

                                    // Quadrant 0 (top-left)
                                    if (q0count > 1 && leftW > 0 && topH > 0) {
                                        int A = (topY2 + 1) * pw + (leftX2 + 1);
                                        int B = (topY1) * pw + (leftX2 + 1);
                                        int C = (topY2 + 1) * pw + (leftX1);
                                        int D = (topY1) * pw + (leftX1);
                                        long sL = localSumL[A] - localSumL[B] - localSumL[C] + localSumL[D];
                                        long sL2 = localSumL2[A] - localSumL2[B] - localSumL2[C] + localSumL2[D];
                                        long varNum = sL2 * (long)q0count - sL * sL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 0; }
                                    }

                                    // Quadrant 1 (top-right)
                                    if (q1count > 1 && rightW > 0 && topH > 0) {
                                        int A = (topY2 + 1) * pw + (rightX2 + 1);
                                        int B = (topY1) * pw + (rightX2 + 1);
                                        int C = (topY2 + 1) * pw + (rightX1);
                                        int D = (topY1) * pw + (rightX1);
                                        long sL = localSumL[A] - localSumL[B] - localSumL[C] + localSumL[D];
                                        long sL2 = localSumL2[A] - localSumL2[B] - localSumL2[C] + localSumL2[D];
                                        long varNum = sL2 * (long)q1count - sL * sL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 1; }
                                    }

                                    // Quadrant 2 (bottom-left)
                                    if (q2count > 1 && leftW > 0 && botH > 0) {
                                        int A = (botY2 + 1) * pw + (leftX2 + 1);
                                        int B = (botY1) * pw + (leftX2 + 1);
                                        int C = (botY2 + 1) * pw + (leftX1);
                                        int D = (botY1) * pw + (leftX1);
                                        long sL = localSumL[A] - localSumL[B] - localSumL[C] + localSumL[D];
                                        long sL2 = localSumL2[A] - localSumL2[B] - localSumL2[C] + localSumL2[D];
                                        long varNum = sL2 * (long)q2count - sL * sL;
                                        if (varNum < minVariance) { minVariance = varNum; bestQuadrant = 2; }
                                    }

                                    // Quadrant 3 (bottom-right)
                                    if (q3count > 1 && rightW > 0 && botH > 0) {
                                        int A = (botY2 + 1) * pw + (rightX2 + 1);
                                        int B = (botY1) * pw + (rightX2 + 1);
                                        int C = (botY2 + 1) * pw + (rightX1);
                                        int D = (botY1) * pw + (rightX1);
                                        long sL = localSumL[A] - localSumL[B] - localSumL[C] + localSumL[D];
                                        long sL2 = localSumL2[A] - localSumL2[B] - localSumL2[C] + localSumL2[D];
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

                                    byte* dstPixel = dstRow + (x << 2);
                                    if (qMinX > qMaxX || qMinY > qMaxY) {
                                        byte* srcPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride
                                                         + ((minX + ((maxX - minX) >> 1)) << 2);
                                        dstPixel[0] = srcPixel[0];
                                        dstPixel[1] = srcPixel[1];
                                        dstPixel[2] = srcPixel[2];
                                        dstPixel[3] = alpha;
                                    }
                                    else {
                                        int x1 = qMinX, y1 = qMinY, x2 = qMaxX, y2 = qMaxY;
                                        int A = (y2 + 1) * pw + (x2 + 1);
                                        int B = (y1) * pw + (x2 + 1);
                                        int C = (y2 + 1) * pw + (x1);
                                        int D = (y1) * pw + (x1);

                                        long sR = localSumR[A] - localSumR[B] - localSumR[C] + localSumR[D];
                                        long sG = localSumG[A] - localSumG[B] - localSumG[C] + localSumG[D];
                                        long sB = localSumB[A] - localSumB[B] - localSumB[C] + localSumB[D];

                                        int qCount = (x2 - x1 + 1) * (y2 - y1 + 1);
                                        float inv = 1.0f / qCount;
                                        dstPixel[0] = (byte)(sB * inv);
                                        dstPixel[1] = (byte)(sG * inv);
                                        dstPixel[2] = (byte)(sR * inv);
                                        dstPixel[3] = alpha;
                                    }
                                } // x

                                srcRow += stride;
                                dstRow += stride;
                            } // y
                        }); // Parallel.ForEach
                    }
                    finally {
                        // return rented arrays (clear not required)
                        pool.Return(sumR);
                        pool.Return(sumG);
                        pool.Return(sumB);
                        pool.Return(sumL);
                        pool.Return(sumL2);
                    }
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
