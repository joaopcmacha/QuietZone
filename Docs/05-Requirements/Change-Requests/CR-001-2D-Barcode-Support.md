---
id: CR-001
title: Add 2D barcode support (analysis and proposal)
type: change-request
status: proposed
request_origin: "Requested by the user"
request_note: "The user asked, as a hypothetical question, what would be necessary to add 2D barcode support. This is an analysis request, not a requirement."
approval_status: "Not established"
implementation_state: "Not implemented"
report_date: 2026-11-05
related_audit: AUD-2026-001
tags:
  - change-request
  - 2d
  - proposal
---

# CR-001: add 2D barcode support (analysis and proposal)

## Origin and approval

- Request origin: Requested by the user (as a question about what would have to change).
- The design, the build-or-buy recommendation and the order of work below were written by the assistant: Proposed by the assistant.
- Approval status: Not established. The user said the work will continue in later sessions; no design choice has been approved.

## Import notes

- Imported on 2026-11-16 by moving the file `2D-SUPPORT.md` from the project root into this folder; the original text below is unchanged (verbatim).
- Mentions of `AUDIT.md` and "finding N" in the text refer to [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]] and FIND-0NN.
- The report's own "Not checked" section at the end applies in full (nothing built or run; library versions, licences and line counts not verified).

## Original report (verbatim)

# Adding 2D barcodes to Barcoded: what has to change

Date: 2026-11-05. Scope: the whole repo. No code was changed.

## Short answer

The library can't take 2D barcodes as new `Symbology` values. Every class in the drawing path assumes one row of bars with a height: `LinearEncoding` → `LinearVectors` → `LinearRenderer`. A QR code is a square grid of dots, so it needs its own small pipeline.

You can still share the image settings and the file-saving code. Doing this cleanly means splitting the shared parts out of `LinearEncoder` first.

**GS1 DataBar is not a 2D barcode.** It is a 1D symbology, and three of its variants fit the existing linear model. Only the stacked variants need rows, so they go through the new grid path. Details are in section 4.

## 1. Why the current code can't hold 2D

| Today | Why it fails for 2D |
|---|---|
| `Symbology` enum + the 14-case switch in `LinearBarcode` (`LinearBarcode.cs:115-162`) | `GetSymbology` falls back to Code 128 for unknown names (audit finding 6). A QR value added here would silently become Code 128 on any string path. |
| `LinearEncoder` (369 lines) mixes shared settings (`Dpi`, `XDimension`, `Quietzone`, `TargetWidth`, `ImageCodec`) with linear-only ones (`BarcodeHeight`, `WideBarRatio`, `HumanReadable*`) | A 2D encoder needs the first group but not the second. |
| `LinearEncoding` / `LinearSymbol` / `LinearPattern` / `LinearModule` | They describe an ordered list of bar and space widths. A 2D symbol is a `bool[rows, cols]`. |
| `LinearVectors` | Public result type for linear only. 2D needs a grid type. |
| `LinearRenderer` | Everything in it is about bars, quiet zone, bar height and a text strip. |
| `ImageWriter` (abstract, reads `EncoderInstance`, which is a `LinearEncoder`) | The save-to-file code can't be reused without a linear encoder. |
| `ZplEncode` | Only describes linear barcodes. |

## 2. Fix these first (from `AUDIT.md`)

These are prerequisites for 2D work.

- **Finding 14 (image pipeline):** keep the `byte[]` from the renderer and delete `ImageWriter`. The 2D class would otherwise have to copy that three-times-encoded pipeline.
- **Finding 4 (settings only grow):** don't repeat the write-back in the new renderer. Compute the module size and sizes as locals.
- **Finding 7 (JPEG DPI):** the DPI step is shared, so fix it once.
- **Finding 16 (copied methods):** the `SetMin*` copies show how the next encoder would go. Put shared code in a base class.
- **Finding 13 (no tests):** a QR encoder without tests is not acceptable. See section 8.

## 3. Proposed structure

```
Barcoded/
  BarcodeEncoderBase        (new, abstract) Dpi, XDimension, Quietzone, TargetWidth, ImageCodec, colors
    LinearEncoder           (existing) keeps the linear-only settings
    MatrixEncoder           (new, abstract) Encode(string/bytes) -> BitMatrix
      QrEncoder, DataMatrixEncoder, (Pdf417Encoder, AztecEncoder later)
  MatrixSymbology           (new enum) QrCode, GS1QrCode, DataMatrix, GS1DataMatrix, ...
  MatrixBarcode             (new, public) like LinearBarcode: Image, SaveImageToFile, Modules
  MatrixRenderer            (new, internal) draws the grid
  ImageFileWriter           (new static helper, replaces ImageWriter) writes bytes, injects DPI
```

- **A separate enum.** `MatrixSymbology` avoids the silent Code 128 fallback. Use the strict `Enum.TryParse` + `IsDefined` parsing from finding 6 from day one.
- **The grid type.** A small `BitMatrix` with `Width`, `Height` and `this[x, y]`. It is the 2D equivalent of `LinearVectors`, and it is public so users can draw their own SVG or PDF output.
- **Moving members into a base class.** This is source compatible. Binary compatibility usually holds too, because the runtime resolves members through the base type. Check it by loading the old compiled test app against the new DLL.

## 4. Per symbology

### QR Code (the 80% case)

- **Encoder work:**
  - Modes: numeric, alphanumeric, byte (kanji optional).
  - Error correction levels L/M/Q/H.
  - Versions 1–40, Reed-Solomon over GF(256), 8 mask patterns with penalty scoring, and format and version information.
  - Capacity limit: at version 40-L, about 7089 digits, 4296 alphanumeric characters or 2953 bytes. Throw a clear exception when the input is too long, not a silent truncation (finding 1).
  - Text encoding: this project is Portuguese, so accents matter. Latin-1 is the standard default, but most phones read UTF-8. I'd encode UTF-8 and document it.
- **Quiet zone:** 4 modules. Render the grid at an integer pixel size per module, with anti-aliasing off. Otherwise scanners see blurry edges.
- **Size:** `TargetWidth` should choose the largest whole-pixel module size that fits. Keep the existing 12000 px cap.
- **GS1 QR:** the data starts with the FNC1 indicator (mode `0101`), and `%` or GS is the separator. Add it as `GS1QrCode`.
- **Micro QR:** skip it at first. It has separate rules.

### Data Matrix (ECC 200)

- **Encoder work:** ASCII, C40, Text, X12, EDIFACT and Base-256 encodation, Reed-Solomon with a different polynomial, and the diagonal "utah" module placement. Sizes run from 10×10 to 144×144, plus rectangular ones.
- **GS1 Data Matrix:** FNC1 is the first codeword, then AIs. Add it as `GS1DataMatrix`.
- **Quiet zone:** at least 1 module, and 2 is safer.
- **Quirk:** it needs a solid "L" finder on two edges and a dashed clock pattern on the other two. This is part of the symbol, not the renderer.

### GS1 DataBar

DataBar is a family of 1D symbols:

| Variant | Content | Fits the linear model? |
|---|---|---|
| Omnidirectional / Truncated | GTIN-14 | Yes. One row of 46 elements. |
| Limited | GTIN-14 starting with 0 or 1 | Yes. |
| Expanded | AI strings up to 74 digits | Yes, but it is the hardest part. |
| Stacked / Expanded Stacked | The above, in 2 or more rows | **No.** Use the grid path with each row repeated N times. |

- **Linear variants:** add to `Symbology` and the `LinearBarcode` switch, with a new `DataBarEncoder`. They produce `LinearEncoding` symbols, so `LinearRenderer` and `LinearVectors` work unchanged.
- **Check digit:** the library already has `GetUpcCheckDigit`, which a GTIN-14 check can reuse.
- **Hard part:** DataBar Expanded encodation needs AI-aware compaction (several encodation methods). The library does not parse AIs today.
- **Height rules:** DataBar has minimum heights (for example 33X for Omnidirectional) that the `SetMinBarcodeHeight` logic must handle. Do this after the shared base class removes the four copies.

### Others

PDF417 and Aztec are also commonly asked for. PDF417 needs large cluster tables, and Aztec needs its own bull's-eye finder and layering. Treat both as a later phase. I'd skip MaxiCode, DotCode and Han Xin unless someone asks.

## 5. Build or buy

| Option | Covers | Cost |
|---|---|---|
| Write your own | Anything | Roughly 600–900 lines for QR, 700–900 for Data Matrix, 300–500 each for DataBar Omni and Limited, 600+ for Expanded. These are estimates. |
| **ZXing.Net** (core package, not its bindings) | QR, Data Matrix, PDF417, Aztec, with a GS1 hint in recent versions | One dependency. It returns a bit matrix that you draw yourself. It does **not** encode DataBar. |
| QRCoder or Net.Codecrete.QrCodeGenerator | QR only | Small and MIT-licensed. |
| Zint | Almost everything, including DataBar | The library is BSD-3-Clause (only its programs are GPL-3.0; corrected on 2026-12-29), so licence-compatible, but it is a native library. That clashes with the three target frameworks. |

Recommendation:

- Use ZXing.Net for QR, Data Matrix, PDF417 and Aztec.
- Write the DataBar encoders yourself, because no managed library does them.
- Keep ZXing behind a small `MatrixEncoder` implementation, so it can be swapped for your own later.
- Check the current package version and that it supports `netstandard2.0` and `net462` before choosing. This was not verified. Apache-2.0 and MIT dependencies are compatible with a GPL-3.0 project.

If you want to keep the library at "SkiaSharp only", write QR from a well-known MIT reference such as Nayuki's generator and keep its notice.

## 6. Rendering

- **`MatrixRenderer`:** size = (modules + 2 × quiet zone) × module px. Draw the dark modules into one `SKPath`, or merge horizontal runs into rectangles. Do not create a new `SKPaint` per module (finding 18). A version 40 QR has 31,329 modules, so this is cheap.
- **Settings:** `Dpi`, `ImageCodec`, `TargetWidth`, `Quietzone` and the colours come from the shared base. There is no `BarcodeHeight`, `WideBarRatio` or `HumanReadablePosition`.
- **Human-readable text:** optional for 2D. GS1 wants the readable text for GS1 symbols, so support `Below` for the GS1 variants and reuse the text-fit code, after fixing findings 5 and 9.
- **File output:** reuse the DPI injection through the new static `ImageFileWriter`. Skip BMP (finding 8).
- **Vector output:** SVG from the bit matrix is easy and useful for printing, but it is optional.

## 7. ZPL and printers

`ZplEncode` today produces Code 128-style output. Zebra printers draw 2D codes themselves, so the library only builds the command:

- QR: `^BQ`, with the error level and input mode in front of the data.
- Data Matrix: `^BX`.
- PDF417: `^B7`, Aztec: `^BO`, DataBar: `^BR`.

Add a `ZplEncode()` on `MatrixBarcode` that emits these. It needs real-printer testing, which was not done.

## 8. Tests

- **A test project is mandatory.** None exists today.
- **Round trip:** use ZXing.Net as a **test-only** decoder. Render each symbol and decode it back. This catches mask and placement mistakes that look right but don't scan.
- **Golden data:**
  - Compare the QR "01234567" example from the ISO 18004 annex.
  - Compare the Data Matrix "123456" and "TEST" examples from the standard.
- **Cases:**
  - GS1 symbols with FNC1.
  - Capacity limits and the error thrown past them.
  - Accented text.
  - `TargetWidth` giving integer module sizes.
  - Repeated renders on one object (the settings-grow bug).
- **DataBar:** test against published GS1 sample symbols, such as GTIN `(01)09506000134352`. Decoding with ZXing.Net also works, since it can read RSS-14 and Expanded.

## 9. Housekeeping

- **API and versioning:** adding new public types is a minor version. Deleting `ImageWriter` (finding 14) is a major version. Do the cleanup and the new feature in one major release to avoid two.
- **Docs and metadata:** update the README (`MatrixBarcode` usage, supported list). Delete `Barcoded.nuspec` (finding 17) and update the package description in `Barcoded.csproj`.
- **Targets:** every new dependency and language feature must work on `net462`, `netstandard2.0` and `net8.0`. These targets were not built.
- **Thread safety:** keep lookup tables `static readonly` and build all per-render state in locals.

## 10. Suggested order

1. Fix the prerequisites from section 2 and add the test project.
2. Extract `BarcodeEncoderBase`, `ImageFileWriter` and the DPI step.
3. Add `MatrixBarcode`, `BitMatrix`, `MatrixRenderer` and QR (via ZXing.Net).
4. Add Data Matrix and the GS1 QR and GS1 Data Matrix variants.
5. Add `ZplEncode` for the matrix symbols.
6. Add DataBar Omnidirectional and Limited, then Expanded, then the stacked variants through the grid path.
7. Add PDF417 and Aztec only if asked for.

Steps 1–4 are the bulk of the work and give you QR and Data Matrix. DataBar Expanded is the single hardest piece.

## Not checked

- Nothing was built or run for this report.
- Library versions and their licences were not verified.
- The line counts are estimates.
- `LinearEncoder.cs` was not re-read line by line, so the exact set of shared settings comes from the earlier audit.
