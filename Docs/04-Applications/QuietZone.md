---
title: QuietZone library
type: application
status: current
updated: 2026-12-24
tags:
  - application
---

# QuietZone library

Folder `QuietZone/`; project [QuietZone.csproj](../../QuietZone/QuietZone.csproj). It references [QuietZone.BarcodeCore](../../QuietZone.BarcodeCore/QuietZone.BarcodeCore.csproj), a project without dependencies that has the GS1 types. Purpose and symbologies: [[00-Project/Overview]]. Flow: [[02-Architecture/System-Overview]]. Everything below is implemented behaviour read in the source; none of it is an approved requirement.

## Typical use (README)

[README](../../README.md) has the basic examples. GS1 barcodes and Digital Link: [[04-Applications/GS1-Guide]].

## Public API (taken from the definitions)

`LinearBarcode` ([LinearBarcode.cs](../../QuietZone/LinearBarcode.cs)), derives from `ImageWriter`:

- Constructors: `(string barcodeValue, string symbology)` and `(string barcodeValue, Symbology symbology)`; a null value throws `ArgumentNullException`, and an unknown symbology name throws `ArgumentException`.
- Properties: `ValueToEncode`, `Symbology`, `Image` (SKBitmap), `Vectors` (LinearVectors), `MinimumPointWidth`, `ZplEncode`, `Encoder`, `Gs1Rules` (GS1-128 only).
- Static methods: `GetSymbologies()`, `GetHumanReadablePositions()`, `ToBitmap(SKImage)`.
- Method: `SaveImage(string codec)` returns the image bytes.
- From `ImageWriter` ([ImageWriter.cs](../../QuietZone/ImageWriter.cs)): `SaveToFile(string destinationPath)` and `SaveImageToFile(string destinationPath, ImageFormat format)`.

`LinearEncoder` ([LinearEncoder.cs](../../QuietZone/LinearEncoder.cs)), reached through `LinearBarcode.Encoder`; public members:

- Read-mostly: `EncodedValue`, `Description`, `PropertyChanged`, `BarcodeWidth`, `XDimensionChanged`, `BarcodeHeightChanged`, `DpiChanged`, `HumanReadableFontSizeChanged`, `HumanReadablePosition`, `HumanReadableFont`, `HumanReadableFontSize`, `EncodingFontFamily`, `EncodingFontSize`.
- Settings: `Symbology`, `HumanReadableValue`, `HumanReadableSymbolAligned`, `BarcodeHeight`, `XDimension`, `WideBarRatio`, `Dpi`, `TargetWidth`, `ShowEncoding`, `Quietzone`, `BarColor`, `BackgroundColor`, `ImageCodec`, `CodecName`.
- `XDimension` and `BarcodeHeight` return the value used after an image is generated. The next image starts again from the value that was set.
- Methods: `SetHumanReadablePosition(HumanReadablePosition)`, `SetHumanReadablePosition(string)`, `SetHumanReadableFont(string fontFamily, float pointSize)`, `SetEncodingFontFamily(string fontFamily, float fontSize = 10)`. Sizes are in points; the text is drawn smaller when it does not fit.

`QrCodeBarcode` ([QrCodeBarcode.cs](../../QuietZone/QrCodeBarcode.cs)) and, from `QuietZone.BarcodeCore`, `BarcodeReading`, `BarcodeType`, `Gs1ElementString`, `Gs1Ai`, `Gs1Amount`, `Gs1DateRange`, `Gs1DigitalLink`, `Gs1Validation`, `Gs1ValidationResult`, `Gs1Error` and `Gs1ErrorCode`: described in [[04-Applications/GS1-Guide]] and [[02-Architecture/GS1-Engine]].

Other public types: `LinearVectors` (`Data`, `Width`), `LinearEncoding` (`Symbols`, `HumanReadablePrefix`, `HumanReadableSuffix`, `MinimumWidth`, `Clear()`, `GetWidestSymbol()`), `ImageDpiInjector` (static `InjectDpi`, `InjectPhysChunk`), the encoders and validators, and the enums `Symbology`, `HumanReadablePosition` (`Hidden`, `Above`, `Below`, `Embedded`), `Code128Subset` (`A`, `B`, `C`, `Null`), `ModuleType` (`Bar`, `Space`) and `ImageFormat` (`Jpeg`, `Png`). The members of `LinearSymbol`, `LinearModule` and `LinearPattern` were not listed (partial list).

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

Behaviour that [[07-Audits/Audit-Records/AUD-2026-001]] reports as wrong is recorded as findings ([[07-Audits/README]]), not as design. The findings that are still open do not change the content of a barcode: tests, memory and speed, and unused code.

## Output formats

PNG and JPEG, both with the DPI in the file. An unknown format name throws `ArgumentException`.

## Colours

- `BarColor` (bars and text) and `BackgroundColor` (quiet zones included) are `SKColor` values, in `LinearBarcode.Encoder` and in `QrCodeBarcode`. The defaults are black and white.
- `SKColors.Transparent` as the background gives a transparent PNG. Saving a JPEG with a transparent colour throws `InvalidOperationException`, because the format has no transparency.
- The colours are not used in ZPL: the printer draws the barcode.
- The library does not check if a scanner can read the colours. Many scanners use red light and see red, orange and yellow as white. Light bars on a dark background are not read by many scanners.
