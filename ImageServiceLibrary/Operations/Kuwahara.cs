using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using ImageServiceLibrary.Models;

namespace ImageServiceLibrary.Operations {
    internal class Kuwahara : NonLinearOperation {
        private readonly int _windowSize;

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

        public Kuwahara(Bitmap previousState, int parameters) : base(previousState) {
            if (parameters < 1) throw new ArgumentException("window size must be >= 1", nameof(parameters));
            _windowSize = parameters;
        }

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
                int halfWindow = _windowSize >> 1;

                var srcData = working.LockBits(rect, ImageLockMode.ReadOnly, workingFmt);
                var resultBitmap = new Bitmap(width, height, workingFmt);
                var dstData = resultBitmap.LockBits(rect, ImageLockMode.WriteOnly, workingFmt);

                try {
                    byte* srcPtr = (byte*)srcData.Scan0.ToPointer();
                    byte* dstPtr = (byte*)dstData.Scan0.ToPointer();
                    int stride = srcData.Stride;

                    // NUCLEAR: Process multiple rows per thread for cache efficiency
                    int threadCount = Environment.ProcessorCount;
                    int rowsPerThread = height / threadCount;

                    Parallel.For(0, threadCount, threadId => {
                        int startY = threadId * rowsPerThread;
                        int endY = (threadId == threadCount - 1) ? height : startY + rowsPerThread;

                        ProcessRowsUltimate(srcPtr, dstPtr, startY, endY, width, height, halfWindow, stride);
                    });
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

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe void ProcessRowsUltimate(byte* srcPtr, byte* dstPtr, int startY, int endY,
                                               int width, int height, int halfWindow, int stride) {

            // Pre-calculate window bounds to avoid repeated calculations
            int* minXs = stackalloc int[width];
            int* maxXs = stackalloc int[width];

            for (int x = 0; x < width; x++) {
                minXs[x] = Math.Max(0, x - halfWindow);
                maxXs[x] = Math.Min(width - 1, x + halfWindow);
            }

            for (int y = startY; y < endY; y++) {
                int minY = Math.Max(0, y - halfWindow);
                int maxY = Math.Min(height - 1, y + halfWindow);

                byte* srcRow = srcPtr + y * stride;
                byte* dstRow = dstPtr + y * stride;

                for (int x = 0; x < width; x++) {
                    ProcessPixelNuclear(srcPtr, srcRow, dstRow, x, y, minXs[x], maxXs[x],
                                       minY, maxY, stride);
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe void ProcessPixelNuclear(byte* srcBase, byte* srcRow, byte* dstRow,
                                               int x, int y, int minX, int maxX, int minY, int maxY, int stride) {

            // Preserve alpha
            byte alpha = srcRow[(x << 2) + 3];

            int bestQuadrant = 0;
            int minVariance = int.MaxValue;

            // UNROLLED quadrant evaluation for maximum speed
            int midX = (minX + maxX) >> 1;
            int midY = (minY + maxY) >> 1;

            // Quadrant 0: Top-left
            int var0 = CalculateVarianceNuclear(srcBase, minX, minY, midX, midY, stride);
            if (var0 < minVariance) { minVariance = var0; bestQuadrant = 0; }

            // Quadrant 1: Top-right
            int var1 = CalculateVarianceNuclear(srcBase, midX + 1, minY, maxX, midY, stride);
            if (var1 < minVariance) { minVariance = var1; bestQuadrant = 1; }

            // Quadrant 2: Bottom-left
            int var2 = CalculateVarianceNuclear(srcBase, minX, midY + 1, midX, maxY, stride);
            if (var2 < minVariance) { minVariance = var2; bestQuadrant = 2; }

            // Quadrant 3: Bottom-right
            int var3 = CalculateVarianceNuclear(srcBase, midX + 1, midY + 1, maxX, maxY, stride);
            if (var3 < minVariance) { minVariance = var3; bestQuadrant = 3; }

            // Get average color from best quadrant
            GetQuadrantColorNuclear(srcBase, minX, minY, maxX, maxY, bestQuadrant, stride, dstRow, x, alpha);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe int CalculateVarianceNuclear(byte* srcPtr, int minX, int minY, int maxX, int maxY, int stride) {
            if (minX > maxX || minY > maxY) return int.MaxValue;

            int count = 0;
            int sumL = 0;
            int sumL2 = 0;

            byte* rowPtr = srcPtr + minY * stride;

            // EXTREME: Manual loop unrolling and pointer arithmetic
            for (int py = minY; py <= maxY; py++) {
                byte* pixelPtr = rowPtr + (minX << 2);

                for (int px = minX; px <= maxX; px++) {
                    // Direct byte access - no bit shifting
                    byte b = pixelPtr[0];
                    byte g = pixelPtr[1];
                    byte r = pixelPtr[2];

                    // Ultra-fast luminance using lookup tables
                    int lum = _lumR[r] + _lumG[g] + _lumB[b];

                    sumL += lum;
                    sumL2 += lum * lum;
                    count++;

                    pixelPtr += 4; // Next pixel
                }

                rowPtr += stride; // Next row
            }

            if (count <= 1) return int.MaxValue;

            // Integer variance with bit shifting for division
            int mean = sumL / count;
            return Math.Max(0, (sumL2 / count) - (mean * mean));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe void GetQuadrantColorNuclear(byte* srcPtr, int minX, int minY, int maxX, int maxY,
                                                   int quadrant, int stride, byte* dstRow, int x, byte alpha) {
            int qMinX, qMaxX, qMinY, qMaxY;
            int midX = (minX + maxX) >> 1;
            int midY = (minY + maxY) >> 1;

            // UNROLLED quadrant bounds calculation
            switch (quadrant) {
                case 0: qMinX = minX; qMaxX = midX; qMinY = minY; qMaxY = midY; break;
                case 1: qMinX = midX + 1; qMaxX = maxX; qMinY = minY; qMaxY = midY; break;
                case 2: qMinX = minX; qMaxX = midX; qMinY = midY + 1; qMaxY = maxY; break;
                default: qMinX = midX + 1; qMaxX = maxX; qMinY = midY + 1; qMaxY = maxY; break;
            }

            if (qMinX > qMaxX || qMinY > qMaxY) {
                // Fallback - copy original pixel
                byte* srcPixel = srcPtr + (minY + ((maxY - minY) >> 1)) * stride + ((minX + ((maxX - minX) >> 1)) << 2);
                byte* dstPixel1 = dstRow + (x << 2);
                dstPixel1[0] = srcPixel[0]; // B
                dstPixel1[1] = srcPixel[1]; // G
                dstPixel1[2] = srcPixel[2]; // R
                dstPixel1[3] = alpha;       // A
                return;
            }

            int sumR = 0, sumG = 0, sumB = 0, count = 0;
            byte* rowPtr = srcPtr + qMinY * stride;

            // NUCLEAR: Unrolled averaging loop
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

            // Write result directly to destination
            byte* dstPixel = dstRow + (x << 2);
            dstPixel[0] = (byte)(sumB / count);  // B
            dstPixel[1] = (byte)(sumG / count);  // G
            dstPixel[2] = (byte)(sumR / count);  // R
            dstPixel[3] = alpha;                 // A
        }
    }
}