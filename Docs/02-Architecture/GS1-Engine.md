---
title: GS1 engine
type: architecture
status: current
updated: 2026-12-30
tags:
  - architecture
  - gs1
---

# GS1 engine

How the library validates GS1 data. Origin and decisions: [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]]. How to use it: [[04-Applications/GS1-Guide]]. The rules one by one: [[02-Architecture/GS1-Rules]].

## Parts

The engine is in the project [QuietZone.BarcodeCore](../../QuietZone.BarcodeCore/QuietZone.BarcodeCore.csproj), which does not depend on the rest of the library. `LinearBarcode`, `QrCodeBarcode` and `DataBarBarcode` are in `QuietZone`, which references it.

```mermaid
flowchart LR
    T["Text: (01)... or raw with GS"] --> ES[Gs1ElementString]
    U[Digital Link URI] --> DL[Gs1DigitalLink]
    ES -->|ToDigitalLink| DL
    ES --> V[Gs1Validator]
    DL --> V
    V --> D[Gs1SyntaxDictionary]
    V --> L[Gs1Linters]
    ES --> LB[LinearBarcode GS1-128]
    ES --> QR[QrCodeBarcode GS1 QR]
    ES --> DB[DataBarBarcode]
    DL --> QN[QrCodeBarcode normal QR]
```

- [Gs1SyntaxDictionary.cs](../../QuietZone.BarcodeCore/Gs1SyntaxDictionary.cs) (internal): reads the official GS1 dictionary, embedded in `QuietZone.BarcodeCore.dll` without changes, on first use. Syntax or a linter that it does not know throws, so a new dictionary cannot lose a rule without notice.
- [Gs1Linters.cs](../../QuietZone.BarcodeCore/Gs1Linters.cs) (internal): the content rules, such as check digits and dates.
- [Gs1Validator.cs](../../QuietZone.BarcodeCore/Gs1Validator.cs) (internal): runs the rules on a list of AIs and values, and reports all the errors.
- [Gs1Validation.cs](../../QuietZone.BarcodeCore/Gs1Validation.cs) (public): the rule flags, the result and the error codes.
- [Gs1ElementString.cs](../../QuietZone.BarcodeCore/Gs1ElementString.cs) (public): reads and writes text with parentheses and raw data, and finds, replaces and removes values. `Gs` (the separator character) and `ToValidData` (checks a text and returns the raw data to encode, in the recommended order unless the rules have `IgnoreOrder`) are public, because `QuietZone` uses them.
- [Gs1Ai.cs](../../QuietZone.BarcodeCore/Gs1Ai.cs) (public): an enum with a name for each AI. AIs that only differ in the number of decimal places are one member, so 232 names cover the 541 AIs. A test compares it with the dictionary.
- [Gs1TypedValue.cs](../../QuietZone.BarcodeCore/Gs1TypedValue.cs) (internal): converts the values to and from `decimal`, `int`, `DateTime`, [Gs1Amount](../../QuietZone.BarcodeCore/Gs1Amount.cs) and [Gs1DateRange](../../QuietZone.BarcodeCore/Gs1DateRange.cs). The type of each AI comes from the dictionary when it can: a new AI with a date rule is read as a date without new code.
- [Gs1DigitalLink.cs](../../QuietZone.BarcodeCore/Gs1DigitalLink.cs) (public): reads and writes URIs, applies the URI rules, and gives the data as an element string.
- [BarcodeReading.cs](../../QuietZone.BarcodeCore/BarcodeReading.cs) and [BarcodeType.cs](../../QuietZone.BarcodeCore/BarcodeType.cs) (public): the text of a scanner, for GS1 and for other symbologies. The table of AIM identifiers is in `BarcodeReading.cs`. The GS1 data uses the classes above.

## When the data is checked

- `LinearBarcode` (GS1-128), `QrCodeBarcode` with `Gs1`, and `DataBarBarcode`: when the image or the ZPL is generated, not in the constructor.
- `Gs1ElementString`: `Validate()`. The `Get` and `Set` methods with a .NET type check their own value. `ToFnc1String()` also throws when a value is not valid.
- `Gs1DigitalLink`: each value in the constructor and in `Set`; the rules between AIs in `ToString()` and `Parse`.
- `BarcodeReading`: in `Parse`, with the rules of the type. The rules between AIs are not checked.
- Every failure is an `ArgumentException` whose message lists the errors. `Exception.Data["QuietZone.Error"]` has the name of the first one.
- The texts are in `Messages.resx` and `Messages.pt.resx`. [Message.cs](../../QuietZone.BarcodeCore/Message.cs) chooses the language and creates the exceptions; `QuietZone` compiles the same file with its own texts.

## Updating the GS1 rules

1. Replace `QuietZone.BarcodeCore/gs1-syntax-dictionary.txt` with the new file. The current one is commit `d8d212a56f1c11d50fdd1a43ed6bb5176f64554e`.
2. Run the tests. If a linter is missing, port it to `Gs1Linters.cs`. If an AI is missing, add it to `Gs1Ai.cs`.
3. The comparison with the GS1 vocabulary (`gs1-ai-turtle.tsv`) and the number of AIs in the tests may need the new data.
4. Update the commit in `THIRD-PARTY-NOTICES.txt` and in [[12-References/External-Documentation]], and [[02-Architecture/GS1-Rules]].
