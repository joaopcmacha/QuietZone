---
title: Open findings
type: audit-follow-up
status: current
request_origin: "Requested by the user"
updated: 2026-12-30
tags:
  - audit
---

# Open findings

Everything that is still open on 2026-12-30, from the first audit ([[07-Audits/Audit-Records/AUD-2026-001]]), the ZPL proposals ([[07-Audits/Follow-Up/Proposed-Findings]]), the second audit, the physical tests and the review of the code given by the user on 2026-12-30. Nothing here is approved for correction. All the findings of the first audit (FIND-001 to FIND-019; the report has no number 12) are closed, so what is open comes from the others.

"Reproduced" means that the case was run on the current code. When an item is closed, move it to the last section with the date.

## Must be corrected

Nothing at the moment.

## Should be corrected

Nothing at the moment.

## Not tested

- A QR Code with accents in ZPL, with `^CI28`. The image was read correctly on a screen, and the emulator Labelary gives the correct text, but no real printer was used.
- The colours on a colour printer.

## Closed on 2026-12-30

- The tests with a printer and a scanner: PT-01 to PT-13 were run, and the long guard bars, the smaller digits and thin bars were read from paper.
- ZPL of control characters in Code 128 (P-4): read correctly from a printer, PT-09.
- Found in PT-06: the separator of a GS1 QR Code in ZPL was printed as the text `>8`. The library now gives the GS character, and `%` is an error in GS1 mode.
- Found in PT-08: a UPC-A sent as `]E0` and 12 digits, without the zero at the start, was an error in `BarcodeReading.Parse` without a type. Decided by the user: it is now read as `UpcA`.
- The ZPL of a normal QR Code that starts with `>8` gave a GS1 QR Code without it. Found by reading the code and seen in the emulator Labelary, not on a printer ([[10-Development/Physical-Tests]]). Decided by the user: it is now an error.

From the review of the code given by the user. The first four have tests that failed before the change:

- The text of a centred label was cut on the right in some sizes. In 4860 texts of each kind, with sizes from 8 to 60 pixels, it was 109 with only digits and 462 with capital letters and digits. Now it is none. With symbols, a few can still lose a small part.
- `Gs1DigitalLink.Domain` accepted control characters, backslashes and bad percent-encoding, which then were in the URI. Now they are an error.
- A URI with a repeated AI was an error. Decided by the user: the last value replaces the one before. `Gs1ElementString.Add` does the same, also decided by the user, and follows the rules of `Set`; 3102 is an error when there is a 3103. `Gs1DigitalLink.Set` had other rules: it kept 3102 and 3103 together, and did not fill the GTIN of 02 and 03 with zeros. Now it has the ones of `Gs1ElementString.Set`. Data that was read, with `Parse` or from a scanner, keeps every value, and `Validate` and `ToDigitalLink` give an error.
- `]E0` with 8 digits was an error in `BarcodeReading.Parse` without a type. Requested by the user: it is now read as `UpcE`. Confirmed with a real scanner, which sends these 8 digits: PT-12.
- The Portuguese message about the domain had words missing.
- `QrCodeBarcode` and `DataBarBarcode` could only save the image to a file. Requested by the user: `SaveImage` gives the bytes in every kind of barcode, with the format as `ImageFormat` or as text.
- The README said that ITF-14 is `I2of5C` with 14 digits, which gives a barcode with 16. The text was corrected.
- `Quietzone` stays `false` by default in the linear barcodes. Decided by the user ([[04-Applications/QuietZone]]).

## Closed on 2026-12-27

- The CI ran only on Windows. Requested by the user: a second job runs the tests on Linux, for .NET 8 and .NET Standard 2.0.
- ZPL of Code 39 with check digit has no check digit (P-2): `Code39C` and `Code39` give the same ZPL text. Decided by the user: the text stays the same and the README explains that the `^B3` command asks the printer for the digit. Adding it to the text would give two digits to the programs that already ask for it. Verified on a printer on 2026-12-30: PT-10.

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
