---
title: Open findings
type: audit-follow-up
status: current
request_origin: "Requested by the user"
updated: 2026-12-24
tags:
  - audit
---

# Open findings

Everything that is still open on 2026-12-24, from the first audit ([[07-Audits/Audit-Records/AUD-2026-001]]), the ZPL proposals ([[07-Audits/Follow-Up/Proposed-Findings]]) and the second audit. Nothing here is approved for correction. All the findings of the first audit (FIND-001 to FIND-019; the report has no number 12) are closed, so what is open comes from the other two.

"Reproduced" means that the case was run on the current code. When an item is closed, move it to the last section with the date.

## Must be corrected

Before the packages are published. The three need a printer or a decision of the user.

### 1. ZPL of control characters in Code 128 (P-4)

- Where: `EncodeSection` in [Code128Encoder.cs](../../../QuietZone/Code128Encoder.cs). Details in [[07-Audits/Follow-Up/Proposed-Findings]].
- Problem: subset A characters are written as two-digit values. `Ab` + U+0001 + `x` in `Code128ABC` gives `>:Ab>765>6x`. Reproduced; whether printers accept it is not known.
- Needs: a test on a printer, and then a decision of the user.

### 2. ZPL of Code 39 with check digit has no check digit (P-2)

- Problem: `Code39C` and `Code39` give the same ZPL text, so the barcode that the printer draws has no check digit, unless the caller sets it in the `^B3` command. Reproduced.
- Needs: a decision of the user: document it, or add the character to the text.

### 3. The tests with a printer and a scanner were not done

- [[10-Development/Physical-Tests]], PT-01 to PT-08. The packages are published on NuGet only after them.
- Also without a physical test: the colours, the long guard bars, the smaller digits of UPC-A and a small `TargetWidth`.

## Should be corrected

### 4. `HumanReadableValue` is ignored without a warning

- Where: `GetHumanReadableImageSymbolAligned` in [LinearRenderer.cs](../../../QuietZone/LinearRenderer.cs).
- Problem: in EAN and UPC, and in the others when `HumanReadableSymbolAligned` is on, the image does not change when `HumanReadableValue` is set. Reproduced.
- Proposal: with a `HumanReadableValue`, throw an error, or draw the text centred. EAN and UPC must show the number (GS1), so there it should be an error.
- If it stays: the label shows a text different from the one that the program asked for.

### 5. A wrong symbology is accepted

- Where: the constructor of [LinearBarcode.cs](../../../QuietZone/LinearBarcode.cs) and `Symbology` in [LinearEncoder.cs](../../../QuietZone/LinearEncoder.cs).
- Problem: `(Symbology)99` generates a Code 128. `Encoder.Symbology` can be changed: a Code 128 object with `Encoder.Symbology = Ean13` still generates Code 128, but with the long bars of EAN. Reproduced.
- Proposal: `ArgumentOutOfRangeException` for an undefined value, and remove the public setter.
- If it stays: a programming mistake gives another type of barcode, with no error.

### 6. Invalid Unicode text is replaced without a warning

- Problem: half of a surrogate pair in a QR Code, and bytes that are not UTF-8 in a Digital Link parameter (`note=%FF`), become the character U+FFFD. Reproduced.
- Proposal: use a UTF-8 encoder that throws an error.

### 7. Two comments in the code describe another property

- `Quietzone` says "Sets the starting subset to A or B", and `WideBarRatio` has the text of the X-dimension ([LinearEncoder.cs](../../../QuietZone/LinearEncoder.cs)). Visual Studio shows them to who uses the library.

### 8. The `QuietZone` package has no help texts

- [QuietZone.csproj](../../../QuietZone/QuietZone.csproj) does not have `GenerateDocumentationFile`, which `QuietZone.BarcodeCore` has. Without it, who installs the package does not see the comments of the methods.

### 9. A QR Code image that is too large gives an unclear error

- `ModuleSize = 100000` throws a general `Exception` from SkiaSharp. Reproduced. Proposal: a maximum size, with a clear message.

### 10. The `[Description]` attributes in `Symbology` are not used

- Nothing reads them ([Enums.cs](../../../QuietZone/Enums.cs)). Remove them, or use them for the names in the demo application.

### 11. Linux was not tested

- The README says which package is needed. It comes from the dependency list of SkiaSharp; no program was run on Linux.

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
