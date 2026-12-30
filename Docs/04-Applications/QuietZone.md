---
title: QuietZone library
type: application
status: current
updated: 2026-12-30
tags:
  - application
---

# QuietZone library

Folder `QuietZone/`; project [QuietZone.csproj](../../QuietZone/QuietZone.csproj). It references [QuietZone.BarcodeCore](../../QuietZone.BarcodeCore/QuietZone.BarcodeCore.csproj), a project without dependencies that has the GS1 types. Purpose and symbologies: [[00-Project/Overview]]. Flow: [[02-Architecture/System-Overview]]. Everything below is implemented behaviour read in the source; none of it is an approved requirement.

## Typical use (README)

[README](../../README.md) has the basic examples. GS1 barcodes and Digital Link: [[04-Applications/GS1-Guide]].

## Public API (taken from the definitions)

`LinearBarcode` ([LinearBarcode.cs](../../QuietZone/LinearBarcode.cs)):

- Constructors: `(string barcodeValue, string symbology)` and `(string barcodeValue, Symbology symbology)`; a null value throws `ArgumentNullException`, and an unknown symbology name throws `ArgumentException`.
- Properties: `ValueToEncode`, `Symbology`, `Image` (SKBitmap; a new one on every call, which the caller disposes), `Vectors` (LinearVectors), `MinimumPointWidth`, `ZplEncode`, `Encoder`, `Gs1Rules` (GS1-128 only).
- Static methods: `GetSymbologies()`, `GetHumanReadablePositions()`.
- Methods: `SaveImage(ImageFormat format)` and `SaveImage(string codec)` return the bytes of the image file, with the DPI; `SaveToFile(string destinationPath)` uses the format in `Encoder.ImageCodec`; `SaveImageToFile(string destinationPath, ImageFormat format)`. None of them changes `Encoder.ImageCodec`. `QrCodeBarcode` and `DataBarBarcode` have the same methods, and their own `ImageCodec`.
- Keep `Image` in a `using` variable while it is read. In a test on .NET Framework with the garbage collector always running, `barcode.Image.Pixels` gave 725 memory errors in 4809 reads, and none with `using`: SkiaSharp does not keep a temporary image alive.

`LinearEncoder` ([LinearEncoder.cs](../../QuietZone/LinearEncoder.cs)), reached through `LinearBarcode.Encoder`; public members:

- Read-mostly: `Symbology` (no setter since 2026-12-24), `EncodedValue`, `Description`, `BarcodeWidth`, `XDimensionChanged`, `BarcodeHeightChanged`, `DpiChanged`, `HumanReadableFontSizeChanged`, `HumanReadablePosition`, `HumanReadableFont`, `HumanReadableFontSize`, `EncodingFontFamily`, `EncodingFontSize`.
- Settings: `HumanReadableValue`, `HumanReadableSymbolAligned`, `BarcodeHeight`, `HeightRule`, `XDimension`, `WideBarRatio`, `Dpi`, `TargetWidth`, `ShowEncoding`, `Quietzone`, `BarColor`, `BackgroundColor`, `ImageCodec`, `CodecName`.
- `XDimension` and `BarcodeHeight` return the value used after an image is generated. The next image starts again from the value that was set.
- Methods: `SetHumanReadablePosition(HumanReadablePosition)`, `SetHumanReadablePosition(string)`, `SetHumanReadableFont(string fontFamily, float pointSize)`, `SetEncodingFontFamily(string fontFamily, float fontSize = 10)`. Sizes are in points; the text is drawn smaller when it does not fit.

`QrCodeBarcode` ([QrCodeBarcode.cs](../../QuietZone/QrCodeBarcode.cs)), `DataBarBarcode` ([DataBarBarcode.cs](../../QuietZone/DataBarBarcode.cs)) and, from `QuietZone.BarcodeCore`, `BarcodeReading`, `BarcodeType`, `Gs1ElementString`, `Gs1Ai`, `Gs1Amount`, `Gs1DateRange`, `Gs1DigitalLink`, `Gs1Validation`, `Gs1ValidationResult`, `Gs1Error` and `Gs1ErrorCode`: described in [[04-Applications/GS1-Guide]] and [[02-Architecture/GS1-Engine]].

Other public types: `LinearVectors` (`Data`, `Width`), `LinearModule` (`ModuleType`, `Width`), and the enums `Symbology`, `HumanReadablePosition` (`Hidden`, `Above`, `Below`, `Embedded`), `Code128Subset` (`A`, `B`, `C`, `Null`), `ModuleType` (`Bar`, `Space`), `BarcodeHeightRule` (`Default`, `None`, `Gs1`, `Gs1SmallItem`, `Gs1Minimum`; explained in the README) and `ImageFormat` (`Jpeg`, `Png`). `ImageDpiInjector` is internal since 2026-12-26.

## Values that cannot be encoded

- A character that the symbology cannot encode throws `ArgumentException`, with the character and its position, when the barcode is generated. Until 2026-12-24 it was replaced by a space or removed, which gave a barcode with another value.
- Code 39 without full ASCII has no lower case: the letters become upper case, in any culture.
- Interleaved 2 of 5, EAN and UPC ignore spaces and hyphens between the digits.
- Interleaved 2 of 5 has an even number of digits: when it is odd, with the check digit of `I2of5C` included, a zero is added in front.
- A value whose bars would be wider than 12000 pixels, with 1 pixel for the thinnest bar, throws `ArgumentException`.
- A QR Code or GS1 DataBar image wider or higher than 12000 pixels throws `InvalidOperationException`, with the largest `ModuleSize` for the value.
- GS1 DataBar: a GTIN type with other AIs throws `ArgumentException`, and so does a character that Expanded cannot encode, such as `#`. Data that does not fit throws `InvalidOperationException`.
- Text with half of a surrogate pair (half of a Unicode character) in a QR Code throws `ArgumentException`, in the image and in the ZPL.
- An empty or blank value, or null, throws `InvalidOperationException` in the image, the vectors, the ZPL and `MinimumPointWidth`.
- A value that does not fit in a QR Code throws `InvalidOperationException`, in the image and in the ZPL. The library uses one mode for the whole value; a printer that mixes modes could fit a little more.
- An undefined `Symbology`, such as `(Symbology)99`, or `QrErrorCorrection` throws `ArgumentOutOfRangeException`.

## Text of the label

- `HumanReadableValue` replaces the text of a centred label. Where each character is under its own bars (always in EAN and UPC, and in the others with `HumanReadableSymbolAligned`), it throws `InvalidOperationException` when the image is drawn with a visible label. Until 2026-12-24 it was ignored.
- A centred label has one blank pixel on each side, since 2026-12-30. Before, some letters and digits were cut on the right, because they are drawn a little outside their own width. Some symbols go further out, and can still lose a small part.

## Blank margin

- In the linear barcodes, `Encoder.Quietzone` is `false` by default. Decided by the user on 2026-12-30: the image does not always need the margin, because the place where the barcode goes can already have it. The program must guarantee it there, or set `Quietzone` to `true`.
- In `QrCodeBarcode`, `Quietzone` is `true` by default.
- EAN and UPC always have the margin. GS1 DataBar does not need one.

## Target width

- `TargetWidth` is the maximum width of the image, quiet zones included. The X-dimension becomes the largest one that fits. The minimum height is calculated after it, since 2026-12-26.
- It has priority over `XDimension` and over the minimum of 0.0075 inches for the DPI, so a small target can give bars that are too thin for a scanner. `XDimension` returns the value used.
- When the barcode does not fit with an X-dimension of 1, it throws `InvalidOperationException` with the width that it needs. The same when the text does not fit with 1 pixel of height.

## EAN and UPC values

- Give the number with or without the check digit. A wrong check digit throws `ArgumentException` when the barcode is generated.
- Extra zeros in front are removed (a GTIN-14 that holds an EAN-13), and a short value gets zeros in front. A number that does not fit throws `ArgumentException`.
- A full number that is one digit short looks like one without the check digit: `Ean13` with the 12 digits of a UPC-A adds another check digit. Give the 13 digits, with the zero in front.

## EAN and UPC images

- The guard bars (left, centre and right) are longer than the others by 5 times the X-dimension, as the GS1 General Specifications 26.0 ask (section 5.2.3.2). In UPC-A, the bars of the first and last digits are longer too. This is the same for every label position.
- `BarcodeHeight` is the height of the other bars, as in the standard. The image is higher than that, by the long bars and the text.
- With the label position `Embedded` (the default for EAN and UPC), the digits are between the long bars. With `Below`, they are under them.
- The first and last digits of UPC-A have 4/7 of the size of the others, so at most 4 modules, and are 5 modules away from the bars (section 5.2.5). The other digits of UPC-A can use the 7 modules of their bars, up to the font size that was set. In EAN-13 and EAN-8 the digits are smaller than that, because their size is calculated with a "W".

## GS1-128 limits

- **At most 48 characters in one barcode** (GS1 General Specifications 5.4.4.3). The digits of the AIs and each GS separator count; the parentheses, the start, the first FNC1, the check character and the stop do not. Example: `(01)09506000134352(10)ABC123` counts 24.
- Longer data throws `ArgumentException` when the barcode is generated, also with `Gs1Rules = Gs1Validation.Relaxed`. Split the data into two barcodes or use a GS1 QR Code, which does not have this limit.
- The same section limits the printed length to 165.10 mm, quiet zones included. The library does not check it.

## Known problems

Behaviour that [[07-Audits/Audit-Records/AUD-2026-001]] reports as wrong is recorded as findings ([[07-Audits/README]]), not as design. What is still open, from all the audits, is in [[07-Audits/Follow-Up/Open-Findings]].

## Output formats

PNG and JPEG, both with the DPI in the file. An unknown format name throws `ArgumentException`.

## Colours

- `BarColor` (bars and text) and `BackgroundColor` (quiet zones included) are `SKColor` values, in `LinearBarcode.Encoder`, `QrCodeBarcode` and `DataBarBarcode`. The defaults are black and white.
- `SKColors.Transparent` as the background gives a transparent PNG. Saving a JPEG with a transparent colour throws `InvalidOperationException`, because the format has no transparency.
- The colours are not used in ZPL: the printer draws the barcode.
- The library does not check if a scanner can read the colours. Many scanners use red light and see red, orange and yellow as white. Light bars on a dark background are not read by many scanners.
