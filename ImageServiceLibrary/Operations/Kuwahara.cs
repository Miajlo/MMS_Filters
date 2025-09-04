using ImageServiceLibrary.Interfaces;
using System.Buffers;
using System.Drawing;
using System.Drawing.Imaging;
using ImageServiceLibrary.Models;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using ImageServiceLibrary.Extensions;

namespace ImageServiceLibrary.Operations;

public sealed unsafe class Kuwahara : NonLinearOperation {
    private static readonly byte[] _lumR = new byte[256];
    private static readonly byte[] _lumG = new byte[256];
    private static readonly byte[] _lumB = new byte[256];

    // Pre-computed reciprocals for common window sizes (1-25)
    private static readonly float[] _reciprocals = new float[626]; // up to 25x25

    static Kuwahara() {
        for (int i = 0; i < 256; i++) {
            _lumR[i] = (byte)(i * 77 >> 8);  // ~0.299
            _lumG[i] = (byte)(i * 150 >> 8); // ~0.587
            _lumB[i] = (byte)(i * 29 >> 8);  // ~0.114
        }

        // Pre-compute reciprocals for common counts
        _reciprocals[0] = 0f; // avoid division by zero
        for (int i = 1; i < _reciprocals.Length; i++) {
            _reciprocals[i] = 1.0f / i;
        }
    }

    public Kuwahara(Bitmap previousState, FilterSettings settings) : base(previousState, settings) { }

    public override FilterType Type => FilterType.KUWAHARA;

    protected override unsafe Bitmap ApplyInternal(Bitmap input) {
        ArgumentNullException.ThrowIfNull(input);
        if (Settings.KuwaharaWindowSize < FilterSettingsLimits.MinKuwaharaWindowSize)
            throw new InvalidOperationException($"Cannot apply kuwahara for window size {Settings.KuwaharaWindowSize}");

        var (converted, needsDisposal) = input.EnsureSupportedFormat();
        var rect = new Rectangle(0, 0, converted.Width, converted.Height);

        try {
            // Process different formats without cloning
            return converted.PixelFormat switch {
                PixelFormat.Format32bppArgb => ProcessArgb32(converted, rect),
                PixelFormat.Format24bppRgb => ProcessRgb24(converted, rect),
                _ => ProcessGeneric(converted, rect)
            };
        }
        finally {
            if (needsDisposal)
                converted.Dispose();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float GetReciprocal(int count) {
        return count < _reciprocals.Length ? _reciprocals[count] : 1.0f / count;
    }

    private unsafe Bitmap ProcessArgb32(Bitmap input, Rectangle rect) {
        int width = input.Width;
        int height = input.Height;
        int halfWindow = Settings.KuwaharaWindowSize >> 1;

        var srcData = input.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var resultBitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var dstData = resultBitmap.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try {
            byte* srcPtr = (byte*)srcData.Scan0.ToPointer();
            byte* dstPtr = (byte*)dstData.Scan0.ToPointer();
            int stride = srcData.Stride;

            // Pre-compute X bounds once
            var xBounds = new (int min, int max)[width];
            for (int x = 0; x < width; x++) {
                xBounds[x] = (Math.Max(0, x - halfWindow), Math.Min(width - 1, x + halfWindow));
            }

            const int WINDOW_THRESHOLD = 9;
            

            if (Settings.KuwaharaWindowSize <= WINDOW_THRESHOLD) {
                ProcessSmallWindow32(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds);
            }
            else {
                ProcessLargeWindow32(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds);
            }
        }
        finally {
            input.UnlockBits(srcData);
            resultBitmap.UnlockBits(dstData);
        }

        return resultBitmap;
    }

    private unsafe Bitmap ProcessRgb24(Bitmap input, Rectangle rect) {
        int width = input.Width;
        int height = input.Height;
        int halfWindow = Settings.KuwaharaWindowSize >> 1;

        var srcData = input.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var resultBitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        var dstData = resultBitmap.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

        try {
            byte* srcPtr = (byte*)srcData.Scan0.ToPointer();
            byte* dstPtr = (byte*)dstData.Scan0.ToPointer();
            int stride = srcData.Stride;

            var xBounds = new (int min, int max)[width];
            for (int x = 0; x < width; x++) {
                xBounds[x] = (Math.Max(0, x - halfWindow), Math.Min(width - 1, x + halfWindow));
            }

            const int WINDOW_THRESHOLD = 9;

            if (Settings.KuwaharaWindowSize <= WINDOW_THRESHOLD) {
                ProcessSmallWindow24(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds);
            }
            else {
                ProcessLargeWindow24(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds);
            }
        }
        finally {
            input.UnlockBits(srcData);
            resultBitmap.UnlockBits(dstData);
        }

        return resultBitmap;
    }

    private unsafe Bitmap ProcessGeneric(Bitmap input, Rectangle rect) {
        // Fallback for other formats - minimal cloning
        var workingFmt = PixelFormat.Format32bppArgb;
        var working = input.Clone(rect, workingFmt);
        try {
            var result = ProcessArgb32(working, rect);
            if (input.PixelFormat != workingFmt) {
                var final = result.Clone(rect, input.PixelFormat);
                result.Dispose();
                return final;
            }
            return result;
        }
        finally {
            working.Dispose();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void ProcessSmallWindow32(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds) {

        // Use fewer threads for small windows to reduce overhead
        int optimalThreads = Math.Min(Environment.ProcessorCount, Math.Max(1, height / 32));
        int rowsPerThread = Math.Max(4, height / optimalThreads);

        Parallel.For(0, optimalThreads, threadId => {
            int startY = threadId * rowsPerThread;
            int endY = Math.Min(height, (threadId == optimalThreads - 1) ? height : startY + rowsPerThread);

            ProcessRowsSmall32(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds, startY, endY);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessRowsSmall32(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int startY, int endY) {

        for (int y = startY; y < endY; y++) {
            int minY = Math.Max(0, y - halfWindow);
            int maxY = Math.Min(height - 1, y + halfWindow);
            int midY = (minY + maxY) >> 1;

            byte* srcRow = srcPtr + y * stride;
            byte* dstRow = dstPtr + y * stride;

            for (int x = 0; x < width; x++) {
                var (minX, maxX) = xBounds[x];
                int midX = (minX + maxX) >> 1;

                byte* srcPixel = srcRow + (x << 2);
                byte* dstPixel = dstRow + (x << 2);
                byte alpha = srcPixel[3];

                ProcessPixelSmall32(srcPtr, dstPixel, stride, minX, maxX, minY, maxY, midX, midY, alpha);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelSmall32(byte* srcPtr, byte* dstPixel, int stride,
        int minX, int maxX, int minY, int maxY, int midX, int midY, byte alpha) {

        int bestQuadrant = 0;
        long minVariance = long.MaxValue;

        // Unroll quadrant checks for better performance
        ProcessQuadrant(srcPtr, stride, minX, midX, minY, midY, 0, ref bestQuadrant, ref minVariance);
        ProcessQuadrant(srcPtr, stride, midX + 1, maxX, minY, midY, 1, ref bestQuadrant, ref minVariance);
        ProcessQuadrant(srcPtr, stride, minX, midX, midY + 1, maxY, 2, ref bestQuadrant, ref minVariance);
        ProcessQuadrant(srcPtr, stride, midX + 1, maxX, midY + 1, maxY, 3, ref bestQuadrant, ref minVariance);

        // Get quadrant bounds
        int qMinX, qMaxX, qMinY, qMaxY;
        GetQuadrantBounds(bestQuadrant, minX, maxX, minY, maxY, midX, midY,
            out qMinX, out qMaxX, out qMinY, out qMaxY);

        if (qMinX > qMaxX || qMinY > qMaxY) {
            // Fallback to center pixel
            byte* centerPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride +
                ((minX + ((maxX - minX) >> 1)) << 2);
            *(uint*)dstPixel = *(uint*)centerPixel;
            dstPixel[3] = alpha; // Preserve alpha
        }
        else {
            AverageQuadrant32(srcPtr, dstPixel, stride, qMinX, qMaxX, qMinY, qMaxY, alpha);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessQuadrant(byte* srcPtr, int stride, int x1, int x2, int y1, int y2,
        int quadrantId, ref int bestQuadrant, ref long minVariance) {

        if (x1 > x2 || y1 > y2) return;

        int count = 0;
        long sumL = 0, sumL2 = 0;

        for (int py = y1; py <= y2; py++) {
            byte* rowPtr = srcPtr + py * stride;
            for (int px = x1; px <= x2; px++) {
                byte* pixelPtr = rowPtr + (px << 2);
                byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                int lum = _lumR[r] + _lumG[g] + _lumB[b];
                sumL += lum;
                sumL2 += (long)lum * lum;
                count++;
            }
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
            case 0: qMinX = minX; qMaxX = midX; qMinY = minY; qMaxY = midY; break;
            case 1: qMinX = midX + 1; qMaxX = maxX; qMinY = minY; qMaxY = midY; break;
            case 2: qMinX = minX; qMaxX = midX; qMinY = midY + 1; qMaxY = maxY; break;
            default: qMinX = midX + 1; qMaxX = maxX; qMinY = midY + 1; qMaxY = maxY; break;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void AverageQuadrant32(byte* srcPtr, byte* dstPixel, int stride,
        int qMinX, int qMaxX, int qMinY, int qMaxY, byte alpha) {

        int sumR = 0, sumG = 0, sumB = 0, count = 0;

        for (int py = qMinY; py <= qMaxY; py++) {
            byte* rowPtr = srcPtr + py * stride;
            for (int px = qMinX; px <= qMaxX; px++) {
                byte* pixelPtr = rowPtr + (px << 2);
                sumB += pixelPtr[0];
                sumG += pixelPtr[1];
                sumR += pixelPtr[2];
                count++;
            }
        }

        float inv = GetReciprocal(count);
        dstPixel[0] = (byte)(sumB * inv);
        dstPixel[1] = (byte)(sumG * inv);
        dstPixel[2] = (byte)(sumR * inv);
        dstPixel[3] = alpha;
    }

    // Similar optimized implementations for 24bpp RGB
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void ProcessSmallWindow24(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds) {

        int optimalThreads = Math.Min(Environment.ProcessorCount, Math.Max(1, height / 32));
        int rowsPerThread = Math.Max(4, height / optimalThreads);

        Parallel.For(0, optimalThreads, threadId => {
            int startY = threadId * rowsPerThread;
            int endY = Math.Min(height, (threadId == optimalThreads - 1) ? height : startY + rowsPerThread);

            ProcessRowsSmall24(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds, startY, endY);
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessRowsSmall24(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int startY, int endY) {

        for (int y = startY; y < endY; y++) {
            int minY = Math.Max(0, y - halfWindow);
            int maxY = Math.Min(height - 1, y + halfWindow);
            int midY = (minY + maxY) >> 1;

            byte* srcRow = srcPtr + y * stride;
            byte* dstRow = dstPtr + y * stride;

            for (int x = 0; x < width; x++) {
                var (minX, maxX) = xBounds[x];
                int midX = (minX + maxX) >> 1;

                byte* dstPixel = dstRow + x * 3;
                ProcessPixelSmall24(srcPtr, dstPixel, stride, minX, maxX, minY, maxY, midX, midY);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelSmall24(byte* srcPtr, byte* dstPixel, int stride,
        int minX, int maxX, int minY, int maxY, int midX, int midY) {

        int bestQuadrant = 0;
        long minVariance = long.MaxValue;

        ProcessQuadrant24(srcPtr, stride, minX, midX, minY, midY, 0, ref bestQuadrant, ref minVariance);
        ProcessQuadrant24(srcPtr, stride, midX + 1, maxX, minY, midY, 1, ref bestQuadrant, ref minVariance);
        ProcessQuadrant24(srcPtr, stride, minX, midX, midY + 1, maxY, 2, ref bestQuadrant, ref minVariance);
        ProcessQuadrant24(srcPtr, stride, midX + 1, maxX, midY + 1, maxY, 3, ref bestQuadrant, ref minVariance);

        int qMinX, qMaxX, qMinY, qMaxY;
        GetQuadrantBounds(bestQuadrant, minX, maxX, minY, maxY, midX, midY,
            out qMinX, out qMaxX, out qMinY, out qMaxY);

        if (qMinX > qMaxX || qMinY > qMaxY) {
            byte* centerPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride +
                ((minX + ((maxX - minX) >> 1)) * 3);
            dstPixel[0] = centerPixel[0];
            dstPixel[1] = centerPixel[1];
            dstPixel[2] = centerPixel[2];
        }
        else {
            AverageQuadrant24(srcPtr, dstPixel, stride, qMinX, qMaxX, qMinY, qMaxY);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessQuadrant24(byte* srcPtr, int stride, int x1, int x2, int y1, int y2,
        int quadrantId, ref int bestQuadrant, ref long minVariance) {

        if (x1 > x2 || y1 > y2) return;

        int count = 0;
        long sumL = 0, sumL2 = 0;

        for (int py = y1; py <= y2; py++) {
            byte* rowPtr = srcPtr + py * stride;
            for (int px = x1; px <= x2; px++) {
                byte* pixelPtr = rowPtr + px * 3;
                byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];
                int lum = _lumR[r] + _lumG[g] + _lumB[b];
                sumL += lum;
                sumL2 += (long)lum * lum;
                count++;
            }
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
    private unsafe void AverageQuadrant24(byte* srcPtr, byte* dstPixel, int stride,
        int qMinX, int qMaxX, int qMinY, int qMaxY) {

        int sumR = 0, sumG = 0, sumB = 0, count = 0;

        for (int py = qMinY; py <= qMaxY; py++) {
            byte* rowPtr = srcPtr + py * stride;
            for (int px = qMinX; px <= qMaxX; px++) {
                byte* pixelPtr = rowPtr + px * 3;
                sumB += pixelPtr[0];
                sumG += pixelPtr[1];
                sumR += pixelPtr[2];
                count++;
            }
        }

        float inv = GetReciprocal(count);
        dstPixel[0] = (byte)(sumB * inv);
        dstPixel[1] = (byte)(sumG * inv);
        dstPixel[2] = (byte)(sumR * inv);
    }

    // Large window processing methods (simplified for brevity - similar optimizations apply)
    private unsafe void ProcessLargeWindow32(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds) {

        // Use the existing integral image approach but with optimizations
        int pw = width + 1;
        int ph = height + 1;
        long areaLong = (long)pw * ph;
        if (areaLong > int.MaxValue) throw new InvalidOperationException("image too large for integral arrays");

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
            BuildIntegrals32(srcPtr, width, height, stride, pw, sumR, sumG, sumB, sumL, sumL2);
            ProcessWithIntegrals32(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds,
                pw, sumR, sumG, sumB, sumL, sumL2);
        }
        finally {
            pool.Return(sumR);
            pool.Return(sumG);
            pool.Return(sumB);
            pool.Return(sumL);
            pool.Return(sumL2);
        }
    }

    private unsafe void ProcessLargeWindow24(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds) {

        // Similar implementation for 24bpp
        int pw = width + 1;
        int ph = height + 1;
        long areaLong = (long)pw * ph;
        if (areaLong > int.MaxValue) throw new InvalidOperationException("image too large for integral arrays");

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
            BuildIntegrals24(srcPtr, width, height, stride, pw, sumR, sumG, sumB, sumL, sumL2);
            ProcessWithIntegrals24(srcPtr, dstPtr, width, height, stride, halfWindow, xBounds,
                pw, sumR, sumG, sumB, sumL, sumL2);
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
    private unsafe void BuildIntegrals32(byte* srcPtr, int width, int height, int stride, int pw,
        long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2) {

        // Optimized integral building with better memory access patterns
        for (int y = 1; y <= height; y++) {
            byte* rowPtr = srcPtr + (y - 1) * stride;
            int baseIdx = y * pw;
            int baseAbove = (y - 1) * pw;

            long rowSumR = 0, rowSumG = 0, rowSumB = 0, rowSumL = 0, rowSumL2 = 0;

            for (int x = 1; x <= width; x++) {
                byte* pixelPtr = rowPtr + ((x - 1) << 2);
                byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];

                int lum = _lumR[r] + _lumG[g] + _lumB[b];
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
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void BuildIntegrals24(byte* srcPtr, int width, int height, int stride, int pw,
        long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2) {

        for (int y = 1; y <= height; y++) {
            byte* rowPtr = srcPtr + (y - 1) * stride;
            int baseIdx = y * pw;
            int baseAbove = (y - 1) * pw;

            long rowSumR = 0, rowSumG = 0, rowSumB = 0, rowSumL = 0, rowSumL2 = 0;

            for (int x = 1; x <= width; x++) {
                byte* pixelPtr = rowPtr + (x - 1) * 3;
                byte b = pixelPtr[0], g = pixelPtr[1], r = pixelPtr[2];

                int lum = _lumR[r] + _lumG[g] + _lumB[b];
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
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void ProcessWithIntegrals32(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int pw,
        long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2) {

        // Optimize thread count for large window processing
        int optimalThreads = Math.Min(Environment.ProcessorCount, Math.Max(1, height / (2 * Settings.KuwaharaWindowSize)));
        var range = Partitioner.Create(0, height, Math.Max(4, 2 * Settings.KuwaharaWindowSize));

        Parallel.ForEach(range, rangeChunk => {
            int startY = rangeChunk.Item1;
            int endY = rangeChunk.Item2;

            for (int y = startY; y < endY; y++) {
                int minY = Math.Max(0, y - halfWindow);
                int maxY = Math.Min(height - 1, y + halfWindow);
                int midY = (minY + maxY) >> 1;

                byte* srcRow = srcPtr + y * stride;
                byte* dstRow = dstPtr + y * stride;

                for (int x = 0; x < width; x++) {
                    var (minX, maxX) = xBounds[x];
                    int midX = (minX + maxX) >> 1;

                    byte* srcPixel = srcRow + (x << 2);
                    byte* dstPixel = dstRow + (x << 2);
                    byte alpha = srcPixel[3];

                    ProcessPixelWithIntegrals32(dstPixel, minX, maxX, minY, maxY, midX, midY,
                        alpha, pw, sumR, sumG, sumB, sumL, sumL2, srcPtr, stride);
                }
            }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelWithIntegrals32(byte* dstPixel, int minX, int maxX, int minY, int maxY,
        int midX, int midY, byte alpha, int pw, long[] sumR, long[] sumG, long[] sumB,
        long[] sumL, long[] sumL2, byte* srcPtr, int stride) {

        int bestQuadrant = 0;
        long minVariance = long.MaxValue;

        // Pre-compute quadrant dimensions
        int leftW = midX - minX + 1;
        int rightW = maxX - (midX + 1) + 1;
        int topH = midY - minY + 1;
        int botH = maxY - (midY + 1) + 1;

        int[] counts = {
            Math.Max(0, leftW) * Math.Max(0, topH),   // Q0
            Math.Max(0, rightW) * Math.Max(0, topH),  // Q1  
            Math.Max(0, leftW) * Math.Max(0, botH),   // Q2
            Math.Max(0, rightW) * Math.Max(0, botH)   // Q3
        };

        // Process each quadrant using integral images
        ProcessQuadrantIntegral(0, minX, midX, minY, midY, counts[0], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(1, midX + 1, maxX, minY, midY, counts[1], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(2, minX, midX, midY + 1, maxY, counts[2], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(3, midX + 1, maxX, midY + 1, maxY, counts[3], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);

        // Average the best quadrant
        int qMinX, qMaxX, qMinY, qMaxY;
        GetQuadrantBounds(bestQuadrant, minX, maxX, minY, maxY, midX, midY,
            out qMinX, out qMaxX, out qMinY, out qMaxY);

        if (qMinX > qMaxX || qMinY > qMaxY) {
            byte* centerPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride +
                ((minX + ((maxX - minX) >> 1)) << 2);
            *(uint*)dstPixel = *(uint*)centerPixel;
            dstPixel[3] = alpha;
        }
        else {
            AverageQuadrantIntegral32(dstPixel, qMinX, qMaxX, qMinY, qMaxY, alpha,
                pw, sumR, sumG, sumB);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ProcessQuadrantIntegral(int quadrantId, int x1, int x2, int y1, int y2, int count,
        int pw, long[] sumL, long[] sumL2, ref int bestQuadrant, ref long minVariance) {

        if (count <= 1 || x1 > x2 || y1 > y2) return;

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
    private void AverageQuadrantIntegral32(byte* dstPixel, int x1, int x2, int y1, int y2,
        byte alpha, int pw, long[] sumR, long[] sumG, long[] sumB) {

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
        dstPixel[3] = alpha;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private unsafe void ProcessWithIntegrals24(byte* srcPtr, byte* dstPtr, int width, int height,
        int stride, int halfWindow, (int min, int max)[] xBounds, int pw,
        long[] sumR, long[] sumG, long[] sumB, long[] sumL, long[] sumL2) {

        int optimalThreads = Math.Min(Environment.ProcessorCount, Math.Max(1, height / (2 * Settings.KuwaharaWindowSize)));
        var range = Partitioner.Create(0, height, Math.Max(4, 2 * Settings.KuwaharaWindowSize));

        Parallel.ForEach(range, rangeChunk => {
            int startY = rangeChunk.Item1;
            int endY = rangeChunk.Item2;

            for (int y = startY; y < endY; y++) {
                int minY = Math.Max(0, y - halfWindow);
                int maxY = Math.Min(height - 1, y + halfWindow);
                int midY = (minY + maxY) >> 1;

                byte* srcRow = srcPtr + y * stride;
                byte* dstRow = dstPtr + y * stride;

                for (int x = 0; x < width; x++) {
                    var (minX, maxX) = xBounds[x];
                    int midX = (minX + maxX) >> 1;

                    byte* dstPixel = dstRow + x * 3;

                    ProcessPixelWithIntegrals24(dstPixel, minX, maxX, minY, maxY, midX, midY,
                        pw, sumR, sumG, sumB, sumL, sumL2, srcPtr, stride);
                }
            }
        });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe void ProcessPixelWithIntegrals24(byte* dstPixel, int minX, int maxX, int minY, int maxY,
        int midX, int midY, int pw, long[] sumR, long[] sumG, long[] sumB,
        long[] sumL, long[] sumL2, byte* srcPtr, int stride) {

        int bestQuadrant = 0;
        long minVariance = long.MaxValue;

        int leftW = midX - minX + 1;
        int rightW = maxX - (midX + 1) + 1;
        int topH = midY - minY + 1;
        int botH = maxY - (midY + 1) + 1;

        int[] counts = {
            Math.Max(0, leftW) * Math.Max(0, topH),
            Math.Max(0, rightW) * Math.Max(0, topH),
            Math.Max(0, leftW) * Math.Max(0, botH),
            Math.Max(0, rightW) * Math.Max(0, botH)
        };

        ProcessQuadrantIntegral(0, minX, midX, minY, midY, counts[0], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(1, midX + 1, maxX, minY, midY, counts[1], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(2, minX, midX, midY + 1, maxY, counts[2], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);
        ProcessQuadrantIntegral(3, midX + 1, maxX, midY + 1, maxY, counts[3], pw, sumL, sumL2, ref bestQuadrant, ref minVariance);

        int qMinX, qMaxX, qMinY, qMaxY;
        GetQuadrantBounds(bestQuadrant, minX, maxX, minY, maxY, midX, midY,
            out qMinX, out qMaxX, out qMinY, out qMaxY);

        if (qMinX > qMaxX || qMinY > qMaxY) {
            byte* centerPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride +
                ((minX + ((maxX - minX) >> 1)) * 3);
            dstPixel[0] = centerPixel[0];
            dstPixel[1] = centerPixel[1];
            dstPixel[2] = centerPixel[2];
        }
        else {
            AverageQuadrantIntegral24(dstPixel, qMinX, qMaxX, qMinY, qMaxY, pw, sumR, sumG, sumB);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AverageQuadrantIntegral24(byte* dstPixel, int x1, int x2, int y1, int y2,
        int pw, long[] sumR, long[] sumG, long[] sumB) {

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
    }
}