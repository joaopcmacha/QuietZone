---
id: CR-010
title: Encode the AIs in the order that GS1 recommends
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
---

# CR-010: encode the AIs in the order that GS1 recommends

## Origin and approval

Requested by the user on 2026-12-29:

- By default, the AIs follow the recommended order, whatever the order given.
- A flag, similar to the relaxed mode, lets the user generate the barcode with a specific order.
- The flag says to ignore the recommended order, and the relaxed mode includes it: who wants the relaxed mode probably wants the order ignored too.

The rest is proposed by the assistant. Approval status: approved by the user on 2026-12-29.

## Description

New flag `Gs1Validation.IgnoreOrder = 16`: the AIs keep the order given. It is not in `All`, and `Relaxed` becomes `Format | Linters | IgnoreOrder`. It is used by the property `Gs1Rules` of `LinearBarcode` (GS1-128), `QrCodeBarcode` (GS1 QR Code) and `DataBarBarcode` (CR-009):

| `Gs1Rules` | Rules between AIs | Order |
|---|---|---|
| `All` (default) | Yes | Recommended |
| `All \| IgnoreOrder` | Yes | As given |
| `Relaxed` | No | As given, as today |
| `Relaxed & ~IgnoreOrder` | No | Recommended |

The recommended order. AIs of the same group keep the order given:

| Group | AIs | Reason (General Specifications 26.0) |
|---|---|---|
| 1 | 235 | The TPX SHALL be encoded before the GTIN (3.5.4) |
| 2 | 01 | The key SHOULD appear before the attributes (3.1); mandatory in DataBar Expanded (5.5.2.3.3) |
| 3 | 00, 02 and 03 | The key before the attributes (3.1) |
| 4 | The others of predefined length, such as 11, 17 and 3103 | They SHOULD appear together before the others (7.8.6.3) |
| 5 | The others, such as 10 and 21 | |

- With `(01)09506000134352(10)ABC123(17)261231`, the barcode has `(01)09506000134352(17)261231(10)ABC123`. It has one separator less, which also counts for the limit of 48 characters of GS1-128.
- The image, the vectors, the ZPL and the text under the bars have the same order. A scanner sends the data in that order.
- `ValueToEncode` keeps the text given.
- Raw data that is already in order is encoded as it is, as today.

## What does not change

- `Gs1ElementString`: `Elements`, `ToString` and `ToFnc1String` keep the order of the data.
- `Gs1ElementString.Validate`: an order that is not the recommended one is not an error.
- GS1 Digital Link, which has its own order.

## Impact

- The default changes barcodes that are generated today, when their AIs are not in this order. A system that reads the AIs by position, and not by AI, needs `All | IgnoreOrder`.
- Tried on 2026-12-29 in a copy outside the repository, on .NET 8 only: 732 of 735 tests passed. The three that failed expect AI 10 before 17, the order that this request changes.

- `Relaxed` changes from 3 to 35. A program that uses `Format | Linters`, that stored the number 3, or that is not compiled again with the new DLL, gets the recommended order.
- AI 235 as the only AI of variable length needs a separator when it goes first, which counts for the 48 characters of GS1-128.
- PT-03 of [[10-Development/Physical-Tests]] needs `IgnoreOrder`.

## Implementation

Branch `feature/databar`, the same as CR-009, as the user decided. Constraints: those of the CR-009 plan (CRLF, BOM, commits only with authorization).

**Files**

- Modify: `QuietZone.BarcodeCore/Gs1Validation.cs`, `QuietZone.BarcodeCore/Gs1ElementString.cs` (`ToValidData`), the XML comments of `Gs1Rules` in `QuietZone/LinearBarcode.cs` and `QuietZone/QrCodeBarcode.cs`, `README.md`
- Test: `QuietZone.Tests/Gs1ElementStringTests.cs`, `QuietZone.Tests/Gs1128Tests.cs`
- Not committed: `Docs/04-Applications/GS1-Guide.md`, `Docs/02-Architecture/GS1-Engine.md`

- [ ] **Step 1: write the failing tests**, `ToValidData(text, rules)`. `<GS>` is `(char)29`:

| Text | Rules | Expected |
|---|---|---|
| `(10)ABC123(17)261231(01)09506000134352` | `All` | `01095060001343521726123110ABC123` |
| the same, raw: `10ABC123<GS>172612310109506000134352` | `All` | the same |
| `(10)ABC123(17)261231(01)09506000134352` | `All \| IgnoreOrder` | `10ABC123<GS>172612310109506000134352` |
| the same | `Relaxed` | `10ABC123<GS>172612310109506000134352` |
| `(21)1(10)A(01)09506000134352` | `All` | `0109506000134352211<GS>10A` |
| `(01)09506000134352(235)1AB1xyz` | `All` | `2351AB1xyz<GS>0109506000134352` |
| `(37)24(02)09506000134352(00)106141411234567897` | `Relaxed & ~IgnoreOrder` | `0209506000134352001061414112345678973724` |
| raw `0109506000134352<GS>10A` (already in order) | `All` | the same text |

Also: the images of a GS1-128 and of a GS1 QR Code are the same for the two orders with `All`, and different with `All | IgnoreOrder`.

- [ ] **Step 2:** run `dotnet test QuietZone.Tests -f net8.0 --filter "Gs1ElementStringTests|Gs1128Tests"`. Expected: it does not compile, `IgnoreOrder` does not exist.
- [ ] **Step 3:** add the flag, and put it in `Relaxed`. The XML comment of `All` says that it has every rule, and that `IgnoreOrder` is not a rule. In `ToValidData`, after the validation and without `IgnoreOrder`, sort with one `OrderBy` (it keeps the order of equal elements) by group. Groups 4 and 5 come from `Gs1AiDefinition.FixedLength`. When nothing moves, return what is returned today.
- [ ] **Step 4:** the three tests that expect AI 10 before 17 (`Gs1_qr_reads_back_as_the_same_elements`, `Both_forms_give_the_same_barcode_and_read_back` and `Human_readable_line_shows_the_ais_in_parentheses_and_follows_the_value`) use data in the recommended order. No other expected value changes.
- [ ] **Step 5:** run `dotnet test QuietZone.sln -c Release`. Expected: 0 failed.
- [ ] **Step 6:** in the README and the guide, explain the order and show `Gs1Rules = Gs1Validation.All | Gs1Validation.IgnoreOrder`.
- [ ] **Step 7:** ask to commit: `Encode the AIs in the order that GS1 recommends`

The test application does not change: its list of rules has `All` and `Relaxed`, so `Relaxed` keeps the order given.

## Related records

- [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link]]
- [[05-Requirements/Change-Requests/CR-009-GS1-DataBar]]
