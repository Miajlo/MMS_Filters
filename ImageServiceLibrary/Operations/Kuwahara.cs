using ImageServiceLibrary.Interfaces;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Operations;


internal class Kuwahara : NonLinearOperation {
    private readonly int _parameters;

    public Kuwahara(Bitmap previousState, int parameters) : base(previousState) {
        _parameters = parameters;
    }

    public override OperationType Type => OperationType.KUWAHARA;

    protected override Bitmap ApplyInternal(Bitmap input) {
        if (input.PixelFormat != PixelFormat.Format24bppRgb &&
            input.PixelFormat != PixelFormat.Format32bppArgb &&
            input.PixelFormat != PixelFormat.Format32bppRgb) {
            throw new ArgumentException("Unsupported pixel format. Use 24bpp RGB or 32bpp ARGB/RGB.");
        }

        var result = new Bitmap(input.Width, input.Height, input.PixelFormat);
        var kernelSize = _parameters;
        var radius = kernelSize / 2;
        var bytesPerPixel = input.PixelFormat == PixelFormat.Format24bppRgb ? 3 : 4;

        var inputData = input.LockBits(new Rectangle(0, 0, input.Width, input.Height),
            ImageLockMode.ReadOnly, input.PixelFormat);
        var outputData = result.LockBits(new Rectangle(0, 0, result.Width, result.Height),
            ImageLockMode.WriteOnly, result.PixelFormat);

        try {
            unsafe {
                byte* inputPtr = (byte*)inputData.Scan0;
                byte* outputPtr = (byte*)outputData.Scan0;

                int width = input.Width;
                int height = input.Height;
                int stride = inputData.Stride;

                // Process image in parallel by rows
                Parallel.For(radius, height - radius, y => {
                    ProcessRow(inputPtr, outputPtr, y, width, height, stride, radius, bytesPerPixel);
                });

                // Handle border pixels by copying from original
                CopyBorderPixels(inputPtr, outputPtr, width, height, stride, radius, bytesPerPixel);
            }
        }
        finally {
            input.UnlockBits(inputData);
            result.UnlockBits(outputData);
        }

        return result;
    }

    private unsafe void ProcessRow(byte* inputPtr, byte* outputPtr, int y, int width, int height,
        int stride, int radius, int bytesPerPixel) {
        for (int x = radius; x < width - radius; x++) {
            var result = ApplyKuwaharaFilter(inputPtr, x, y, width, height, stride, radius, bytesPerPixel);

            byte* pixel = outputPtr + (y * stride) + (x * bytesPerPixel);
            pixel[0] = result.B; // Blue
            pixel[1] = result.G; // Green
            pixel[2] = result.R; // Red

            if (bytesPerPixel == 4)
                pixel[3] = result.A; // Alpha
        }
    }

    private unsafe (byte R, byte G, byte B, byte A) ApplyKuwaharaFilter(byte* inputPtr, int centerX, int centerY,
        int width, int height, int stride, int radius, int bytesPerPixel) {
        // Kuwahara filter divides the kernel into 4 quadrants and selects the one with minimum variance
        var quadrants = new[]
        {
            new { startX = -radius, endX = 0, startY = -radius, endY = 0 }, // Top-left
            new { startX = 0, endX = radius, startY = -radius, endY = 0 },  // Top-right
            new { startX = -radius, endX = 0, startY = 0, endY = radius },  // Bottom-left
            new { startX = 0, endX = radius, startY = 0, endY = radius }    // Bottom-right
        };

        double minVariance = double.MaxValue;
        (double meanR, double meanG, double meanB, double meanA) bestQuadrant = (0, 0, 0, 0);

        foreach (var quad in quadrants) {
            var stats = CalculateQuadrantStats(inputPtr, centerX, centerY, quad.startX, quad.endX,
                quad.startY, quad.endY, width, height, stride, bytesPerPixel);

            // Calculate variance as average of RGB variances
            double variance = (stats.varianceR + stats.varianceG + stats.varianceB) / 3.0;

            if (variance < minVariance) {
                minVariance = variance;
                bestQuadrant = (stats.meanR, stats.meanG, stats.meanB, stats.meanA);
            }
        }

        return (
            R: (byte)Math.Clamp(bestQuadrant.meanR, 0, 255),
            G: (byte)Math.Clamp(bestQuadrant.meanG, 0, 255),
            B: (byte)Math.Clamp(bestQuadrant.meanB, 0, 255),
            A: (byte)Math.Clamp(bestQuadrant.meanA, 0, 255)
        );
    }

    private unsafe (double meanR, double meanG, double meanB, double meanA,
                   double varianceR, double varianceG, double varianceB)
        CalculateQuadrantStats(byte* inputPtr, int centerX, int centerY, int startX, int endX,
                              int startY, int endY, int width, int height, int stride, int bytesPerPixel) {
        double sumR = 0, sumG = 0, sumB = 0, sumA = 0;
        double sumR2 = 0, sumG2 = 0, sumB2 = 0;
        int count = 0;

        // Calculate means
        for (int dy = startY; dy <= endY; dy++) {
            for (int dx = startX; dx <= endX; dx++) {
                int x = centerX + dx;
                int y = centerY + dy;

                // Boundary check
                if (x < 0 || x >= width || y < 0 || y >= height)
                    continue;

                byte* pixel = inputPtr + (y * stride) + (x * bytesPerPixel);
                byte b = pixel[0];
                byte g = pixel[1];
                byte r = pixel[2];
                byte a = bytesPerPixel == 4 ? pixel[3] : (byte)255;

                sumR += r;
                sumG += g;
                sumB += b;
                sumA += a;

                sumR2 += r * r;
                sumG2 += g * g;
                sumB2 += b * b;

                count++;
            }
        }

        if (count == 0)
            return (0, 0, 0, 255, 0, 0, 0);

        double meanR = sumR / count;
        double meanG = sumG / count;
        double meanB = sumB / count;
        double meanA = sumA / count;

        // Calculate variances
        double varianceR = (sumR2 / count) - (meanR * meanR);
        double varianceG = (sumG2 / count) - (meanG * meanG);
        double varianceB = (sumB2 / count) - (meanB * meanB);

        return (meanR, meanG, meanB, meanA, varianceR, varianceG, varianceB);
    }

    private unsafe void CopyBorderPixels(byte* inputPtr, byte* outputPtr, int width, int height,
        int stride, int radius, int bytesPerPixel) {
        // Copy top and bottom borders
        for (int y = 0; y < radius; y++) {
            // Top border
            byte* srcTop = inputPtr + (y * stride);
            byte* dstTop = outputPtr + (y * stride);

            // Bottom border
            byte* srcBottom = inputPtr + ((height - 1 - y) * stride);
            byte* dstBottom = outputPtr + ((height - 1 - y) * stride);

            for (int x = 0; x < width * bytesPerPixel; x++) {
                dstTop[x] = srcTop[x];
                dstBottom[x] = srcBottom[x];
            }
        }

        // Copy left and right borders (excluding corners already copied)
        for (int y = radius; y < height - radius; y++) {
            byte* srcRow = inputPtr + (y * stride);
            byte* dstRow = outputPtr + (y * stride);

            // Left border
            for (int x = 0; x < radius * bytesPerPixel; x++) {
                dstRow[x] = srcRow[x];
            }

            // Right border
            for (int x = (width - radius) * bytesPerPixel; x < width * bytesPerPixel; x++) {
                dstRow[x] = srcRow[x];
            }
        }
    }
}