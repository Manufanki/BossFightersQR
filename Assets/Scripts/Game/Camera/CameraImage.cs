using System;
using UnityEngine;

// Prepares raw camera pixels for decoding.
public static class CameraImage
{
    // Samples the centre square (or the given share of it) of a Unity camera image into target, upright and with rows
    // from top to bottom. clockwiseRotation is the rotation that makes the image upright;
    // Unity's rows run from bottom to top unless verticallyMirrored is set.
    public static void CopyCentreSquare(Color32[] source, int width, int height, int clockwiseRotation,
        bool verticallyMirrored, Color32[] target, int size, float section = 1f)
    {
        int side = Mathf.RoundToInt(Math.Min(width, height) * section);
        int left = (width - side) / 2;
        int top = (height - side) / 2;
        int turns = ((clockwiseRotation / 90) % 4 + 4) % 4;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Find the pixel of the unrotated image that ends up at (x, y).
                int column, row;
                switch (turns)
                {
                    case 1: column = y; row = size - 1 - x; break;
                    case 2: column = size - 1 - x; row = size - 1 - y; break;
                    case 3: column = size - 1 - y; row = x; break;
                    default: column = x; row = y; break;
                }

                int sourceColumn = left + column * side / size;
                int sourceRow = top + row * side / size;
                if (!verticallyMirrored)
                    sourceRow = height - 1 - sourceRow;
                target[y * size + x] = source[sourceRow * width + sourceColumn];
            }
        }
    }
}
