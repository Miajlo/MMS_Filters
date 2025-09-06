using ImageServiceLibrary.Interfaces;
using System.Buffers;
using System.Drawing;
using System.Drawing.Imaging;
using ImageServiceLibrary.Models;
using System.Runtime.CompilerServices;
using ImageServiceLibrary.Extensions;
using System.Collections.Concurrent;
namespace ImageServiceLibrary.Operations;

/// <summary>
/// Applies a Kuwahara smoothing filter to an image.
/// Reduces noise while preserving edges, processing 24-bit and 32-bit bitmaps efficiently.
/// </summary>
public sealed unsafe class Kuwahara : NonLinearOperation {
    private static readonly byte[] _lumR = new byte[256];
    private static readonly byte[] _lumG = new byte[256];
    private static readonly byte[] _lumB = new byte[256];
    private static readonly float[] _reciprocals = new float[626]; // up to 25x25

    static Kuwahara() {
        for (int i = 0; i < 256; ++i) {
            _lumR[i] = (byte)(i * 77 >> 8);  // ~0.299
            _lumG[i] = (byte)(i * 150 >> 8); // ~0.587
            _lumB[i] = (byte)(i * 29 >> 8);  // ~0.114
        }

        _reciprocals[0] = 0f;
        for (int i = 1; i < _reciprocals.Length; ++i) {
            _reciprocals[i] = 1.0f / i;
        }
    }

    /// <inheritdoc/>
    public Kuwahara(Bitmap previousState, FilterSettings settings) : base(previousState, settings) { }

    /// <summary>
    /// Gets the <see cref="FilterType"/> of this operation (Kuwahara).
    /// </summary>
    public override FilterType Type => FilterType.KUWAHARA;


    /// <summary>
    /// Applies the Kuwahara filter to the given <paramref name="input"/> bitmap.
    /// </summary>
    /// <param name="input">The source bitmap to process.</param>
    /// <returns>A new <see cref="Bitmap"/> with the Kuwahara filter applied.</returns>
    protected override unsafe Bitmap ApplyInternal(Bitmap input) {
        ArgumentNullException.ThrowIfNull(input);
        if (Settings.KuwaharaWindowSize < FilterSettingsLimits.MinKuwaharaWindowSize)
            throw new InvalidOperationException($"Cannot apply kuwahara for window size {Settings.KuwaharaWindowSize}");

        var (converted, needsDisposal) = input.EnsureSupportedFormat();

        try {
            // We know it's either 32bppArgb or 24bppRgb after EnsureSupportedFormat
            bool is32bit = converted.PixelFormat == PixelFormat.Format32bppArgb;
            return ProcessImage(converted, is32bit);
        }
        finally {
            if (needsDisposal)
                converted.Dispose();
        }
    }

    private unsafe Bitmap ProcessImage(Bitmap input, bool is32bit) {
        int width = input.Width;
        int height = input.Height;
        int halfWindow = Settings.KuwaharaWindowSize >> 1;

        var pixelFormat = is32bit ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb;
        int pixelStride = is32bit ? 4 : 3;

        var rect = new Rectangle(0, 0, width, height);
        var srcData = input.LockBits(rect, ImageLockMode.ReadOnly, pixelFormat);
        var resultBitmap = new Bitmap(width, height, pixelFormat);
        var dstData = resultBitmap.LockBits(rect, ImageLockMode.WriteOnly, pixelFormat);

        try {
            byte* srcPtr = (byte*)srcData.Scan0.ToPointer();
            byte* dstPtr = (byte*)dstData.Scan0.ToPointer();
            int stride = srcData.Stride;

            // Pre-compute X bounds once
            var xBounds = new (int min, int max)[width];
            for (int x = 0; x < width; ++x) {
                xBounds[x] = (Math.Max(0, x - halfWindow), Math.Min(width - 1, x + halfWindow));
            }

            const int WINDOW_THRESHOLD = 9;

            if (Settings.KuwaharaWindowSize <= WINDOW_THRESHOLD) 
                ProcessSmallWindow(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds, pixelStride, is32bit);            
            else 
                ProcessLargeWindow(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds, pixelStride, is32bit);
            
        }
        finally {
            input.UnlockBits(srcData);
            resultBitmap.UnlockBits(dstData);
        }

        return resultBitmap;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float GetReciprocal(int count) {
        return count < _reciprocals.Length ? _reciprocals[count] : 1.0f / count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetLuminance(byte r, byte g, byte b) {
        return _lumR[r] + _lumG[g] + _lumB[b];
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void ProcessSmallWindow(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int pixelStride, bool hasAlpha) {

        int optimalThreads = Math.Min(Environment.ProcessorCount, Math.Max(1, height / 32));
        int rowsPerThread = Math.Max(4, height / optimalThreads);

        Parallel.For(0, optimalThreads, threadId => {
            int startY = threadId * rowsPerThread;
            int endY = Math.Min(height, (threadId == optimalThreads - 1) ? height : startY + rowsPerThread);

            ProcessRowsSmall(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds,
                startY, endY, pixelStride, hasAlpha);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessRowsSmall(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int startY, int endY,
        int pixelStride, bool hasAlpha) {

        byte* srcRow = srcPtr + startY * stride;
        byte* dstRow = dstPtr + startY * stride;

        for (int y = startY; y < endY; ++y) {
            int minY = Math.Max(0, y - halfWindow);
            int maxY = Math.Min(height - 1, y + halfWindow);
            int midY = (minY + maxY) >> 1;

            byte* srcPixel = srcRow;
            byte* dstPixel = dstRow;

            for (int x = 0; x < width; ++x) {
                var (minX, maxX) = xBounds[x];
                int midX = (minX + maxX) >> 1;

                
                byte alpha = hasAlpha ? srcPixel[3] : (byte)255;

                ProcessPixelSmall(srcPtr, dstPixel, stride, minX, maxX, minY, maxY,
                    midX, midY, alpha, pixelStride, hasAlpha);

                srcPixel += pixelStride;
                dstPixel += pixelStride;
            }
            srcRow += stride;
            dstRow += stride;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelSmall(byte* srcPtr, byte* dstPixel, int stride,
        int minX, int maxX, int minY, int maxY, int midX, int midY, byte alpha,
        int pixelStride, bool hasAlpha) {

        int bestQuadrant = 0;
        long minVariance = long.MaxValue;

        ProcessQuadrant(srcPtr, stride, minX, midX, minY, midY, 0, ref bestQuadrant, ref minVariance, pixelStride);
        ProcessQuadrant(srcPtr, stride, midX + 1, maxX, minY, midY, 1, ref bestQuadrant, ref minVariance, pixelStride);
        ProcessQuadrant(srcPtr, stride, minX, midX, midY + 1, maxY, 2, ref bestQuadrant, ref minVariance, pixelStride);
        ProcessQuadrant(srcPtr, stride, midX + 1, maxX, midY + 1, maxY, 3, ref bestQuadrant, ref minVariance, pixelStride);

        int qMinX, qMaxX, qMinY, qMaxY;
        GetQuadrantBounds(bestQuadrant, minX, maxX, minY, maxY, midX, midY,
            out qMinX, out qMaxX, out qMinY, out qMaxY);

        if (qMinX > qMaxX || qMinY > qMaxY) {
            byte* centerPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride +
                ((minX + ((maxX - minX) >> 1)) * pixelStride);
            dstPixel[0] = centerPixel[0];
            dstPixel[1] = centerPixel[1];
            dstPixel[2] = centerPixel[2];
            if (hasAlpha) dstPixel[3] = alpha;
        }
        else {
            AverageQuadrant(srcPtr, dstPixel, stride, qMinX, qMaxX, qMinY, qMaxY, alpha, pixelStride, hasAlpha);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessQuadrant(byte* srcPtr, int stride, int x1, int x2, int y1, int y2,
        int quadrantId, ref int bestQuadrant, ref long minVariance, int pixelStride) {

        if (x1 > x2 || y1 > y2) return;

        int count = 0;
        long sumL = 0, sumL2 = 0;

        byte* rowPtr = srcPtr + y1 * stride;
        for (int py = y1; py <= y2; ++py) {
            byte* pixelPtr = rowPtr + x2 * pixelStride;
            for (int px = x1; px <= x2; ++px) {                
                int lum = GetLuminance(pixelPtr[2], pixelPtr[1], pixelPtr[0]);
                sumL += lum;
                sumL2 += (long)lum * lum;
                ++count;
                pixelPtr += pixelStride;
            }
            rowPtr += stride;
        }

        if (count > 1) {
            long varNum = sumL2 * count - sumL * sumL;
            if (varNum < minVariance) {
                minVariance = varNum;
                bestQuadrant = quadrantId;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void GetQuadrantBounds(int quadrant, int minX, int maxX, int minY, int maxY,
        int midX, int midY, out int qMinX, out int qMaxX, out int qMinY, out int qMaxY) {

        switch (quadrant) {
            case 0:
                qMinX = minX;
                qMaxX = midX;
                qMinY = minY;
                qMaxY = midY;
                break;
            case 1:
                qMinX = midX + 1;
                qMaxX = maxX;
                qMinY = minY;
                qMaxY = midY;
                break;
            case 2:
                qMinX = minX;
                qMaxX = midX;
                qMinY = midY + 1;
                qMaxY = maxY;
                break;
            default:
                qMinX = midX + 1;
                qMaxX = maxX;
                qMinY = midY + 1;
                qMaxY = maxY;
                break;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void AverageQuadrant(byte* srcPtr, byte* dstPixel, int stride,
        int qMinX, int qMaxX, int qMinY, int qMaxY, byte alpha, int pixelStride, bool hasAlpha) {

        int sumR = 0, sumG = 0, sumB = 0, count = 0;

        byte* rowPtr = srcPtr + qMinY * stride;
        for (int py = qMinY; py <= qMaxY; ++py) {
            byte* pixelPtr = rowPtr + qMinX * pixelStride;
            for (int px = qMinX; px <= qMaxX; ++px) {
                sumB += pixelPtr[0];
                sumG += pixelPtr[1];
                sumR += pixelPtr[2];
                ++count;
                pixelPtr += pixelStride;
            }
            rowPtr += stride;
        }

        float inv = GetReciprocal(count);
        dstPixel[0] = (byte)(sumB * inv);
        dstPixel[1] = (byte)(sumG * inv);
        dstPixel[2] = (byte)(sumR * inv);
        if (hasAlpha) dstPixel[3] = alpha;
    }

    private unsafe void ProcessLargeWindow(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int pixelStride, bool hasAlpha) {

        int pw = width + 1;
        int ph = height + 1;
        long areaLong = (long)pw * ph;
        if (areaLong > int.MaxValue)
            throw new InvalidOperationException("image too large for integral arrays");

        int area = pw * ph;
        var pool = ArrayPool<long>.Shared;
        long[] sumR = pool.Rent(area);
        long[] sumG = pool.Rent(area);
        long[] sumB = pool.Rent(area);
        long[] sumL = pool.Rent(area);
        long[] sumL2 = pool.Rent(area);

        Array.Clear(sumR, 0, area);
        Array.Clear(sumG, 0, area);
        Array.Clear(sumB, 0, area);
        Array.Clear(sumL, 0, area);
        Array.Clear(sumL2, 0, area);

        try {
            BuildIntegralsPointers(srcPtr, width, height, stride, pw, sumR, sumG, sumB, sumL, sumL2, pixelStride);
            ProcessWithIntegrals(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds,
                                 pw, sumR, sumG, sumB, sumL, sumL2, pixelStride, hasAlpha);
        }
        finally {
            pool.Return(sumR);
            pool.Return(sumG);
            pool.Return(sumB);
            pool.Return(sumL);
            pool.Return(sumL2);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void BuildIntegrals(byte* srcPtr, int width, int height, int stride, int pw,
        long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2, int pixelStride) {

        byte* rowPtr = srcPtr;

        for (int y = 1; y <= height; ++y) {
            int baseIdx = y * pw;
            int baseAbove = (y - 1) * pw;

            long rowSumR = 0, rowSumG = 0, rowSumB = 0, rowSumL = 0, rowSumL2 = 0;

            for (int x = 1; x <= width; ++x) {
                byte* pixelPtr = rowPtr + (x - 1) * pixelStride;
                byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];

                int lum = GetLuminance(r, g, b);
                long lum2 = (long)lum * lum;

                rowSumR += r;
                rowSumG += g;
                rowSumB += b;
                rowSumL += lum;
                rowSumL2 += lum2;

                int idx = baseIdx + x;
                int idxAbove = baseAbove + x;

                sumR[idx] = sumR[idxAbove] + rowSumR;
                sumG[idx] = sumG[idxAbove] + rowSumG;
                sumB[idx] = sumB[idxAbove] + rowSumB;
                sumL[idx] = sumL[idxAbove] + rowSumL;
                sumL2[idx] = sumL2[idxAbove] + rowSumL2;
            }
            rowPtr += stride;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void BuildIntegralsPointers(byte* srcPtr, int width, int height, int stride, int pw,
    long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2, int pixelStride) {

        byte* rowPtr = srcPtr;

        fixed (long* pSumR = sumR)
        fixed (long* pSumG = sumG)
        fixed (long* pSumB = sumB)
        fixed (long* pSumL = sumL)
        fixed (long* pSumL2 = sumL2) {

            for (int y = 1; y <= height; ++y) {
                // Cache pointers for current and above row
                long* currR = pSumR + y * pw;
                long* currG = pSumG + y * pw;
                long* currB = pSumB + y * pw;
                long* currL = pSumL + y * pw;
                long* currL2 = pSumL2 + y * pw;

                long* aboveR = pSumR + (y - 1) * pw;
                long* aboveG = pSumG + (y - 1) * pw;
                long* aboveB = pSumB + (y - 1) * pw;
                long* aboveL = pSumL + (y - 1) * pw;
                long* aboveL2 = pSumL2 + (y - 1) * pw;

                long rowSumR = 0, rowSumG = 0, rowSumB = 0, rowSumL = 0, rowSumL2 = 0;
                byte* pixelPtr = rowPtr;

                for (int x = 1; x <= width; ++x) {
                    byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];

                    int lum = GetLuminance(r, g, b);
                    long lum2 = (long)lum * lum;

                    rowSumR += r;
                    rowSumG += g;
                    rowSumB += b;
                    rowSumL += lum;
                    rowSumL2 += lum2;

                    currR[x] = aboveR[x] + rowSumR;
                    currG[x] = aboveG[x] + rowSumG;
                    currB[x] = aboveB[x] + rowSumB;
                    currL[x] = aboveL[x] + rowSumL;
                    currL2[x] = aboveL2[x] + rowSumL2;

                    pixelPtr += pixelStride;
                }
                rowPtr += stride;
            }
        }
    }    

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void ProcessWithIntegrals(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int pw,
        long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2,
        int pixelStride, bool hasAlpha) {

        int optimalThreads = Math.Min(Environment.ProcessorCount, Math.Max(1, height / (2 * Settings.KuwaharaWindowSize)));
        var range = Partitioner.Create(0, height, Math.Max(4, 2 * Settings.KuwaharaWindowSize));

        Parallel.ForEach(range, rangeChunk => {
            int startY = rangeChunk.Item1;
            int endY = rangeChunk.Item2;

            byte* srcRow = srcPtr + startY * stride;
            byte* dstRow = dstPtr + startY * stride;

            for (int y = startY; y < endY; ++y) {
                int minY = Math.Max(0, y - halfWindow);
                int maxY = Math.Min(height - 1, y + halfWindow);
                int midY = (minY + maxY) >> 1;

                for (int x = 0; x < width; ++x) {
                    var (minX, maxX) = xBounds[x];
                    int midX = (minX + maxX) >> 1;

                    byte* srcPixel = srcRow + x * pixelStride;
                    byte* dstPixel = dstRow + x * pixelStride;
                    byte alpha = hasAlpha ? srcPixel[3] : (byte)255;

                    ProcessPixelWithIntegrals(dstPixel, minX, maxX, minY, maxY, midX, midY,
                        alpha, pw, sumR, sumG, sumB, sumL, sumL2, srcPtr, stride, pixelStride, hasAlpha);
                }

                srcRow += stride;
                dstRow += stride;
            }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelWithIntegrals(byte* dstPixel, int minX, int maxX, int minY, int maxY,
        int midX, int midY, byte alpha, int pw, long[] sumR, long[] sumG, long[] sumB,
        long[] sumL, long[] sumL2, byte* srcPtr, int stride, int pixelStride, bool hasAlpha) {

        int bestQuadrant = 0;
        long minVariance = long.MaxValue;

        // Process each quadrant using integral images
        ProcessQuadrantIntegral(0, minX, midX, minY, midY, pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(1, midX + 1, maxX, minY, midY, pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(2, minX, midX, midY + 1, maxY, pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(3, midX + 1, maxX, midY + 1, maxY, pw, sumL, sumL2, ref bestQuadrant, ref minVariance);

        // Average the best quadrant
        int qMinX, qMaxX, qMinY, qMaxY;
        GetQuadrantBounds(bestQuadrant, minX, maxX, minY, maxY, midX, midY,
                          out qMinX, out qMaxX, out qMinY, out qMaxY);

        if (qMinX > qMaxX || qMinY > qMaxY) {
            byte* centerPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride +
                ((minX + ((maxX - minX) >> 1)) * pixelStride);
            dstPixel[0] = centerPixel[0];
            dstPixel[1] = centerPixel[1];
            dstPixel[2] = centerPixel[2];
            if (hasAlpha) dstPixel[3] = alpha;
        }
        else {
            AverageQuadrantIntegral(dstPixel, qMinX, qMaxX, qMinY, qMaxY, alpha,
                                    pw, sumR, sumG, sumB, hasAlpha);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ProcessQuadrantIntegral(int quadrantId, int x1, int x2, int y1, int y2,
        int pw, long[] sumL, long[] sumL2, ref int bestQuadrant, ref long minVariance) {

        if (x1 > x2 || y1 > y2) return;

        int count = (x2 - x1 + 1) * (y2 - y1 + 1);
        if (count <= 1) return;

        // Integral image lookup: sum = I[y2+1,x2+1] - I[y1,x2+1] - I[y2+1,x1] + I[y1,x1]
        int A = (y2 + 1) * pw + (x2 + 1);
        int B = y1 * pw + (x2 + 1);
        int C = (y2 + 1) * pw + x1;
        int D = y1 * pw + x1;

        long sL = sumL[A] - sumL[B] - sumL[C] + sumL[D];
        long sL2 = sumL2[A] - sumL2[B] - sumL2[C] + sumL2[D];

        long varNum = sL2 * count - sL * sL;
        if (varNum < minVariance) {
            minVariance = varNum;
            bestQuadrant = quadrantId;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AverageQuadrantIntegral(byte* dstPixel, int x1, int x2, int y1, int y2,
        byte alpha, int pw, long[] sumR, long[] sumG, long[] sumB, bool hasAlpha) {

        int A = (y2 + 1) * pw + (x2 + 1);
        int B = y1 * pw + (x2 + 1);
        int C = (y2 + 1) * pw + x1;
        int D = y1 * pw + x1;

        long sR = sumR[A] - sumR[B] - sumR[C] + sumR[D];
        long sG = sumG[A] - sumG[B] - sumG[C] + sumG[D];
        long sB = sumB[A] - sumB[B] - sumB[C] + sumB[D];

        int count = (x2 - x1 + 1) * (y2 - y1 + 1);
        float inv = GetReciprocal(count);

        dstPixel[0] = (byte)(sB * inv);
        dstPixel[1] = (byte)(sG * inv);
        dstPixel[2] = (byte)(sR * inv);
        if (hasAlpha) dstPixel[3] = alpha;
    }
}