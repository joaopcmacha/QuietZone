---
id: CR-006
title: Read scanned data of several symbologies
type: change-request
status: approved
request_origin: "Requested by the user"
request_note: "The user asked to read the text that a scanner sends, for several symbologies and not only GS1, and to deduce the symbology when it is not known."
approval_status: "Approved by the user"
approval_date: 2026-12-24
implementation_state: "Implemented (2026-12-24)"
report_date: 2026-12-24
tags:
  - change-request
  - readings
  - packaging
---

# CR-006: Read scanned data of several symbologies

## Origin and approval

Requested or decided by the user (2026-12-24):

- Read barcodes from the text that the scanner sends. The library does not communicate with devices.
- Support several symbologies, not only GS1. The result stays in its own symbology and is not converted to the GS1 equivalent.
- Order: first the AIM identifier in the text, or the symbology given by the caller. Only without them, deduce it.
- A deduced symbology sets a flag in the result. There is no list of alternatives.
- When it cannot be deduced, an exception says that the symbology could not be identified.
- A program that only processes data must not need two DLLs. The package `QuietZone.Gs1` changes its name to `QuietZone.BarcodeCore`, because it stops being only about GS1.
- The library keeps the list of values. The program asks whether an AI is there, and asks for the value of one AI, or for the whole value in the simpler symbologies. It does not have to load a list.
- An AI can be given as text or with an enum.
- The tests must run for the three frameworks, not only .NET 8.

This replaces an earlier decision of the same day, which was never to deduce the symbology.

The API and the rules for deducing: proposed by the assistant.

Approval status: Approved by the user on 2026-12-24, with the recommendations in "Decisions of the user".

## Description (mandatory)

A new class, `BarcodeReading`, receives the text of a scanner and gives the symbology and the data. When the data is GS1, the reading also answers questions about its AIs.

It goes in the package that is now `QuietZone.Gs1`, which gets a new name: `QuietZone.BarcodeCore`.

| A program that needs to | DLLs |
|---|---|
| Read, check, change or write data | `QuietZone.BarcodeCore.dll` |
| Generate images or ZPL | `QuietZone.dll`, `QuietZone.BarcodeCore.dll`, SkiaSharp: the same number as today |

The package keeps having no dependencies. The namespace stays `QuietZone`, and the `Gs1...` classes keep their names.

## Reason and evidence (mandatory)

Observed by execution of a copy (2026-12-24, copy of `QuietZone.Gs1` at commit `6ecf45a` outside the project, .NET 8). `<CR>` stands for the character.

| Text given to `Gs1ElementString.Parse` | Result today |
|---|---|
| `4006381333931` (an EAN-13) | Accepted as `(400)6381333931` |
| `96385074` (an EAN-8) | Accepted as `(96)385074` |
| `]C10109506000134352` | Error at position 1, the `]` (positions start at 1) |
| `0109506000134352<CR>` | Error at position 17, the `<CR>` |
| `010950600013435210ABC<CR>` | `<CR>` becomes part of the batch, and `Validate` rejects it |

There is no way to read a barcode that is not GS1.

## Proposed public API

```C#
public enum BarcodeType
{
    Ean13, Ean8, UpcA, UpcE, Itf14,
    Gs1128, Gs1DataBar, Gs1Composite, Gs1DataMatrix, Gs1QrCode, Gs1DotCode,
    Code128, Code39, Interleaved2of5, DataMatrix, QrCode
}

public sealed class BarcodeReading
{
    public static BarcodeReading Parse(string text, BarcodeType? type = null);
    public static bool TryParse(string text, out BarcodeReading reading, out string error, BarcodeType? type = null);

    public BarcodeType Type { get; }
    public bool IsDeduced { get; }     // true when neither the text nor the caller said the type
    public string Text { get; }        // the data, without the identifier and the end of line; not converted

    // Questions about the AIs. The list stays inside the reading.
    public bool Has(string ai);
    public string GetValue(string ai);           // null when the AI is not there
    public decimal? GetDecimal(string ai);       // and GetAmount, GetInt32, GetDate, GetDateTime, GetDateRange

    // Each of these methods also accepts the enum Gs1Ai: Has(Gs1Ai.BatchLot)

    public Gs1ElementString ToElementString();   // to change the data or write it again; error without GS1 equivalent
}
```

The enum is not called `Symbology`, because `QuietZone` already has a type with that name in the same namespace. Its members do not use the AIM codes, because `E0` and `e0` would be the same name in VB.NET.

The questions are the ones of `Gs1ElementString` in [[05-Requirements/Change-Requests/CR-005-Typed-Values-And-Changing-Data|CR-005]], with the same rules:

- An AI that is not there gives `false` or `null`, never an exception.
- `310n` asks for the weight with any number of decimal places. The value already has them applied. It is a `decimal`, so it is exact.
- In a barcode without AIs, such as an EAN-13, `Has` is always `false` and `GetValue` is `null`. The whole value is in `Text`. `ToElementString` gives the GS1 equivalent when the program wants it.
- A GS1 Digital Link answers in the same way as a GS1-128.

```C#
BarcodeReading reading = BarcodeReading.Parse("]C1010950600013435231030015001726020010ABC\r\n");
if (reading.Has(Gs1Ai.BatchLot))                            // or Has("10")
    Console.WriteLine(reading.GetValue(Gs1Ai.BatchLot));    // ABC
decimal? weight = reading.GetDecimal(Gs1Ai.NetWeightKg);    // 1.500; or GetDecimal("310n")
DateTime? expiry = reading.GetDate(Gs1Ai.ExpirationDate);   // 2026-02-28; or GetDate("17")

BarcodeReading ean = BarcodeReading.Parse("4006381333931");
// Type = Ean13, IsDeduced = true, Text = "4006381333931", Has("01") = false

BarcodeReading.Parse("ABC123");                       // ArgumentException: the symbology could not be identified
BarcodeReading.Parse("ABC123", BarcodeType.Code39);   // Type = Code39, IsDeduced = false
```

Observed by execution of a copy (2026-12-24): a prototype of `Parse`, `Has`, `GetValue`, `GetDecimal` and `GetDate`, outside the project, gave these results. They were the same with the three builds of the library: .NET Framework 4.6.2 (on the .NET Framework 4.8 runtime), .NET Standard 2.0 (on .NET 8) and .NET 8. It is not the implementation.

## Steps of a reading

1. Remove CR, LF and Tab from the end.
2. If the text starts with `]`, take the three characters of the identifier and find the type. If the caller also gave a type and they disagree, it is an error. If the identifier is not in the table, the type from the caller is used; without it, it is an error.
3. Without identifier, use the type given by the caller.
4. Without both, deduce it and set `IsDeduced`.
5. Check the data with the rules of the type.

### Identifiers

From the General Specifications 26.0, Table 5-2 (p. 323), except where noted. They are case sensitive.

| Identifier | Types that agree with it (the first is the result) | Data |
|---|---|---|
| `]E0` | `Ean13`, `UpcA`, `UpcE` | 13 digits; 12 or 8 are accepted too, as explained below |
| `]E4` | `Ean8` | 8 digits |
| `]I1`, `]I0` (7.2.7, p. 529) | `Itf14`, `Interleaved2of5` | 14 digits; any even number of digits when the caller says `Interleaved2of5` |
| `]C1` | `Gs1128`, `Gs1DataBar`, `Gs1Composite` (p. 375 and 397) | AIs |
| `]e0` | `Gs1DataBar`, `Gs1Composite` | AIs |
| `]d2` | `Gs1DataMatrix` | AIs |
| `]Q3` | `Gs1QrCode` | AIs |
| `]J1` | `Gs1DotCode` | AIs |
| `]d1` | `DataMatrix` | Any text |
| `]Q1` | `QrCode` | Any text |
| `]E1`, `]E2`, `]E3`, `]e1`, `]e2` | None | Error: add-on symbols, or kept for future use (p. 398) |

- `]E0` does not say which of the three it is, so the result is `Ean13` unless the caller says another. This is not a deduction: the number is the same. Changed on 2026-12-30, approved by the user: with 12 digits the result is `UpcA`, because a scanner sent a UPC-A without the zero at the start (PT-08 in [[10-Development/Physical-Tests]]). Requested by the user on the same day: with 8 digits the result is `UpcE`, which is what a real scanner sent for a UPC-E (PT-12).
- The identifiers that GS1 does not use come from the pages of two scanner manufacturers. The full list, the sources and their differences are in [[12-References/AIM-Identifiers]]. These are the ones that the library reads:

| Identifier | Type | Note |
|---|---|---|
| `]C0`, `]C2`, `]C4` | `Code128` | |
| `]A0` to `]A5`, `]A7` | `Code39` | The sources disagree about `]A2` and `]A3`; both are Code 39 |
| `]I3` | `Interleaved2of5` | The scanner removed the check digit. The library does not add it again, so it is not read as `Itf14` |
| `]Q0`, `]Q2`, `]Q5`, `]Q6` | `QrCode` | |
| `]d0`, `]d3`, `]d4`, `]d6` | `DataMatrix` | |
| `]Q4`, `]d5` | None | Error: GS1 data with ECI (codes for the character set). GS1 does not list these identifiers, and there is no real example |

- After an identifier with ECI, such as `]Q2` or `]d4`, `Text` can have ECI codes in the middle. The library does not interpret them.
- Any other identifier is an error, unless the caller gives the type.
- An identifier is `]`, a letter and a modifier from 0 to 9 or A to F. Other text that starts with `]`, such as `]Hello`, is data.

### Deducing

The rules run in this order, and the first that fits gives the type:

| Text | Type |
|---|---|
| Starts with `http://` or `https://` | `QrCode` |
| 13 digits with a correct check digit | `Ean13` |
| 12 digits with a correct check digit | `UpcA` |
| 14 digits with a correct check digit | `Itf14` |
| 8 digits with a correct check digit | `Ean8`; if only the check digit of UPC-E is correct, `UpcE` |
| Valid AIs, with a GS character or with at least one value that has a check digit or a date | `Gs1128` |
| Anything else | Error: the symbology could not be identified |

Details: a UPC-E starts with 0. The AIs are checked with the relaxed rules, as in any reading, so rules between AIs are not checked. Text with parentheses is not deduced, because a barcode does not contain them.

Why the last rule asks for a check digit or a date: AIs such as 10, 21 and 90 to 99 accept almost any text, so `10ABC` or `90123` can be any code.

Observed by execution of a copy (2026-12-24, prototype of these rules, with the same results in the three builds):

| Text | Result |
|---|---|
| `0109506000134352<CR>`, `010950600013435210ABC<CR>` | `Gs1128` |
| `4006381333931` | `Ean13` |
| `96385074` | `Ean8` |
| `1726123110ABC` | `Gs1128` |
| `ABC123`, `10ABC`, `90123`, `4006381333932` | Error |

What deducing cannot do:

- **The text does not show the symbology.** GS1-128, GS1 DataMatrix and GS1 QR Code give the same text. The result is the most likely one, `Gs1128`. The same happens with a web address in Data Matrix.
- **Some GS1 data is an error too.** A GS1-128 with only a batch, a serial number, a weight or an internal AI (10, 21, 310n, 91) has nothing that proves it is GS1. It needs the identifier or the type.
- **Free text is always an error.** `ABC123` is valid in Code 39, Code 128, QR Code and Data Matrix, among others.
- **Some numbers fit two types.** In the prototype, 10 % of the texts with AI 400 and 10 digits had a correct EAN-13 check digit, and 10 % of the texts with only AI 17 had a correct EAN-8 one. `01234558` is correct as EAN-8 and as UPC-E.

So the documentation must recommend that the scanner sends the identifier, and `IsDeduced` tells the program when it did not.

## Data of each type

| Type | Check | `ToElementString` |
|---|---|---|
| `Ean13`, `Ean8`, `Itf14` | 13, 8 or 14 digits, and the check digit | AI 01, filled to 14 digits (7.2.8, p. 529) |
| `UpcA` | 12 digits, or 13 that start with 0, and the check digit | AI 01 |
| `UpcE` | 8 digits (0, six digits, check digit), or 12 or 13 already expanded | AI 01, after expanding it (Table 5-7, p. 329) |
| GS1 types | Each AI and its value. Text with parentheses is an error, because they are not encoded (4.14, p. 305) | The AIs |
| `QrCode`, `DataMatrix` | None | The AIs of the GS1 Digital Link; error if it is not one |
| `Code128`, `Code39`, `Interleaved2of5` | The characters that the symbology allows | Error |

- **Numbers that are not GTINs** (internal use, refunds, coupons): the reading works, and `ToElementString` is an error. The standard does not allow restricted numbers with an AI (1.2.2.2.1, p. 24). The prefixes are in Tables 1-4 and 1-5 (p. 26-27).
- **Rules between AIs** are not checked in a reading, because the AIs of one item can be in different barcodes (4.13.2, p. 296). The program joins the readings with `Add` and calls `Validate()`. Since 2026-12-30 `Add` replaces the value of a repeated AI, so the program must compare the values before, if they can be different.
- **Compressed Digital Link** stays unsupported: `Text` has the address, and `ToElementString` is an error.

## Tests in the three frameworks

Before phase 1, `QuietZone.Tests` ran only on .NET 8, so the other two builds were compiled but never run. Phase 1 makes the whole suite run against each build, on the computer of the developer and in CI:

| Build of the library | Runs on |
|---|---|
| .NET Framework 4.6.2 | .NET Framework 4.8 (4.8 replaces 4.6.2 on the same computer) |
| .NET Standard 2.0 | .NET 8 |
| .NET 8 | .NET 8 |

Observed by execution of a copy, before phase 1 (2026-12-24, commit `6ecf45a`, existing suite of 237 tests):

- **.NET Standard 2.0:** 236 passed, 0 failed, 1 skipped.
- **.NET Framework:** 235 passed, 1 failed, 1 skipped, in separate runs that cover the suite. The code of the tests needed small changes to compile. The failure is in the test, not in the library: `Gs1_project_has_no_dependencies_not_even_unused_ones` reads a `deps.json` file, which .NET Framework does not create.
- **Not explained:** in the first .NET Framework run, the test process stopped in the middle of the GS1 tests. Three more runs of the same tests were complete. If it happens again, find the cause before merging.

Observed after phase 1 (2026-12-24, Release, `dotnet test QuietZone.sln`): 0 failed and 1 skipped in each of the three builds; 236 passed with .NET Framework, 237 with .NET Standard and 237 with .NET 8. .NET Framework has one test less, because the test of the `deps.json` file does not run there. It ran four times in full, and the process never stopped.

## Approaches considered

1. **One package with a new name (recommended).** One DLL for data.
2. A third package for the readings. Rejected by the user: two DLLs for a program that only reads.
3. Readings inside `QuietZone.Gs1` without changing its name. The name would be wrong.

## Compatibility

- The package was never published, so the new name breaks no published version. Programs that reference the project or the DLL must change the reference. The code does not change.
- `Gs1ElementString.Parse` does not change.

## Phases

| Phase | Content |
|---|---|
| 1. New name and tests | Project, DLL, package, CI and documentation; the suite runs against the three builds |
| 2. Readings with identifier or type | `BarcodeReading`, the two tables of identifiers, `ToElementString`. Needs `Gs1DigitalLink.ToElementString` from CR-005 |
| 3. Deducing | The rules above and `IsDeduced` |

Recommended order with CR-005: phase 1 of this change, then CR-005, then the other phases of this change.

## Acceptance

- Every row of the tables of identifiers, deducing and data has a test.
- `Has` and `GetValue` answer without the program loading a list, and an absent AI does not give an exception.
- With identifier or type, `IsDeduced` is false. Without both, it is true or there is an error.
- The package has no dependencies, and a C# and a VB.NET program that reference only it can read data.
- The solution builds for all targets with 0 warnings, and all tests, old and new, pass against the three builds.

## Risks

- **A wrong deduction.** The flag is the protection; a program that ignores it can take an order number for an EAN-13.
- **The scanner changes the data,** such as another character in place of GS (p. 539), or a UPC-A without the leading zero. No physical scanner was tested when this was written; one was on 2026-12-30: PT-08 in [[10-Development/Physical-Tests]].
- **Restricted UPC-E numbers** that the scanner already expanded are not recognised, and are read as GTINs (2.1.11.3, p. 115), unless the program gives the type `UpcE`.

## Not in this change

- Communication with scanners.
- Add-on symbols, and other symbologies such as PDF417, Aztec, Code 93 and Codabar.
- The meaning inside restricted numbers, such as a price or a weight.

## Decisions of the user (2026-12-24)

The user chose the name `QuietZone.BarcodeCore`, which was free on nuget.org on that day, and approved the recommendation of each point below.

1. **Rules for deducing.** Recommendation: the table above, with EAN and UPC before the AIs.
2. **GS1 data without identifier** is given as `Gs1128`, and a web address as `QrCode`. Recommendation: yes.
3. **Numbers that are not GTINs.** Recommendation: read them, without a GS1 equivalent.

## Related records (optional)

- [[05-Requirements/Change-Requests/CR-005-Typed-Values-And-Changing-Data]]: values and changes of the data that was read.
- [[05-Requirements/Change-Requests/CR-003-GS1-Package-Split]]: created the package.
- [[07-Audits/Findings/FIND-001]]: too-long EAN/UPC input when generating; not touched here.
