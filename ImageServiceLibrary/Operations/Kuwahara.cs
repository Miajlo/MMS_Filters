using ImageServiceLibrary.Interfaces;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations
{
    internal class Kuwahara : NonLinearOperation
    {
        private readonly int _windowSize;

        public Kuwahara(Bitmap previousState, int parameters) : base(previousState)
        {
            if (parameters < 1) throw new ArgumentException("window size must be >= 1", nameof(parameters));
            _windowSize = parameters;
        }

        public override OperationType Type => OperationType.KUWAHARA;

        protected override Bitmap ApplyInternal(Bitmap input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (input.PixelFormat != PixelFormat.Format24bppRgb &&
                input.PixelFormat != PixelFormat.Format32bppArgb &&
                input.PixelFormat != PixelFormat.Format32bppRgb)
                throw new ArgumentException("Unsupported pixel format. Use 24bpp RGB or 32bpp ARGB/RGB.");

            if (_windowSize <= 1) return new Bitmap(input);

            int width = input.Width;
            int height = input.Height;
            int bytesPerPixel = (input.PixelFormat == PixelFormat.Format24bppRgb) ? 3 : 4;

            // Lock source to managed buffer
            var srcData = input.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, input.PixelFormat);
            int srcStride = srcData.Stride;
            int srcTotal = srcStride * height;
            byte[] src = new byte[srcTotal];
            Marshal.Copy(srcData.Scan0, src, 0, srcTotal);

            // Prepare destination bitmap and buffer
            var result = new Bitmap(width, height, input.PixelFormat);
            var dstData = result.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, result.PixelFormat);
            int dstStride = dstData.Stride;
            int dstTotal = dstStride * height;
            byte[] dst = new byte[dstTotal];

            // Integral image dimensions (padded)
            int w1 = width + 1;
            int h1 = height + 1;
            int integralSize = w1 * h1;

            // Allocate integrals as floats (padded)
            float[] II_R = new float[integralSize];
            float[] II_G = new float[integralSize];
            float[] II_B = new float[integralSize];
            float[] II_L = new float[integralSize];
            float[] II_L2 = new float[integralSize];

            // local helper to compute index into padded integrals: (iy * w1 + ix)
            static int IIIdx(int ix, int iy, int w1) => iy * w1 + ix;

            try
            {
                // Build integrals: for each pixel (x,y) add values into II[(x+1,y+1)] using:
                // II[x+1,y+1] = val + II[x+1,y] + II[x,y+1] - II[x,y]
                for (int y = 0; y < height; y++)
                {
                    int rowBase = y * srcStride;
                    for (int x = 0; x < width; x++)
                    {
                        int sidx = rowBase + x * bytesPerPixel;
                        byte b = src[sidx + 0];
                        byte g = src[sidx + 1];
                        byte r = src[sidx + 2];
                        // luminance Rec.601 in 0..255 space
                        float l = 0.2989f * r + 0.5870f * g + 0.1140f * b;

                        int ix = x + 1;
                        int iy = y + 1;

                        int A = IIIdx(ix, iy, w1);
                        int B = IIIdx(ix, iy - 1, w1);    // up
                        int C = IIIdx(ix - 1, iy, w1);    // left
                        int D = IIIdx(ix - 1, iy - 1, w1);// up-left

                        II_R[A] = r + II_R[B] + II_R[C] - II_R[D];
                        II_G[A] = g + II_G[B] + II_G[C] - II_G[D];
                        II_B[A] = b + II_B[B] + II_B[C] - II_B[D];
                        II_L[A] = l + II_L[B] + II_L[C] - II_L[D];
                        II_L2[A] = l * l + II_L2[B] + II_L2[C] - II_L2[D];
                    }
                }

                // Helper: sum of integral inside inclusive rectangle x1..x2, y1..y2 (image coords 0-based)
                float RectSum(float[] II, int x1, int y1, int x2, int y2)
                {
                    // clamp
                    if (x1 < 0) x1 = 0;
                    if (y1 < 0) y1 = 0;
                    if (x2 >= width) x2 = width - 1;
                    if (y2 >= height) y2 = height - 1;
                    if (x1 > x2 || y1 > y2) return 0f;

                    // convert to padded indices
                    int ix1 = x1;
                    int iy1 = y1;
                    int ix2 = x2;
                    int iy2 = y2;

                    // Using padded layout: value = II[(iy2+1, ix2+1)] - II[(iy1, ix2+1)] - II[(iy2+1, ix1)] + II[(iy1, ix1)]
                    int D = IIIdx(ix2 + 1, iy2 + 1, w1);
                    int B = IIIdx(ix2 + 1, iy1, w1);
                    int C = IIIdx(ix1, iy2 + 1, w1);
                    int A = IIIdx(ix1, iy1, w1);
                    return II[D] - II[B] - II[C] + II[A];
                }

                int half = _windowSize / 2;
                int quadrantSize = (int)Math.Ceiling(_windowSize / 2.0);

                // Process every pixel (parallel by rows)
                Parallel.For(0, height, y =>
                {
                    int dstRow = y * dstStride;
                    for (int x = 0; x < width; x++)
                    {
                        double minVar = double.MaxValue;
                        float bestR = 0f, bestG = 0f, bestB = 0f;

                        // top-left quadrant: [tlX .. tlX+quadrantSize-1] x [tlY .. tlY+quadrantSize-1]
                        int tlX = x - half;
                        int tlY = y - half;

                        // Quadrant A (top-left)
                        {
                            int x1 = tlX;
                            int y1 = tlY;
                            int x2 = tlX + quadrantSize - 1;
                            int y2 = tlY + quadrantSize - 1;
                            // clamp inside RectSum
                            float sL = RectSum(II_L, x1, y1, x2, y2);
                            float sL2 = RectSum(II_L2, x1, y1, x2, y2);
                            int count = (Math.Max(0, Math.Min(x2, width - 1) - Math.Max(x1, 0) + 1))
                                      * (Math.Max(0, Math.Min(y2, height - 1) - Math.Max(y1, 0) + 1));
                            if (count > 0)
                            {
                                double meanL = sL / count;
                                double var = (sL2 / count) - (meanL * meanL);
                                if (var < minVar)
                                {
                                    minVar = var;
                                    bestR = RectSum(II_R, x1, y1, x2, y2) / count;
                                    bestG = RectSum(II_G, x1, y1, x2, y2) / count;
                                    bestB = RectSum(II_B, x1, y1, x2, y2) / count;
                                }
                            }
                        }

                        // Quadrant B (top-right)
                        {
                            int x1 = tlX + quadrantSize;
                            int y1 = tlY;
                            int x2 = tlX + _windowSize - 1;
                            int y2 = tlY + quadrantSize - 1;
                            float sL = RectSum(II_L, x1, y1, x2, y2);
                            float sL2 = RectSum(II_L2, x1, y1, x2, y2);
                            int count = (Math.Max(0, Math.Min(x2, width - 1) - Math.Max(x1, 0) + 1))
                                      * (Math.Max(0, Math.Min(y2, height - 1) - Math.Max(y1, 0) + 1));
                            if (count > 0)
                            {
                                double meanL = sL / count;
                                double var = (sL2 / count) - (meanL * meanL);
                                if (var < minVar)
                                {
                                    minVar = var;
                                    bestR = RectSum(II_R, x1, y1, x2, y2) / count;
                                    bestG = RectSum(II_G, x1, y1, x2, y2) / count;
                                    bestB = RectSum(II_B, x1, y1, x2, y2) / count;
                                }
                            }
                        }

                        // Quadrant C (bottom-left)
                        {
                            int x1 = tlX;
                            int y1 = tlY + quadrantSize;
                            int x2 = tlX + quadrantSize - 1;
                            int y2 = tlY + _windowSize - 1;
                            float sL = RectSum(II_L, x1, y1, x2, y2);
                            float sL2 = RectSum(II_L2, x1, y1, x2, y2);
                            int count = (Math.Max(0, Math.Min(x2, width - 1) - Math.Max(x1, 0) + 1))
                                      * (Math.Max(0, Math.Min(y2, height - 1) - Math.Max(y1, 0) + 1));
                            if (count > 0)
                            {
                                double meanL = sL / count;
                                double var = (sL2 / count) - (meanL * meanL);
                                if (var < minVar)
                                {
                                    minVar = var;
                                    bestR = RectSum(II_R, x1, y1, x2, y2) / count;
                                    bestG = RectSum(II_G, x1, y1, x2, y2) / count;
                                    bestB = RectSum(II_B, x1, y1, x2, y2) / count;
                                }
                            }
                        }

                        // Quadrant D (bottom-right)
                        {
                            int x1 = tlX + quadrantSize;
                            int y1 = tlY + quadrantSize;
                            int x2 = tlX + _windowSize - 1;
                            int y2 = tlY + _windowSize - 1;
                            float sL = RectSum(II_L, x1, y1, x2, y2);
                            float sL2 = RectSum(II_L2, x1, y1, x2, y2);
                            int count = (Math.Max(0, Math.Min(x2, width - 1) - Math.Max(x1, 0) + 1))
                                      * (Math.Max(0, Math.Min(y2, height - 1) - Math.Max(y1, 0) + 1));
                            if (count > 0)
                            {
                                double meanL = sL / count;
                                double var = (sL2 / count) - (meanL * meanL);
                                if (var < minVar)
                                {
                                    minVar = var;
                                    bestR = RectSum(II_R, x1, y1, x2, y2) / count;
                                    bestG = RectSum(II_G, x1, y1, x2, y2) / count;
                                    bestB = RectSum(II_B, x1, y1, x2, y2) / count;
                                }
                            }
                        }

                        // write pixel (B G R ordering)
                        int outIdx = dstRow + x * bytesPerPixel;
                        dst[outIdx + 0] = (byte)ClampToByte(Math.Round(bestB));
                        dst[outIdx + 1] = (byte)ClampToByte(Math.Round(bestG));
                        dst[outIdx + 2] = (byte)ClampToByte(Math.Round(bestR));
                        if (bytesPerPixel == 4)
                        {
                            // preserve alpha from source pixel
                            int sIdx = y * srcStride + x * bytesPerPixel;
                            dst[outIdx + 3] = src[sIdx + 3];
                        }
                    }
                });

                // copy dst buffer to result bitmap
                Marshal.Copy(dst, 0, dstData.Scan0, dstTotal);
            }
            finally
            {
                input.UnlockBits(srcData);
                result.UnlockBits(dstData);
            }

            return result;
        }

        private static int ClampToByte(double v)
        {
            if (v < 0) return 0;
            if (v > 255) return 255;
            return (int)v;
        }
    }
}
