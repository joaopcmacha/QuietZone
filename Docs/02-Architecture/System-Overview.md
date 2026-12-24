---
title: System overview
type: architecture
status: current
updated: 2026-12-24
tags:
  - architecture
---

# System overview

Two library projects:

```mermaid
flowchart BT
    B["QuietZone: images, vectors, ZPL"] -->|references| G["QuietZone.BarcodeCore: read, check and write GS1 data"]
    B --> S[SkiaSharp]
```

`QuietZone` references `QuietZone.BarcodeCore`, never the opposite. Both use the namespace `QuietZone`. No database, no network access and no hardware access are used by the code that was read; ZPL is only produced as text ([[02-Architecture/ZPL-Output]]).

## Generation flow (read in the source)

```mermaid
flowchart LR
    A[LinearBarcode] --> B[LinearEncoder subclass]
    B --> C[Validator Parse]
    C --> D[Encode: LinearEncoding]
    D --> E[LinearRenderer: SkiaSharp image]
    E --> F[SKBitmap + LinearVectors]
    B --> G[ZplEncode string]
```

1. The caller creates a `LinearBarcode` with a value and a symbology (`Symbology` enum, or a string name). The constructor picks the encoder: `Code128Encoder` for `Code128ABC`, `Code128BAC`, `Code128AB`, `Code128BA` and `GS1128`; `Code39Encoder` for the four Code 39 symbologies; `Interleaved2Of5Encoder` for `I2of5` and `I2of5C`; `Ean138Encoder` for `Ean13`, `UpcA` and `Ean8`. An unknown name is an `ArgumentException`; an undefined enum value still gives a `Code128BAC` encoder ([LinearBarcode.cs](../../QuietZone/LinearBarcode.cs), [[07-Audits/Follow-Up/Open-Findings]]).
2. `LinearBarcode` calls `LinearEncoder.Generate`, which clears the previous `LinearEncoding`, checks the value (`Parse` of the symbology validator gives `EncodedValue`) and encodes it (`Encode` fills `LinearEncoding` and `ZplEncode`). Then `SetSizes` calculates the X-dimension and the height ([LinearEncoder.cs](../../QuietZone/LinearEncoder.cs)).
3. `Image` returns a new `SKBitmap` drawn by `LinearRenderer.Draw`, and `Vectors` a new `LinearVectors`. No image is kept in the object.
4. The save methods draw the image, encode it once in the format that was asked for (`ImageHelpers.Encode`, also used by `QrCodeBarcode`) and write the DPI into the bytes with `ImageDpiInjector`.

How these classes are used in detail is in [[04-Applications/QuietZone]]. Internal behaviour of the renderer and of the encoding algorithms was not read in full ([[00-Project/Scope]]).

GS1-128 data goes through the GS1 engine before the encoder: [[02-Architecture/GS1-Engine]]. `QrCodeBarcode` does not use this flow: it encodes with `QrEncoder` and draws its own image.

## Shared and per-symbology parts

- Shared: `LinearEncoder` (settings and base logic), `LinearEncoding`, `LinearSymbol`, `LinearPattern`, `LinearModule`, `LinearVectors`, `LinearHelpers`, `ImageHelpers`, `LinearRenderer`, `ImageDpiInjector`, `Enums`, `ILinearValidator`.
- Per symbology: `Code128Encoder` + `Code128Validator`, `Code39Encoder` + `Code39Validator`, `Ean138Encoder` + `Ean138Validator`, `Interleaved2of5Encoder` + `Interleaved2of5Validator`.

## Constraints visible in the project files

Targets: `netframework4.6.2`, `netstandard2.0`, `net8.0`; the same in both projects. `QuietZone` depends on `QuietZone.BarcodeCore` and `SkiaSharp` 3.119.0; `QuietZone.BarcodeCore` has no dependencies ([[10-Development/Dependencies]]).
