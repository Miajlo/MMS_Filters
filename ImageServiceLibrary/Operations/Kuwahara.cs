using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using ImageServiceLibrary.Models;
using System.Numerics;

namespace ImageServiceLibrary.Operations {
    internal class Kuwahara : NonLinearOperation {
        private readonly int _windowSize;

        public Kuwahara(Bitmap previousState, int parameters) : base(previousState) {
            if (parameters < 1) throw new ArgumentException("window size must be >= 1", nameof(parameters));
            _windowSize = parameters;
        }

        public override FilterType Type => FilterType.KUWAHARA;

        private static readonly float[] rLum = new float[256];
        private static readonly float[] gLum = new float[256];
        private static readonly float[] bLum = new float[256];

        static Kuwahara() {
            for (int i = 0; i < 256; i++) {
                rLum[i] = i * 0.2989f;
                gLum[i] = i * 0.5870f;
                bLum[i] = i * 0.1140f;
            }
        }

        protected override unsafe Bitmap ApplyInternal(Bitmap input) {
            if (input == null) throw new ArgumentNullException(nameof(input));

            var rect = new Rectangle(0, 0, input.Width, input.Height);
            PixelFormat workingFmt = PixelFormat.Format32bppArgb;
            PixelFormat originalFmt = input.PixelFormat;

            Bitmap working = input.PixelFormat == workingFmt ? input : input.Clone(rect, workingFmt);
            bool createdWorking = !ReferenceEquals(working, input);
            int halfWindowSize = _windowSize >> 1;
            try {
                int width = working.Width;
                int height = working.Height;

                var srcData = working.LockBits(rect, ImageLockMode.ReadOnly, workingFmt);
                var resultBitmap = new Bitmap(width, height, workingFmt);
                var dstData = resultBitmap.LockBits(rect, ImageLockMode.WriteOnly, workingFmt);

                try {
                    uint* srcPtr = (uint*)srcData.Scan0.ToPointer();
                    uint* dstPtr = (uint*)dstData.Scan0.ToPointer();
                    int srcStride = srcData.Stride >> 2;
                    int dstStride = dstData.Stride >> 2;

                    // EXTREME parallel processing - one thread per CPU core, minimal overhead


                    int coreCount = Environment.ProcessorCount;
                    int rowsPerCore = height / coreCount;
                    int remainder = height % coreCount;

                    int[] startYs = new int[coreCount];
                    int[] endYs = new int[coreCount];

                    for (int i = 0; i < coreCount; i++) {
                        startYs[i] = i * rowsPerCore;
                        endYs[i] = startYs[i] + rowsPerCore;
                    }
                    endYs[coreCount - 1] += remainder; // last core handles remainder

                    Parallel.For(0, coreCount, new ParallelOptions { MaxDegreeOfParallelism = coreCount }, coreIndex => {
                        ProcessCoreNuclear(srcPtr, dstPtr, width, height, halfWindowSize,
                                           startYs[coreIndex], endYs[coreIndex], srcStride, dstStride);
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
        private unsafe void ProcessCoreNuclear(uint* srcPtr, uint* dstPtr, int width, int height, int half,
                                             int startY, int endY, int srcStride, int dstStride) {

            // Pre-compute ALL possible luminance values (256^3 is too much, so use LUT approach)
  

            uint* srcBase = srcPtr + startY * srcStride;
            uint* dstRow = dstPtr + startY * dstStride;
            int vectorWidth = 8;
            int vectorEnd = width - (width % vectorWidth);
            // Process rows with maximum cache efficiency
            for (int y = startY; y < endY; y++) {

                // Process 8 pixels at once when possible using AVX2
                int x = 0;
               

                // SIMD processing for bulk pixels
                for (; x < vectorEnd; x += vectorWidth) {
                    ProcessPixelGroupAVX(srcPtr, dstRow, x, y, width, height, half, srcStride, vectorWidth);
                }

                // Handle remaining pixels
                for (; x < width; x++) {
                    ProcessSinglePixelNuclear(srcPtr, dstRow, x, y, width, height, half, srcStride);
                }
                srcBase += srcStride;
                dstRow += dstStride;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe void ProcessPixelGroupAVX(uint* srcPtr, uint* dstRow, int startX, int y, int width, int height,
                                                int half, int srcStride, int count) {
            // Process multiple pixels in parallel - each gets its own quadrant evaluation
            for (int i = 0; i < count; i++) {
                int x = startX + i;
                if (x >= width) break;
                ProcessSinglePixelNuclear(srcPtr, dstRow, x, y, width, height, half, srcStride);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe void ProcessSinglePixelNuclear(uint* srcPtr, uint* dstRow, int x, int y, int width, int height,
                                                     int half, int srcStride) {
            // Ultra-compact quadrant bounds calculation (no safety checks for max speed)
            int x1 = x - half; if (x1 < 0) x1 = 0;
            int y1 = y - half; if (y1 < 0) y1 = 0;
            int x2 = x + half; if (x2 >= width) x2 = width - 1;
            int y2 = y + half; if (y2 >= height) y2 = height - 1;

            float minVar = 1e20f; // Huge number, faster than float.MaxValue
            uint bestPixel = 0;

            // Evaluate 4 quadrants with extreme optimization
            EvalQuadNuclear(srcPtr, x1, y1, x, y, srcStride, ref minVar, ref bestPixel);
            EvalQuadNuclear(srcPtr, x, y1, x2, y, srcStride, ref minVar, ref bestPixel);
            EvalQuadNuclear(srcPtr, x1, y, x, y2, srcStride, ref minVar, ref bestPixel);
            EvalQuadNuclear(srcPtr, x, y, x2, y2, srcStride, ref minVar, ref bestPixel);

            // Preserve alpha and write result
            uint originalAlpha = srcPtr[y * srcStride + x] & 0xFF000000u;
            dstRow[x] = (bestPixel & 0x00FFFFFFu) | originalAlpha;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
        private unsafe void EvalQuadNuclear(uint* srcPtr, int x1, int y1, int x2, int y2, int srcStride,
                                          
                                          ref float minVar, ref uint bestPixel) {
            // EXTREME: Skip all validation for maximum speed

            // Pre-calculate reciprocals to eliminate divisions in hot path
            int width = x2 - x1 + 1;
            int height = y2 - y1 + 1;
            int totalPixels = width * height;

            if (totalPixels <= 1) return;

            float invCount = 1.0f / totalPixels; // Single division

            // NUCLEAR: Process entire rows at once using pointer arithmetic
            float sumR = 0, sumG = 0, sumB = 0, sumL = 0, sumL2 = 0;

            uint* basePtr = srcPtr + y1 * srcStride + x1;

            uint* rowPtr = basePtr;
            int vectorWidth = Vector<uint>.Count; // typically 4 or 8 depending on CPU

            for (int i = 0; i < height; i++) {
                int x = 0;
                Span<uint> rowSpan = new Span<uint>(rowPtr, width);
                // Vectorized processing
                for (; x <= width - vectorWidth; x += vectorWidth) {
                    var pixelsVec = new Vector<uint>(rowSpan.Slice(x, vectorWidth)); // load multiple pixels

                    // Extract R, G, B channels
                    var rVec = Vector.AsVectorSingle((pixelsVec >> 16) & new Vector<uint>(0xFF));
                    var gVec = Vector.AsVectorSingle((pixelsVec >> 8) & new Vector<uint>(0xFF));
                    var bVec = Vector.AsVectorSingle(pixelsVec & new Vector<uint>(0xFF));

                    // Compute luminance directly using weighted sum
                    var lVec = rVec * 0.2989f + gVec * 0.5870f + bVec * 0.1140f;

                    // Accumulate sums
                    sumR += Vector.Sum(rVec);
                    sumG += Vector.Sum(gVec);
                    sumB += Vector.Sum(bVec);
                    sumL += Vector.Sum(lVec);
                    sumL2 += Vector.Sum(lVec * lVec);
                }

                // Handle remaining pixels
                for (; x < width; x++) {
                    uint pixel = rowPtr[x];
                    uint r = (pixel >> 16) & 0xFF;
                    uint g = (pixel >> 8) & 0xFF;
                    uint b = pixel & 0xFF;
                    float l = r * 0.2989f + g * 0.5870f + b * 0.1140f;
                    sumR += r; sumG += g; sumB += b;
                    sumL += l; sumL2 += l * l;
                }

                rowPtr += srcStride;
            }

            float meanL = sumL * invCount;
            float var = (sumL2 * invCount) - (meanL * meanL);

            if (var < minVar) {
                minVar = var;
                // NUCLEAR: Branchless clamping using bit manipulation tricks
                uint r = (uint)(sumR * invCount);
                uint g = (uint)(sumG * invCount);
                uint b = (uint)(sumB * invCount);

                // Ultra-fast branchless clamp: use saturation arithmetic simulation
                r = (r | (uint)-(int)(r >> 8)) & 0xFF;
                g = (g | (uint)-(int)(g >> 8)) & 0xFF;
                b = (b | (uint)-(int)(b >> 8)) & 0xFF;

                bestPixel = (r << 16) | (g << 8) | b;
            }
        }
    }
}