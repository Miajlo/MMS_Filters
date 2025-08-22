using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ImageServiceLibrary.Utils; 
public static class ImageFilterUtils {
    public static int[,] CreateSharpenKernel(int size = 3, int middleFactor = 5) {
        if (size % 2 == 0 || size < 3)
            throw new ArgumentException("Size must be an odd number and >= 3.");

        int[,] kernel = new int[size, size];
        int center = size / 2;

        // Initialize all elements to -1
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                kernel[y, x] = -1;

        // Set center to middleFactor
        kernel[center, center] = middleFactor;

        // Set corners to 0 to mimic classic sharpen kernel style (optional)
        // For 3x3, the corners are zero in your example, but for bigger kernels,
        // you can decide if corners remain -1 or 0.
        // Here, let's set corners to 0 only for 3x3, otherwise keep as -1.

        for (int i = 1; i < size - 1; i++) {
            kernel[0, i] = 0;
            kernel[size - 1, i] = 0;
            kernel[i, 0] = 0;
            kernel[i, size - 1] = 0;
        }

        return kernel;
    }

    public static float[] GenerateGaussianKernel1D(int size, double sigma) {
        float[] kernel = new float[size];
        double sum = 0.0;
        int half = size / 2;
        double sigma2 = 2 * sigma * sigma;

        for (int i = -half; i <= half; i++) {
            double v = Math.Exp(-(i * i) / sigma2);
            kernel[i + half] = (float)v;
            sum += v;
        }

        // normalize
        for (int i = 0; i < size; i++)
            kernel[i] = (float)(kernel[i] / sum);

        return kernel;

    }

    public static int[] BoxesForGauss(double sigma, int n) {
        // from "Fast Box Blur" approximation
        double wIdeal = Math.Sqrt((12 * sigma * sigma / n) + 1);
        int wl = (int)Math.Floor(wIdeal);
        if (wl % 2 == 0) wl--;
        int wu = wl + 2;

        double mIdeal = (12 * sigma * sigma - n * wl * wl - 4 * n * wl - 3 * n) / (-4.0 * wl - 4.0);
        int m = (int)Math.Round(mIdeal);

        int[] sizes = new int[n];
        for (int i = 0; i < n; i++)
            sizes[i] = (i < m) ? wl : wu;
        return sizes;
    }
}
