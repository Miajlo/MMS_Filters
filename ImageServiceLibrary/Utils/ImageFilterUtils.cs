using ImageServiceLibrary.Models;
using System.Text;

namespace ImageServiceLibrary.Utils;


public static class ImageFilterUtils {
    /// <summary>
    /// Creates a sharpening kernel based on mathematical principles
    /// </summary>
    /// <param name="size">Kernel size (must be odd and >= 3)</param>
    /// <param name="shape">Shape/pattern of the kernel</param>
    /// <param name="intensity">Sharpening intensity (0.0 = no effect, 1.0 = standard, higher = more aggressive)</param>
    /// <param name="normalize">Whether to normalize the kernel to maintain brightness</param>
    /// <returns>Floating-point kernel for precise calculations</returns>
    public static float[,] CreateSharpenKernel(int size = 3, KernelShape shape = KernelShape.CROSS,
                                               float intensity = 1.0f, bool normalize = true, byte chebyshevOrder=1) {
        if (size % 2 == 0 || size < 3)
            throw new ArgumentException("Size must be an odd number and >= 3.");

        if (intensity < 0)
            throw new ArgumentException("Intensity must be non-negative.");

        switch (shape) {
            case KernelShape.CROSS:
                return CreateCrossKernel(size, intensity, normalize);

            case KernelShape.FULL:
                return CreateFullKernel(size, intensity, normalize);
            case KernelShape.CHEBYSHEV:
                return CreateChebyshevKernel(size, chebyshevOrder,intensity);

            default:
                throw new ArgumentException($"Unsupported kernel shape: {shape}");
        }
    }

    /// <summary>
    /// Creates a cross-shaped (4-connected) sharpening kernel
    /// </summary>
    private static float[,] CreateCrossKernel(int size, float intensity, bool normalize) {
        float[,] kernel = new float[size, size];
        int center = size / 2;

        // Calculate distances from center using Chebyshev distance (max of horizontal/vertical distance)
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                int dx = Math.Abs(x - center);
                int dy = Math.Abs(y - center);
                int manhattanDistance = dx + dy;

                if (x == center && y == center) {
                    // Center pixel - will be calculated later
                    kernel[y, x] = 0;
                }
                else if ((x == center) || (y == center)) {
                    // Cross pattern - inversely proportional to distance
                    kernel[y, x] = -intensity / manhattanDistance;
                }
                else {
                    // Not part of cross pattern
                    kernel[y, x] = 0;
                }
            }
        }

        // Calculate center value to maintain proper sum
        float sum = 0;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (!(x == center && y == center))
                    sum += kernel[y, x];

        // Center value should negate the sum plus add the sharpening effect
        kernel[center, center] = normalize ? -sum + 1 : -sum + intensity;

        return kernel;
    }

    /// <summary>
    /// Creates a full (8-connected) sharpening kernel using distance weighting
    /// </summary>
    private static float[,] CreateFullKernel(int size, float intensity, bool normalize) {
        float[,] kernel = new float[size, size];
        int center = size / 2;

        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                if (x == center && y == center) {
                    kernel[y, x] = 0; // Will be calculated later
                }
                else {
                    // Use Euclidean distance for weighting
                    float distance = MathF.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    kernel[y, x] = -intensity / (distance * distance);
                }
            }
        }

        // Calculate center value
        float sum = 0;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (!(x == center && y == center))
                    sum += kernel[y, x];

        kernel[center, center] = normalize ? -sum + 1 : -sum + intensity * 2;

        return kernel;
    }


    /// <summary>
    /// Creates a kernel using Chebyshev polynomials for smooth falloff
    /// </summary>
    public static float[,] CreateChebyshevKernel(int size, int order = 2, float intensity = 1.0f) {
        if (size % 2 == 0 || size < 3)
            throw new ArgumentException("Size must be an odd number and >= 3.");

        float[,] kernel = new float[size, size];
        int center = size / 2;
        float maxDistance = MathF.Sqrt(2 * center * center);

        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                if (x == center && y == center) {
                    kernel[y, x] = 0; // Will be set later
                }
                else {
                    float dx = (x - center) / (float)center;
                    float dy = (y - center) / (float)center;
                    float normalizedDistance = MathF.Sqrt(dx * dx + dy * dy);

                    // Chebyshev polynomial of the first kind
                    float chebyshevValue = ChebyshevPolynomial(normalizedDistance, order);
                    kernel[y, x] = -intensity * chebyshevValue / (normalizedDistance + 0.1f);
                }
            }
        }

        // Set center to maintain unit sum
        float sum = 0;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (!(x == center && y == center))
                    sum += kernel[y, x];

        kernel[center, center] = -sum + 1;

        return kernel;
    }

    /// <summary>
    /// Calculates Chebyshev polynomial of the first kind
    /// </summary>
    private static float ChebyshevPolynomial(float x, int order) {
        if (Math.Abs(x) > 1) x = Math.Sign(x); // Clamp to [-1, 1]

        switch (order) {
            case 0: return 1;
            case 1: return x;
            case 2: return 2 * x * x - 1;
            case 3: return 4 * x * x * x - 3 * x;
            case 4: return 8 * x * x * x * x - 8 * x * x + 1;
            default:
                // Use recurrence relation: T_n(x) = 2x*T_{n-1}(x) - T_{n-2}(x)
                float t0 = 1, t1 = x;
                for (int i = 2; i <= order; i++) {
                    float t2 = 2 * x * t1 - t0;
                    t0 = t1;
                    t1 = t2;
                }
                return t1;
        }
    }

}