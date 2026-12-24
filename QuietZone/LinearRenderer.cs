using SkiaSharp;
using System;
using System.IO;
using System.Linq;
using System.Net;

namespace QuietZone
{
    internal static class LinearRenderer
    {
        internal const int MaximumPixelWidth = 12000; // 20" at maximum DPI of 600

        /// <summary>
        /// Holds the x & y position of the ImageElement.
        /// </summary>
        internal class Position
        {
            internal int XPosition { get; set; }
            internal int YPosition { get; set; }

            internal Position(int xPosition = 0, int yPosition = 0)
            {
                XPosition = xPosition;
                YPosition = yPosition;
            }
        }

        /// <summary>
        /// Holds the width and height of the ImageElement.
        /// </summary>
        internal class Size
        {
            internal int Width { get; set; }
            internal int Height { get; set; }

            internal Size(int width = 0, int height = 0)
            {
                Width = width;
                Height = height;
            }
        }

        /// <summary>
        /// Holds the element image, dimensions and position.
        /// </summary>
        internal class ImageElement
        {
            internal SKBitmap Image { get; set; }
            internal Position Position { get; set; }
            internal Size Size { get; set; }

            internal ImageElement()
            {
                Image = new SKBitmap(1, 1);
                Position = new Position();
                Size = new Size();
            }

            internal ImageElement(SKBitmap image)
            {
                Image = image;
                Position = new Position();
                Size = new Size(image.Width, image.Height);
            }

            internal void UpdateImage(SKBitmap image)
            {
                Image = image;
                Size.Width = image.Width;
                Size.Height = image.Height;
            }
        }

        private static void Draw(ref MemoryStream memoryStream, LinearEncoder linearEncoder)
        {
            linearEncoder.HumanReadableFontSizeChanged = false;
            ImageHelpers.CheckTransparency(linearEncoder.ImageCodec, linearEncoder.BarColor, linearEncoder.BackgroundColor);

            // Extra height, in pixels, of the bars that go further down than the others.
            int longBars = 0;

            // Set any necessary behavior dependent on symbology.
            switch (linearEncoder.Symbology)
            {
                case Symbology.Ean13:
                case Symbology.UpcA:
                case Symbology.Ean8:
                    linearEncoder.Quietzone = true;
                    linearEncoder.HumanReadableSymbolAligned = true;
                    longBars = 5 * linearEncoder.XDimension; // GS1 General Specifications 5.2.3.2
                    break;
            }

            int quietzone = 0;
            if (linearEncoder.Quietzone)
            {
                // GS1 asks for 11 modules on the left of EAN-13, and 10 or less for the others.
                int modules = linearEncoder.Symbology == Symbology.Ean13 ? 11 : 10;
                quietzone = Math.Max(2 * modules * linearEncoder.XDimension, linearEncoder.Dpi / 4) / 2;
            }

            // Create each of the image elements.
            ImageElement encodingTextImage = GetEncodingImage(linearEncoder, quietzone);
            ImageElement barcodeImage = GetBarcodeImage(linearEncoder, quietzone, longBars);

            linearEncoder.BarcodeWidth = barcodeImage.Size.Width;

            ImageElement humanReadableImage = linearEncoder.HumanReadableSymbolAligned ? GetHumanReadableImageSymbolAligned(linearEncoder, quietzone) : GetHumanReadableImageCentered(linearEncoder, quietzone);

            // Adjust each element position, dependent on label text visibility and position.
            switch (linearEncoder.HumanReadablePosition)
            {
                case HumanReadablePosition.Above:     //Label above the barcode
                    barcodeImage.Position.YPosition += humanReadableImage.Size.Height;
                    encodingTextImage.Position.YPosition += humanReadableImage.Size.Height + barcodeImage.Size.Height;
                    break;
                case HumanReadablePosition.Embedded:     //Embedded the barcode
                    barcodeImage.Position.YPosition += encodingTextImage.Size.Height;
                    humanReadableImage.Position.YPosition += encodingTextImage.Size.Height + barcodeImage.Size.Height;
                    // Between the long bars, below the others. Without long bars, over the bottom of the bars.
                    humanReadableImage.Position.YPosition -= longBars > 0 ? longBars : humanReadableImage.Size.Height / 2;
                    break;
                default:    //Label below the barcode
                    barcodeImage.Position.YPosition += encodingTextImage.Size.Height;
                    humanReadableImage.Position.YPosition += encodingTextImage.Size.Height + barcodeImage.Size.Height;
                    break;
            }

            // The image ends where the lowest element ends.
            int imageHeight = Math.Max(encodingTextImage.Position.YPosition + encodingTextImage.Size.Height,
                Math.Max(barcodeImage.Position.YPosition + barcodeImage.Size.Height, humanReadableImage.Position.YPosition + humanReadableImage.Size.Height));

            // Set the required image width by taking the greater of the barcode width and value label text width (if used).
            int imageWidth = Math.Max(barcodeImage.Size.Width + (quietzone * 2), humanReadableImage.Size.Width);

            // Create the combined image.
            SKBitmap combinedImage = new SKBitmap(imageWidth, imageHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
            using (SKCanvas combinedGraphics = new SKCanvas(combinedImage))
            {
                // Add each element to the combined image. The elements have no background of their own.
                combinedGraphics.Clear(linearEncoder.BackgroundColor);
                combinedGraphics.DrawBitmap(barcodeImage.Image, barcodeImage.Position.XPosition, barcodeImage.Position.YPosition);
                combinedGraphics.DrawBitmap(encodingTextImage.Image, encodingTextImage.Position.XPosition, encodingTextImage.Position.YPosition);
                if (linearEncoder.HumanReadablePosition == HumanReadablePosition.Embedded && longBars == 0)
                {
                    // The label is over the bars: clear them behind it. The first row and column of the centred label are always empty.
                    int margin = linearEncoder.HumanReadableSymbolAligned ? 0 : 1;
                    using (var paint = new SKPaint { Color = linearEncoder.BackgroundColor, BlendMode = SKBlendMode.Src })
                    {
                        combinedGraphics.DrawRect(humanReadableImage.Position.XPosition + margin, humanReadableImage.Position.YPosition + margin,
                            humanReadableImage.Size.Width - margin, humanReadableImage.Size.Height - margin, paint);
                    }
                }
                combinedGraphics.DrawBitmap(humanReadableImage.Image, humanReadableImage.Position.XPosition, humanReadableImage.Position.YPosition);

                // Save the image to the memory stream.
                // Convert QuietZone.ImageFormat to SKEncodedImageFormat for SkiaSharp
                SKEncodedImageFormat skFormat = ImageHelpers.ToSkiaImageFormat(linearEncoder.ImageCodec);
                using (var rotatedImage = Rotate(combinedImage, (int)linearEncoder.Rotation))
                using (var image = SKImage.FromBitmap(rotatedImage ?? combinedImage))
                using (var data = image.Encode(skFormat, 100))
                {
                    var rawBytes = data.ToArray();
                    var withDpi = ImageDpiInjector.InjectDpi(rawBytes, linearEncoder.Dpi, linearEncoder.ImageCodec);
                    memoryStream.Write(withDpi, 0, withDpi.Length);
                    memoryStream.Position = 0;
                }

                // Dispose of the objects we won't need any more.
                barcodeImage.Image.Dispose();
                humanReadableImage.Image.Dispose();
                encodingTextImage.Image.Dispose();
                combinedGraphics.Dispose();
                combinedImage.Dispose();
            }
            linearEncoder.ResetPropertyChanged();
        }

        internal static MemoryStream DrawImageMemoryStream(LinearEncoder linearEncoder)
        {
            MemoryStream memoryStream = new MemoryStream();
            Draw(ref memoryStream, linearEncoder);
            return memoryStream;
        }

        /// <summary>
        /// Rotates the image clockwise by 90, 180 or 270 degrees.
        /// </summary>
        /// <returns>A new rotated bitmap, or null when degrees is 0.</returns>
        internal static SKBitmap Rotate(SKBitmap source, int degrees)
        {
            if (degrees == 0)
            {
                return null;
            }

            bool swap = degrees != 180;
            SKBitmap rotated = new SKBitmap(swap ? source.Height : source.Width, swap ? source.Width : source.Height, source.ColorType, source.AlphaType);
            using (SKCanvas canvas = new SKCanvas(rotated))
            {
                // Rotating about both centres maps pixel corners onto pixel corners, so bars stay sharp.
                canvas.Clear(SKColors.Transparent);
                canvas.Translate(rotated.Width / 2f, rotated.Height / 2f);
                canvas.RotateDegrees(degrees);
                canvas.Translate(-source.Width / 2f, -source.Height / 2f);
                canvas.DrawBitmap(source, 0, 0);
            }
            return rotated;
        }

        private static float ToPixels(float points, int dpi) => points * dpi / 72f;

        /// <summary>
        /// Font size in pixels for the label: the size that the caller set, or the largest one that fits the width.
        /// </summary>
        private static float GetHumanReadableFontSize(LinearEncoder linearEncoder, string text, int width)
        {
            float requested = ToPixels(linearEncoder.HumanReadableFontSize, linearEncoder.Dpi);
            float fitted = ImageHelpers.GetSizedFontForWidth(text, width, linearEncoder.Dpi, linearEncoder.HumanReadableFont, requested);
            linearEncoder.HumanReadableFontSizeChanged = fitted < (int)requested; // fitted sizes are whole pixels
            return fitted;
        }

        /// <summary>
        /// Creates the label value image element.
        /// </summary>
        /// <param name="linearEncoder"></param>
        /// <param name="quietzone"></param>
        /// <returns>The generated label value image inside an ImageElement object.</returns>
        internal static ImageElement GetHumanReadableImageCentered(LinearEncoder linearEncoder, int quietzone)
        {
            // Create an empty ImageElement
            ImageElement humanReadableElement = new ImageElement();

            // If the human readable position is set to hidden, return the empty ImageElement
            if (linearEncoder.HumanReadablePosition == HumanReadablePosition.Hidden)
            {
                return humanReadableElement;
            }

            // If the human readable is set to a visible position, but has no value, take the barcode value
            string text = linearEncoder.HumanReadableValue;
            if (string.IsNullOrWhiteSpace(text))
            {
                text = linearEncoder.Gs1HumanReadable ?? linearEncoder.EncodedValue;
            }

            // Calculate the barcode image width from the minimum width multiplied by the x-dimension
            int barcodeWidth = linearEncoder.LinearEncoding.MinimumWidth * linearEncoder.XDimension;

            // Adjust the human readable font size so that the value does not exceed the width of the barcode image
            float humanReadableFontSize = GetHumanReadableFontSize(linearEncoder, text, barcodeWidth);

            // Measure the value label text size, based on the font provided
            SKSize labelTextSize = ImageHelpers.GetStringElementSize(text, linearEncoder.HumanReadableFont, humanReadableFontSize, linearEncoder.Dpi);

            // Create a new bitmap image for the label value text based on the calculated dimensions
            humanReadableElement.UpdateImage(
                new SKBitmap((int)Math.Ceiling(labelTextSize.Width), (int)Math.Ceiling(labelTextSize.Height), SKColorType.Bgra8888, SKAlphaType.Premul)
            );

            // Create a new graphics to draw on the barcode image
            using (SKCanvas labelValueGraphics = new SKCanvas(humanReadableElement.Image))
            {
                labelValueGraphics.Clear(SKColors.Transparent);

                using (SKFont font = new SKFont(linearEncoder.HumanReadableFont, humanReadableFontSize))
                {
                    using (SKPaint paint = new SKPaint { Color = linearEncoder.BarColor, IsAntialias = true })
                    {
                        labelValueGraphics.DrawText(text, 1, 1 + font.Size, font, paint);
                    }
                }

                labelValueGraphics.Flush();
            }
            humanReadableElement.Position.XPosition = quietzone + (barcodeWidth - (int)labelTextSize.Width) / 2;

            return humanReadableElement;
        }

        /// <summary>
        /// Creates the label value image element.
        /// </summary>
        /// <param name="linearEncoder"></param>
        /// <param name="quietzone"></param>
        /// <returns>The generated label value image inside an ImageElement object.</returns>
        internal static ImageElement GetHumanReadableImageSymbolAligned(LinearEncoder linearEncoder, int quietzone)
        {
            // Create an empty ImageElement
            ImageElement humanReadableElement = new ImageElement();

            // If the human readable position is set to hidden, return the empty ImageElement
            if (linearEncoder.HumanReadablePosition == HumanReadablePosition.Hidden)
            {
                return humanReadableElement;
            }

            // The label font must fit the widest symbol. GS1 General Specifications 5.2.5: the first and last digits of UPC-A are smaller,
            // so the others use the full 7 modules of a digit.
            bool isUpcA = linearEncoder.Symbology == Symbology.UpcA;
            float humanReadableFontSize = GetHumanReadableFontSize(linearEncoder, isUpcA ? "0" : "W", linearEncoder.LinearEncoding.GetWidestSymbol() * linearEncoder.XDimension);

            // Set the text size so that we can get the encoding element height later
            SKSize humanReadableSize = ImageHelpers.GetStringElementSize(
                "W",
                linearEncoder.HumanReadableFont,
                humanReadableFontSize,
                linearEncoder.Dpi
            );

            int prefixWidth = linearEncoder.LinearEncoding.HumanReadablePrefix?.Length * (int)humanReadableSize.Width ?? 0;
            int suffixWidth = linearEncoder.LinearEncoding.HumanReadableSuffix?.Length * (int)humanReadableSize.Width ?? 0;
            if (isUpcA)
            {
                prefixWidth = quietzone;
                suffixWidth = quietzone;
            }

            // Set the encoding image width from the minimum width multiplied by the x-dimension
            int humanReadableImageWidth = linearEncoder.LinearEncoding.MinimumWidth * linearEncoder.XDimension + prefixWidth + suffixWidth;

            //Create a new bitmap image for the encoding text based on the calculated dimensions
            humanReadableElement.UpdateImage(
                new SKBitmap(humanReadableImageWidth, (int)Math.Ceiling(humanReadableSize.Height), SKColorType.Bgra8888, SKAlphaType.Premul)
            );

            using (SKCanvas humanReadableGraphics = new SKCanvas(humanReadableElement.Image))
            {

                humanReadableGraphics.Clear(SKColors.Transparent);

                int xPosition = 0;
                int yPosition = 0;

                using (var font = new SKFont(linearEncoder.HumanReadableFont, humanReadableFontSize))
                using (var smallFont = new SKFont(linearEncoder.HumanReadableFont, humanReadableFontSize * 4 / 7)) // 4 modules, when the others have 7
                {
                    using (var paint = new SKPaint { Color = linearEncoder.BarColor, IsAntialias = true })
                    {

                        // Add any human readable prefix
                        if (!string.IsNullOrEmpty(linearEncoder.LinearEncoding.HumanReadablePrefix))
                        {
                            string prefix = linearEncoder.LinearEncoding.HumanReadablePrefix;
                            float prefixX = xPosition + prefixWidth / 2f;
                            float prefixY = yPosition + font.Size;
                            if (isUpcA)
                                humanReadableGraphics.DrawText(prefix, prefixWidth - 5 * linearEncoder.XDimension, prefixY, SKTextAlign.Right, smallFont, paint);
                            else
                                humanReadableGraphics.DrawText(prefix, prefixX, prefixY, SKTextAlign.Center, font, paint);
                            xPosition += prefixWidth;
                        }

                        // Draw each symbol
                        for (int symbol = 0; symbol <= linearEncoder.LinearEncoding.Symbols.Count - 1; symbol++)
                        {
                            string humanReadableCharacter = linearEncoder.LinearEncoding.Symbols[symbol].Character;
                            int symbolWidth = linearEncoder.LinearEncoding.Symbols[symbol].Width;

                            if (linearEncoder.LinearEncoding.Symbols[symbol].CharacterType == 0)
                            {
                                float charX = xPosition + symbolWidth * linearEncoder.XDimension / 2f;
                                float charY = yPosition + font.Size;
                                humanReadableGraphics.DrawText(humanReadableCharacter, charX, charY, SKTextAlign.Center, font, paint);
                            }

                            xPosition += symbolWidth * linearEncoder.XDimension;
                        }

                        // Add any human readable suffix
                        if (!string.IsNullOrEmpty(linearEncoder.LinearEncoding.HumanReadableSuffix))
                        {
                            string suffix = linearEncoder.LinearEncoding.HumanReadableSuffix;
                            float suffixX = xPosition + suffixWidth / 2f;
                            float suffixY = yPosition + font.Size;
                            if (isUpcA)
                                humanReadableGraphics.DrawText(suffix, xPosition + 5 * linearEncoder.XDimension, suffixY, SKTextAlign.Left, smallFont, paint);
                            else
                                humanReadableGraphics.DrawText(suffix, suffixX, suffixY, SKTextAlign.Center, font, paint);
                        }
                    }
                }
            }

            humanReadableElement.Position.XPosition = quietzone - prefixWidth;

            return humanReadableElement;
        }

        /// <summary>
        /// Creates the barcode image element.
        /// </summary>
        /// <param name="linearEncoder"></param>
        /// <param name="quietzone"></param>
        /// <param name="longBars">Extra height, in pixels, of the guard bars, and of the first and last digits of UPC-A; 0 for none.</param>
        /// <returns>The generated barcode image inside an ImageElement object.</returns>
        internal static ImageElement GetBarcodeImage(LinearEncoder linearEncoder, int quietzone, int longBars)
        {
            // Set the encoding image width from the minimum width multiplied by the x-dimension
            int barcodeImageWidth = linearEncoder.LinearEncoding.MinimumWidth * linearEncoder.XDimension;

            // Cria o bitmap SkiaSharp para o código de barras
            ImageElement barcodeElement = new ImageElement(
                new SKBitmap(barcodeImageWidth, linearEncoder.BarcodeHeight + longBars, SKColorType.Bgra8888, SKAlphaType.Premul)
            );

            using (var barcodeGraphics = new SKCanvas(barcodeElement.Image))
            {

                int xPosition = 0;
                int yPosition = 0;

                barcodeGraphics.Clear(SKColors.Transparent);

                // Percorre cada símbolo codificado e desenha barras e espaços
                for (int symbol = 0; symbol <= linearEncoder.LinearEncoding.Symbols.Count - 1; symbol++)
                {
                    LinearPattern symbolPattern = linearEncoder.LinearEncoding.Symbols[symbol].Pattern;
                    // The symbols without a digit below them are the ones with long bars.
                    int barHeight = linearEncoder.BarcodeHeight + (linearEncoder.LinearEncoding.Symbols[symbol].CharacterType != 0 ? longBars : 0);

                    for (int module = 0; module <= symbolPattern.Count - 1; module++)
                    {
                        switch (symbolPattern[module].ModuleType)
                        {
                            case ModuleType.Bar: // Bar
                                int barWidth = symbolPattern[module].Width * linearEncoder.XDimension;
                                using (var barPaint = new SKPaint { Color = linearEncoder.BarColor, Style = SKPaintStyle.Fill })
                                {
                                    barcodeGraphics.DrawRect(xPosition, yPosition, barWidth, barHeight, barPaint);
                                }
                                xPosition += barWidth;
                                break;
                            case ModuleType.Space: // Space
                                int spaceWidth = symbolPattern[module].Width * linearEncoder.XDimension;
                                xPosition += spaceWidth;
                                break;
                        }
                    }
                }
            }

            barcodeElement.Position.XPosition = quietzone;
            return barcodeElement;
        }

        /// <summary>
        /// Creates the encoding text image element.
        /// </summary>
        /// <param name="linearEncoder"></param>
        /// <param name="quietzone"></param>
        /// <returns>The generated encoding text image inside an ImageElement object.</returns>
        internal static ImageElement GetEncodingImage(LinearEncoder linearEncoder, int quietzone)
        {
            // Create an empty ImageElement
            ImageElement encodingTextElement = new ImageElement();

            // Return the empty ImageElement if encoding not visible
            if (linearEncoder.ShowEncoding == false)
            {
                return encodingTextElement;
            }

            // Setup the font for encoding com valor inicial "A" para calcular altura
            float encodingFontSize = ImageHelpers.GetSizedFontForWidth(
                1,
                linearEncoder.LinearEncoding.GetWidestSymbol() * linearEncoder.XDimension,
                linearEncoder.Dpi,
                linearEncoder.EncodingFontFamily,
                ToPixels(linearEncoder.EncodingFontSize, linearEncoder.Dpi)
            );

            // Medir altura do texto
            SKSize encodingTextSize = ImageHelpers.GetStringElementSize(
                "A",
                linearEncoder.EncodingFontFamily,
                encodingFontSize,
                linearEncoder.Dpi
            );

            // Largura da imagem de encoding
            int encodingImageWidth = linearEncoder.LinearEncoding.MinimumWidth * linearEncoder.XDimension;

            // Cria o bitmap SkiaSharp para o encoding
            encodingTextElement.UpdateImage(
                new SKBitmap(encodingImageWidth, (int)Math.Ceiling(encodingTextSize.Height), SKColorType.Bgra8888, SKAlphaType.Premul)
            );

            using (var encodingTextGraphics = new SKCanvas(encodingTextElement.Image))
            {

                encodingTextGraphics.Clear(SKColors.Transparent);

                int xPosition = 0;
                int yPosition = 0;

                using (var font = new SKFont(linearEncoder.EncodingFontFamily, encodingFontSize))
                {
                    using (var paint = new SKPaint { Color = linearEncoder.BarColor, IsAntialias = true })
                    {

                        for (int symbol = 0; symbol <= linearEncoder.LinearEncoding.Symbols.Count - 1; symbol++)
                        {
                            string encodeCharacter = linearEncoder.LinearEncoding.Symbols[symbol].Character;
                            int symbolWidth = linearEncoder.LinearEncoding.Symbols[symbol].Width;

                            // Ajusta fonte para o símbolo atual, se necessário
                            float symbolFontSize = ImageHelpers.GetSizedFontForWidth(
                                encodeCharacter.Length,
                                symbolWidth * linearEncoder.XDimension,
                                linearEncoder.Dpi,
                                linearEncoder.EncodingFontFamily,
                                ToPixels(linearEncoder.EncodingFontSize, linearEncoder.Dpi)
                            );
                            font.Size = symbolFontSize;

                            // Determina cor de fundo e texto
                            if (linearEncoder.LinearEncoding.Symbols[symbol].CharacterType == 1)
                            {
                                // The block has the colour of the bars, and the text is cut out of it, so the background shows through
                                using (var barPaint = new SKPaint { Color = linearEncoder.BarColor, Style = SKPaintStyle.Fill })
                                {
                                    encodingTextGraphics.DrawRect(xPosition, yPosition, symbolWidth * linearEncoder.XDimension, encodingTextElement.Image.Height, barPaint);
                                }
                                paint.Color = linearEncoder.BackgroundColor.WithAlpha(255); // opaque, to cut out completely; Skia draws light and dark text differently
                                paint.BlendMode = SKBlendMode.DstOut;
                            }
                            else
                            {
                                // Text and border with the colour of the bars
                                using (var borderPaint = new SKPaint { Color = linearEncoder.BarColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1 })
                                {
                                    encodingTextGraphics.DrawRect(
                                        xPosition,
                                        yPosition,
                                        (symbolWidth * linearEncoder.XDimension) - 1,
                                        encodingTextElement.Image.Height - 1,
                                        borderPaint
                                    );
                                }
                                paint.Color = linearEncoder.BarColor;
                                paint.BlendMode = SKBlendMode.SrcOver;
                            }

                            // Centraliza o texto no bloco
                            float charX = xPosition + symbolWidth * linearEncoder.XDimension / 2f;
                            float charY = yPosition + font.Size;

                            encodingTextGraphics.DrawText(encodeCharacter, charX, charY, SKTextAlign.Center, font, paint);

                            xPosition += symbolWidth * linearEncoder.XDimension;
                        }
                    }
                }
            }

            encodingTextElement.Position.XPosition = quietzone;

            return encodingTextElement;
        }

        /// <summary>
        /// Calculates the maximum x-dimension of a barcode for a given width.
        /// </summary>
        /// <param name="targetWidth">The target pixel width.</param>
        /// <param name="minimumWidth">The minimum barcode pixel width.</param>
        /// <returns>Maximum achievable x-dimension.</returns>
        internal static int GetXDimensionForTargetWidth(int targetWidth, int minimumWidth)
        {
            return Math.Max(1, targetWidth / minimumWidth);
        }

        /// <summary>
        /// Creates the final barcode image and writes it directly to the specified file path.
        /// This method handles DPI injection and file writing so that the final user does not need to use SkiaSharp directly.
        /// </summary>
        /// <param name="linearEncoder">The encoder containing the barcode details.</param>
        /// <param name="destinationPath">The destination file path where the image will be saved.</param>
        public static void WriteImageToFile(LinearEncoder linearEncoder, string destinationPath)
        {
            using (MemoryStream ms = DrawImageMemoryStream(linearEncoder))
            {
                System.IO.File.WriteAllBytes(destinationPath, ms.ToArray());
            }
        }

    }
}
