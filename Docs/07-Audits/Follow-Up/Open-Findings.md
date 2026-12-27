---
title: Open findings
type: audit-follow-up
status: current
request_origin: "Requested by the user"
updated: 2026-12-27
tags:
  - audit
---

# Open findings

Everything that is still open on 2026-12-27, from the first audit ([[07-Audits/Audit-Records/AUD-2026-001]]), the ZPL proposals ([[07-Audits/Follow-Up/Proposed-Findings]]) and the second audit. Nothing here is approved for correction. All the findings of the first audit (FIND-001 to FIND-019; the report has no number 12) are closed, so what is open comes from the other two.

"Reproduced" means that the case was run on the current code. When an item is closed, move it to the last section with the date.

## Must be corrected

Before the packages are published. Both need a printer.

### 1. ZPL of control characters in Code 128 (P-4)

- Where: `EncodeSection` in [Code128Encoder.cs](../../../QuietZone/Code128Encoder.cs). Details in [[07-Audits/Follow-Up/Proposed-Findings]].
- Subset A characters are written as two-digit values. `Ab` + U+0001 + `x` in `Code128ABC` gives `>:Ab>765>6x`. Reproduced.
- The manual of Zebra (page 99) says that the data of subset A is written in this way, so there is nothing to correct in the code.
- Needs: only the test on a printer, PT-09 in [[10-Development/Physical-Tests]].

### 2. The tests with a printer and a scanner were not done

- [[10-Development/Physical-Tests]], PT-01 to PT-10. The packages are published on NuGet only after them.
- Also without a physical test: the colours, the long guard bars, the smaller digits of UPC-A and a small `TargetWidth`.

## Should be corrected

Nothing at the moment.

## Closed on 2026-12-27

- The CI ran only on Windows. Requested by the user: a second job runs the tests on Linux, for .NET 8 and .NET Standard 2.0.
- ZPL of Code 39 with check digit has no check digit (P-2): `Code39C` and `Code39` give the same ZPL text. Decided by the user: the text stays the same and the README explains that the `^B3` command asks the printer for the digit. Adding it to the text would give two digits to the programs that already ask for it. Not verified on a printer: PT-10.

## Closed after the second audit (2026-12-24)

Requested by the user. The first four have tests that failed before the change:

- `HumanReadableValue` was ignored in EAN and UPC, and with `HumanReadableSymbolAligned`; now it is an error when the label is visible.
- An undefined symbology gave a Code 128; now it is an error. `Encoder.Symbology` can no longer be changed.
- Invalid Unicode text in a QR Code or a Digital Link was replaced; now it is an error.
- A QR Code image that is too large gave an unclear error; now the limit is 12000 pixels, as in the linear barcodes, and the message gives the largest `ModuleSize`.
- The comments of `Quietzone` and `WideBarRatio` described another property.
- The `QuietZone` package had no help texts; now it has `QuietZone.xml` for the three frameworks, and all the public members have a comment.
- The `[Description]` attributes in `Symbology` were not used; their texts are now comments.
- Linux was not tested. Tested on Ubuntu 24.04 (x64, in WSL) with .NET 8.0.34 and `SkiaSharp.NativeAssets.Linux` 3.119.0: the 686 tests pass; the bars of 124 images (all the symbologies, a QR Code with three values, four rotations) are the same as on Windows, pixel by pixel; and the 31 saved PNG and JPEG images with text were read with ZXing. It was one run by hand: the CI still runs only on Windows.

## Closed by the second audit (2026-12-24)

Corrected; the errors in the code have tests:

- Characters that cannot be encoded were removed or replaced; now they are an error.
- Disposing `Image` ended the process (with FIND-014).
- Very long values used gigabytes of memory or ended the process; now they are an error.
- Saving a JPEG changed the images saved after it.
- `^` and `~` in the ZPL of a QR Code were not protected; now they are an error.
- The bottom of the text was cut with Arial, Times New Roman and Courier New.
- Code 39 changed `i` to a space on a computer with Turkish settings.
- `TargetWidth` was exceeded, by the quiet zones, the minimum bar width or a long text.
- Emojis in a Digital Link were damaged; now they are an error, by decision of the user. Other rare characters are kept.
- A null value in Code 39 gave a `NullReferenceException` in the ZPL; now it is an `ArgumentException`.
- The public class `SkiaExtensions`, with the same name as one of SkiaSharp, was removed (with FIND-014).
- The README did not say what Linux needs, and there were no tests for these cases.
