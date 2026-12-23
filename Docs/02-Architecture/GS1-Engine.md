---
title: GS1 engine
type: architecture
status: current
updated: 2026-12-23
tags:
  - architecture
  - gs1
---

# GS1 engine

How the library validates GS1 data. Origin and decisions: [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]]. How to use it: [[04-Applications/GS1-Guide]]. The rules one by one: [[02-Architecture/GS1-Rules]].

## Parts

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
    DL --> QN[QrCodeBarcode normal QR]
```

- [Gs1SyntaxDictionary.cs](../../Barcoded/Gs1SyntaxDictionary.cs) (internal): reads the official GS1 dictionary, embedded in the DLL without changes, on first use. Syntax or a linter that it does not know throws, so a new dictionary cannot lose a rule without notice.
- [Gs1Linters.cs](../../Barcoded/Gs1Linters.cs) (internal): the content rules, such as check digits and dates.
- [Gs1Validator.cs](../../Barcoded/Gs1Validator.cs) (internal): runs the rules on a list of AIs and values, and reports all the errors.
- [Gs1Validation.cs](../../Barcoded/Gs1Validation.cs) (public): the rule flags, the result and the error codes.
- [Gs1ElementString.cs](../../Barcoded/Gs1ElementString.cs) (public): reads and writes text with parentheses and raw data.
- [Gs1DigitalLink.cs](../../Barcoded/Gs1DigitalLink.cs) (public): reads and writes URIs, and applies the URI rules.

## When the data is checked

- `LinearBarcode` (GS1-128) and `QrCodeBarcode` with `Gs1`: when the image or the ZPL is generated, not in the constructor.
- `Gs1ElementString`: `Validate()`. `ToFnc1String()` also throws when a value is not valid.
- `Gs1DigitalLink`: each value in the constructor and in `Set`; the rules between AIs in `ToString()` and `Parse`.
- Every failure is an `ArgumentException` whose message lists the errors.

## Updating the GS1 rules

1. Replace `Barcoded/gs1-syntax-dictionary.txt` with the new file. The current one is commit `d8d212a56f1c11d50fdd1a43ed6bb5176f64554e`.
2. Run the tests. If a linter is missing, port it to `Gs1Linters.cs`.
3. The comparison with the GS1 vocabulary (`gs1-ai-turtle.tsv`) and the number of AIs in the tests may need the new data.
4. Update the commit in `THIRD-PARTY-NOTICES.txt` and in [[12-References/External-Documentation]], and [[02-Architecture/GS1-Rules]].
