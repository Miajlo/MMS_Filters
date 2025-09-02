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
}
