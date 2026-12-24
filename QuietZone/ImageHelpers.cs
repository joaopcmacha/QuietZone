using SkiaSharp;
using System;

namespace QuietZone
{
    internal static class ImageHelpers
    {
        /// <summary>
        /// Gets the largest whole font size, in pixels and at least 1, for which the text fits the width.
        /// </summary>
        internal static float GetSizedFontForWidth(string text, int width, SKTypeface typeface, float maxFontSize)
        {
            float fontSize = Math.Max(1, (float)Math.Floor(maxFontSize));
            using (SKFont font = new SKFont(typeface, fontSize))
            {
                float textWidth = font.MeasureText(text);
                if (textWidth < width) return fontSize;

                // The width is almost proportional to the size, so few steps are left after this.
                fontSize = Math.Max(1, (float)Math.Ceiling(fontSize * width / textWidth));
                for (; fontSize > 1; fontSize--)
                {
                    font.Size = fontSize;
                    if (font.MeasureText(text) < width) break;
                }
                return fontSize;
            }
        }

        /// <summary>Height above the baseline, in whole pixels, for any character of the font.</summary>
        internal static int GetBaseline(SKFont font) => (int)Math.Ceiling(-font.Metrics.Ascent);

        /// <summary>
        /// Returns the size of an image that holds the text, drawn at <see cref="GetBaseline"/>.
        /// </summary>
        internal static SKSizeI GetTextSize(string text, SKTypeface typeface, float fontSize)
        {
            using (SKFont font = new SKFont(typeface, fontSize))
            {
                return new SKSizeI((int)Math.Ceiling(font.MeasureText(text)), GetBaseline(font) + (int)Math.Ceiling(font.Metrics.Descent));
            }
        }

        /// <summary>
        /// Returns the image codec for the given codec name.
        /// </summary>
        /// <param name="codecName">Codec name.</param>
        /// <returns>Image codec.</returns>
        /// <exception cref="ArgumentException">Unknown name.</exception>
        internal static ImageFormat FindCodecInfo(string codecName)
        {
            return string.Equals(codecName, "JPG", StringComparison.OrdinalIgnoreCase) ? ImageFormat.Jpeg : LinearHelpers.ParseName<ImageFormat>(codecName);
        }

        /// <summary>The file bytes of the image, with the DPI.</summary>
        /// <exception cref="InvalidOperationException">JPEG with a transparent colour, which would be saved as black.</exception>
        internal static byte[] Encode(SKBitmap bitmap, ImageFormat format, int dpi, SKColor barColor, SKColor backgroundColor)
        {
            if (format == ImageFormat.Jpeg && (barColor.Alpha < 255 || backgroundColor.Alpha < 255))
                throw new InvalidOperationException("JPEG has no transparency. Use PNG, or a BarColor and a BackgroundColor without transparency.");

            using (SKImage image = SKImage.FromBitmap(bitmap))
            using (SKData data = image.Encode(ToSkiaImageFormat(format), 100))
            {
                return ImageDpiInjector.InjectDpi(data.ToArray(), dpi, format);
            }
        }

        /// <summary>
        /// Converts QuietZone.ImageFormat to SkiaSharp.SKEncodedImageFormat.
        /// </summary>
        /// <param name="format">The QuietZone.ImageFormat to convert.</param>
        /// <returns>The corresponding SkiaSharp.SKEncodedImageFormat.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the format is not supported.</exception>
        internal static SKEncodedImageFormat ToSkiaImageFormat(ImageFormat format)
        {
            SKEncodedImageFormat skFormat;
            switch (format)
            {
                case ImageFormat.Jpeg:
                    skFormat = SKEncodedImageFormat.Jpeg;
                    break;
                case ImageFormat.Png:
                    skFormat = SKEncodedImageFormat.Png;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(format), $"Unsupported image format: {format}");
            }
            return skFormat;
        }

    }
}
