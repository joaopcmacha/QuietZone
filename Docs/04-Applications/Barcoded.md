---
title: Barcoded library
type: application
status: current
updated: 2026-12-23
tags:
  - application
---

# Barcoded library

Folder `Barcoded/`; project [Barcoded.csproj](../../Barcoded/Barcoded.csproj). Purpose and symbologies: [[00-Project/Overview]]. Flow: [[02-Architecture/System-Overview]]. Everything below is implemented behaviour read in the source; none of it is an approved requirement.

## Typical use (README)

[README](../../README.md) shows `new LinearBarcode("SomeValue", Symbology.Code128BAC)` with `Encoder.Dpi` and `Encoder.BarcodeHeight`, and lists human-readable text, X dimension, target width, showing the encoding characters, ZPL string output, quiet zone and saving to a file as features.

## Public API (taken from the definitions)

`LinearBarcode` ([LinearBarcode.cs](../../Barcoded/LinearBarcode.cs)), derives from `ImageWriter`:

- Constructors: `(string barcodeValue, string symbology)` and `(string barcodeValue, Symbology symbology)`; a null value throws `ArgumentNullException`.
- Properties: `ValueToEncode`, `Symbology`, `Image` (SKBitmap), `Vectors` (LinearVectors), `MinimumPointWidth`, `ZplEncode`, `Encoder`, `Gs1Rules` (GS1-128 only).
- Static methods: `GetSymbologies()`, `GetHumanReadablePositions()`, `ToBitmap(SKImage)`.
- Method: `SaveImage(string codec)` returns the image bytes.
- From `ImageWriter` ([ImageWriter.cs](../../Barcoded/ImageWriter.cs)): `SaveToFile(string destinationPath)` and `SaveImageToFile(string destinationPath, ImageFormat format)`.

`LinearEncoder` ([LinearEncoder.cs](../../Barcoded/LinearEncoder.cs)), reached through `LinearBarcode.Encoder`; public members:

- Read-mostly: `EncodedValue`, `Description`, `PropertyChanged`, `BarcodeWidth`, `XDimensionChanged`, `BarcodeHeightChanged`, `DpiChanged`, `HumanReadableFontSizeChanged`, `HumanReadablePosition`, `HumanReadableFont`, `HumanReadableFontSize`, `EncodingFontFamily`, `EncodingFontSize`.
- Settings: `Symbology`, `HumanReadableValue`, `HumanReadableSymbolAligned`, `BarcodeHeight`, `XDimension`, `WideBarRatio`, `Dpi`, `TargetWidth`, `ShowEncoding`, `Quietzone`, `ImageCodec`, `CodecName`.
- Methods: `SetHumanReadablePosition(string)`, `SetHumanReadableFont(string fontFamily, float pointSize)`, `SetEncodingFontFamily(string fontFamily, float fontSize = 10)`.

Other public types: `LinearVectors` (`Data`, `Width`), `LinearEncoding` (`Symbols`, `HumanReadablePrefix`, `HumanReadableSuffix`, `MinimumWidth`, `Clear()`, `GetWidestSymbol()`), `ImageDpiInjector` (static `InjectDpi`, `InjectPhysChunk`), the encoders and validators, and the enums `Symbology`, `HumanReadablePosition` (`Hidden`, `Above`, `Below`, `Embedded`), `Code128Subset` (`A`, `B`, `C`, `Null`), `ModuleType` (`Bar`, `Space`) and `ImageFormat` (`Bmp`, `Jpeg`, `Png`). The members of `LinearSymbol`, `LinearModule` and `LinearPattern` were not listed (partial list).

## GS1-128 limits

- **At most 48 characters in one barcode** (GS1 General Specifications 5.4.4.3). The digits of the AIs and each GS separator count; the parentheses, the start, the first FNC1, the check character and the stop do not. Example: `(01)09506000134352(10)ABC123` counts 24.
- Longer data throws `ArgumentException` when the barcode is generated, also with `Gs1Rules = Gs1Validation.Relaxed`. Split the data into two barcodes or use a GS1 QR Code, which does not have this limit.
- The same section limits the printed length to 165.10 mm, quiet zones included. The library does not check it.

## Known problems

Behaviour that [[07-Audits/Audit-Records/AUD-2026-001]] reports as wrong is recorded as findings ([[07-Audits/README]]), not as design. Examples that affect the API: unknown symbology names fall back to Code 128 ([[07-Audits/Findings/FIND-006]]), `ImageFormat.Bmp` is declared although the report says saving it throws ([[07-Audits/Findings/FIND-008]]).

## Output formats

`ImageFormat` declares `Bmp`, `Jpeg` and `Png`; `ImageDpiInjector.InjectDpi` takes the format as a parameter. Which of them work is not verified here beyond what the findings state.
