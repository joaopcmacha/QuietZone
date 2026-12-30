---
title: ZPL output of the library (software implementation)
type: integration-implementation
status: current
implementation_state: "Implemented (partly observed by execution of a copy)"
updated: 2026-12-30
tags:
  - architecture
  - zpl
  - implementation
---

# ZPL output of the library (software implementation)

This page describes only what the project's code does. What the printer language defines is in [[02-Architecture/ZPL-Language-Reference]]; the two are kept apart on purpose.

## What the code produces

- Public entry point: `LinearBarcode.ZplEncode` (read-only property, [LinearBarcode.cs](../../QuietZone/LinearBarcode.cs)). It calls `Encoder.Generate` with the value and returns `Encoder.ZplEncode`, an internal string that each encoder fills in `Encode` ([LinearEncoder.cs](../../QuietZone/LinearEncoder.cs)).
- The string is only the data to place inside a `^FD` field: no `^XA`, `^XZ`, `^FO`, `^BY`, `^FS` or barcode command (`^BC`, `^B3`, `^B2`, `^BE`, `^BU`, `^B8`) is generated anywhere in the C# or VB source (searched on 2026-11-16 for the text `^B`, `^F` and `^X`). The caller has to build the rest of the label. [README](../../README.md) calls it "Output to ZPL string".
- The user's stated purpose (generating the complete, correct print command, see [[00-Project/Overview]]) is therefore not implemented; it is not recorded as a requirement because it has not been approved as one.

## How each encoder fills the string (read in the source)

- **Code 128 family and GS1-128** ([Code128Encoder.cs](../../QuietZone/Code128Encoder.cs)): `EncodeSection` appends an invocation code for every start or subset change, then the characters. Mapping in `GetZplFunction`, complete: `AC` and `BC` `>5`; `AB` and `CB` `>6`; `BA` and `CA` `>7`; `A` `>9`; `B` `>:`; `C` `>;`; `FNC1` `>8`; anything else gives an empty string. For GS1-128 an FNC1 (`>8`) is appended right after the first start code. In subset C the digit pairs are appended as they are; in subset A each symbol value is appended as two digits ("0" + value, last two characters); in subset B the characters are appended as they are, except three that ZPL uses for its own commands, written with their code since 2026-12-23: `>` as `>0`, `^` as `><` and `~` as `>=`.
- **Code 39** ([Code39Encoder.cs](../../QuietZone/Code39Encoder.cs)): the (full-ASCII expanded) characters, without start or stop `*` and without the check character. For `Code39C` and `Code39FullC` the command must ask the printer for it, with `Y` in the second parameter: `^B3N,Y,...` (manual, page 70).
- **Interleaved 2 of 5** ([Interleaved2of5Encoder.cs](../../QuietZone/Interleaved2of5Encoder.cs)): `EncodedValue`, with the check digit appended when the symbology is `I2of5C`.
- **QR Code** ([QrCodeBarcode.cs](../../QuietZone/QrCodeBarcode.cs)): the error level, `A,` and the data. Data with `^` or `~` throws `InvalidOperationException` since 2026-12-24, and so does data that does not fit in a QR Code, since 2026-12-26. In GS1 mode the data starts with `>8` (FNC1) and has the GS character (0x1D) between the AIs. Until 2026-12-30 the separator was also `>8`, which a printer put in the barcode as text (PT-06 in [[10-Development/Physical-Tests]]). Data with `%` throws `InvalidOperationException` in GS1 mode, because the same printer gave GS in its place; data with `>8` no longer does. Since the same day, data that starts with `>8` throws it when GS1 mode is off, because the printer would take it for FNC1.
- **EAN-13, UPC-A, EAN-8** ([Ean138Encoder.cs](../../QuietZone/Ean138Encoder.cs)): all the digits except the check digit, which the printer adds (12, 11 and 7 digits). Until 2026-12-23 EAN-13 lost its first digit.

## Observed output (execution of a copy)

On 2026-11-16 a copy of the library source (net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404) was compiled outside the project and `LinearBarcode.ZplEncode` was printed for these inputs. These are observations, not specifications.

- Code128BAC, `Abc123456` gives `>:Abc>5123456`.
- Code128BAC, `1234567890` gives `>;1234567890`.
- Code128BAC, `A>B` gives `>:A>B` (the `>` is passed through unchanged). Changed on 2026-12-23: it now gives `>:A>0B`.
- Code128ABC, `Ab` + control character U+0001 + `x` gives `>:Ab>765>6x`.
- GS1128, `0105601234567892` gives `>;>80105601234567892`.
- Code39, `ABC-123` gives `ABC-123`; Code39C, same input, gives the same string (no check character).
- Code39Full, `abc` gives `+A+B+C`.
- I2of5, `12345678` gives `12345678`; I2of5C, `1234567` gives `12345670`; I2of5, `123` gives `0123`.
- Ean13, `5901234123457` gives `90123412345`; Ean13, `590123412345` gives `90123412345`. Changed on 2026-12-23: both now give `590123412345`.
- UpcA, `036000291452` gives `03600029145`.
- Ean8, `96385074` gives `9638507`; `9638507` gives `9638507`.

## Open points

None in the field data. The four differences from the manual found on 2026-11-16 (P-1 to P-4 in [[07-Audits/Follow-Up/Proposed-Findings]]) are closed: P-1 and P-3 were fixed, P-2 stays as it is by decision of the user, and P-4 follows the manual. All were verified on a printer on 2026-12-30. Whether `ZplEncode` should become a complete command is not decided ([[00-Project/Overview]]).
