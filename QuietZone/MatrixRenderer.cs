using SkiaSharp;
using System;

namespace QuietZone
{
    /// <summary>Draws the barcodes that are a grid of modules: QR Code and GS1 DataBar.</summary>
    internal static class MatrixRenderer
    {
        /// <param name="modules">[row, column], true for dark.</param>
        /// <param name="moduleSize">Pixels per module.</param>
        /// <param name="quietZone">Blank modules on each side.</param>
        /// <param name="barColor">Colour of the dark modules.</param>
        /// <param name="backgroundColor">Colour of the rest.</param>
        /// <param name="rotation">Clockwise rotation.</param>
        public static SKBitmap Draw(bool[,] modules, int moduleSize, int quietZone, SKColor barColor, SKColor backgroundColor, Rotation rotation)
        {
            int rows = modules.GetLength(0), columns = modules.GetLength(1);
            int largest = LinearRenderer.MaximumPixelWidth / (Math.Max(rows, columns) + 2 * quietZone);
            if (moduleSize > largest)
                throw new Message("ModuleSizeTooLarge", LinearRenderer.MaximumPixelWidth, largest).InvalidOperation();

            var bitmap = new SKBitmap((columns + 2 * quietZone) * moduleSize, (rows + 2 * quietZone) * moduleSize, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bitmap))
            using (var paint = new SKPaint { Color = barColor, IsAntialias = false })
            {
                canvas.Clear(backgroundColor);
                for (int y = 0; y < rows; y++)
                    for (int x = 0; x < columns; x++)
                        if (modules[y, x])
                            canvas.DrawRect((x + quietZone) * moduleSize, (y + quietZone) * moduleSize, moduleSize, moduleSize, paint);
            }

            SKBitmap rotated = LinearRenderer.Rotate(bitmap, (int)rotation);
            if (rotated == null) return bitmap;
            bitmap.Dispose();
            return rotated;
        }
    }
}
