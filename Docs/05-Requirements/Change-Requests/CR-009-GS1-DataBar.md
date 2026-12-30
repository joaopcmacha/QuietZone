---
id: CR-009
title: Generate GS1 DataBar, including the stacked variants
type: change-request
status: approved
request_origin: "Requested by the user"
approval_status: "Approved by the user"
approval_date: 2026-12-29
implementation_state: "Implemented on 2026-12-29"
report_date: 2026-12-29
tags:
  - change-request
  - gs1
  - databar
---

# CR-009: generate GS1 DataBar, including the stacked variants

## Origin and approval

- Requested by the user on 2026-12-29: support for stacked barcodes, limited to GS1 DataBar, by porting an open source encoder and keeping its copyright notice.
- The user approved porting `tc-lib-barcode` (PHP, LGPL-3.0-or-later). The comparison below found errors in it, so this document proposes Zint instead. Approved by the user on 2026-12-29, together with CR-010, to implement in one branch.

## Description

`DataBarBarcode`, a new class beside `QrCodeBarcode`, draws six types:

| `DataBarType` | Data | Size in modules (width x height) |
|---|---|---|
| `Omnidirectional` | GTIN | 96 x 33 |
| `Truncated` | GTIN | 96 x 13 |
| `Stacked` | GTIN | 50 x 13 (rows 5 + 1 + 7) |
| `StackedOmnidirectional` | GTIN | 50 x 69 (rows 33 + 3 + 33) |
| `Expanded` | Any AIs, up to 74 digits or 41 letters | 102 to 543 x 34 |
| `ExpandedStacked` | The same | Rows of 34, with 3 between them |

Sizes: General Specifications 26.0, section 5.5.2, except the maximum width of `Expanded`: the text says 534, but 22 characters give 543, and so does Zint.

- The data is a GS1 element string, with or without parentheses, checked with `Gs1Rules` as in `QrCodeBarcode`.
- The four GTIN types accept only AI 01. Any other AI is an error.
- In the Expanded types, the library puts the AIs in order. See below.
- No quiet zone: DataBar does not need one.

## Order of the AIs

[[05-Requirements/Change-Requests/CR-010-Order-Of-The-AIs|CR-010]] puts the AIs in the recommended order in every GS1 barcode, and has the flag that keeps the order given. It must be implemented before this request.

`Expanded` and `ExpandedStacked` add one rule, because some AIs are compressed only right after AI 01 (5.5.2.3.3). Without `IgnoreOrder`, and with data that starts with an AI 01 whose GTIN starts with 9, one AI moves to the second position: the first 392n or 393n with n from 0 to 3, or else the first 310n or 320n.

- `(17)261231(01)90614141000015(3103)001750` goes from 12 characters to 8.
- The prototype compared this kind of order with all the others that start with 01, in 13 examples: it gives the smallest symbol in 12. The exception, a price with 4 decimal places, has one character more.
- With `IgnoreOrder`, also in `Relaxed`, the order is the one given, even when AI 01 is not the first, which is mandatory in the standard.
- AI 235 (tobacco) stays before the GTIN (3.5.4), against 5.5.2.3.3. The standard does not use DataBar for tobacco packs (2.1.14), so this should be rare.

## Which encoder to port

Checked on 2026-12-29 with a prototype outside the repository, against the test symbols of Zint, which its authors compared with ISO/IEC 24724:2011, the General Specifications and BWIPP.

`tc-lib-barcode` differs from Zint in four points:

1. After an FNC1 that follows a letter, the encoder must return to numeric mode (ISO/IEC 24724, 7.2.5.5.2 a and 7.2.5.5.3 a, as cited in Zint). It does not. Zint, BWIPP and zxing-cpp do. A scanner that follows the standard would read wrong data after, for example, `(10)ABC`.
2. `ExpandedStacked`: it mirrors or shifts the wrong rows in several layouts.
3. `ExpandedStacked`: the separators of the mirrored and shifted rows are wrong.
4. `StackedOmnidirectional`: the ends of the separators are not blank, and the special case of finder 3 is missing.

With the rules of Zint, the prototype gives all 62 `ExpandedStacked` symbols that set the width by columns, and 56 of the 62 `Expanded` ones. The other six have invalid data (a month 00 or a price with letters), which QuietZone rejects.

Decision proposed: port from Zint, commit `f54fa2c9ff9d45e16ecfbdbeacfb00a551737749`, files `backend/rss.c` and `backend/general_field.c`. The library part of Zint is BSD-3-Clause, compatible with GPL-3.0 and less restrictive than the LGPL. This corrects CR-001, which says that Zint is GPL-3.0: since 2013 that applies only to its frontends and the Qt4 backend.

## Not included

- `Limited`, GS1 Composite, PDF417 and MicroPDF417.
- ZPL. The section of the Zebra manual on `^BR` does not describe the field data: neither if the check digit of the GTIN is sent, nor how to send the FNC1. Print the image.
- The text under the bars, as in `QrCodeBarcode`.
- A choice of row height. The rows have the minimum height of the standard; `ModuleSize` scales the symbol.

## Known limit of the tests

ZXing.Net 0.16.9 does not return to numeric mode after an FNC1 either, so it misreads correct symbols with an AI after letters. It also fails to read many stacked layouts. The symbols of Zint are the main test, and ZXing.Net only a second check. No symbol of Zint used here has an FNC1 after letters: the prototype gives the same result with and without that rule. Only one test, with the bits worked out by hand from the rule, covers it. Programs that read barcodes with ZXing.Net can also lose the data after that FNC1. A real scanner must confirm the result before the feature is used on products: PT-11.

## Implementation (2026-12-29)

- As in the plan, with these differences: the element widths are calculated by new code, because the two functions of Zint for them have their own copyright notice, of BSI; a GS that is not needed is removed before the encoding, because it would stop the compression; data over 77 characters is rejected at once.
- All the 166 symbols of Zint in the tests are equal, module by module. A separate review compared the encoders with another port of Zint, in hundreds of thousands of cases, without differences in valid data.
- Tests: 0 failed; 950 passed with .NET Framework, 951 with .NET Standard and 951 with .NET 8.
- Read by a real scanner, from paper, on 2026-12-30, with the AI after letters: PT-11 in [[10-Development/Physical-Tests]]. The types with one row were read on the same day: PT-13.

## Related records

- [[05-Requirements/Change-Requests/CR-009-Implementation-Plan]]
- [[05-Requirements/Change-Requests/CR-010-Order-Of-The-AIs]]
- [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]]
