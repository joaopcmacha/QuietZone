---
title: Physical tests
type: test-plan
status: pending
updated: 2026-12-27
tags:
  - development
  - tests
---

# Physical tests

Tests that need a **Zebra printer and a scanner**. The automated tests only compare the ZPL text and read the images; they do not show what a printer does with the ZPL. None of these has been run yet.

## How to run them

1. Send the ZPL of the test to the printer. It is a complete label: the library gives the text between `^FD` and `^FS` (`ZplEncode`), and the rest was added here.
2. Read the printed barcode with a scanner that shows the symbology identifier and the GS character. For GS1-128 the identifier must be `]C1`.
3. Write the result, the date, the printer model and the firmware in the table.

## Tests

### PT-01. GS1-128, ">" in the value

- Value: `(01)09506000134352(10)A>8B`
- Expected reading: GTIN `09506000134352` and batch `A>8B`. Wrong if the batch is `A` followed by other data.

```text
^XA^BY2^FO50,50^BCN,150,N,N,N,N^FD>;>8010950600013435210>6A>08B^FS^XZ
```

### PT-02. GS1-128, separator after a value of variable length

- Value: `(01)09506000134352(10)ABC123(21)SERIAL`
- Expected reading: Batch `ABC123` and serial `SERIAL` as two separate AIs, with GS between them in the raw data.

```text
^XA^BY2^FO50,50^BCN,150,N,N,N,N^FD>;>8010950600013435210>6ABC123>821SERIAL^FS^XZ
```

### PT-03. GS1-128, fixed and variable lengths mixed

- Value: `(01)09506000134352(3103)001250(10)ABC123(17)261231`
- The library gives this data with `Gs1Rules = Gs1Validation.All | Gs1Validation.IgnoreOrder`. By default, AI 17 goes before 10 and there is no separator to test.
- Expected reading: The four AIs with these values.

```text
^XA^BY2^FO50,50^BCN,150,N,N,N,N^FD>;>80109506000134352310300125010>6ABC123>8>517261231^FS^XZ
```

### PT-04. Code 128, ">" in the value

- Value: `A>8B`
- Expected reading: `A>8B`.

```text
^XA^BY2^FO50,50^BCN,150,N,N,N,N^FD>:A>08B^FS^XZ
```

### PT-05. Code 128, "^" and "~" in the value

- Value: `A^B~C`
- Expected reading: `A^B~C`.

```text
^XA^BY2^FO50,50^BCN,150,N,N,N,N^FD>:A><B>=C^FS^XZ
```

### PT-06. GS1 QR Code, FNC1 and separator (Link-OS 6.6 or later)

- Value: `(01)09506000134352(10)ABC123(21)SERIAL`
- Expected reading: The three AIs, and the scanner reports GS1 QR Code (`]Q3`), not a normal QR Code (`]Q1`).

```text
^XA^FO50,50^BQN,2,6^FDMA,>8010950600013435210ABC123>821SERIAL^FS^XZ
```

### PT-07. EAN-13, first digit

- Value: `590123412345`
- Expected reading: `5901234123457`. Wrong if it starts with `0`.

```text
^XA^BY3^FO50,50^BEN,150,Y,N^FD590123412345^FS^XZ
```

### PT-08. The text of a real scanner in `BarcodeReading`

- Use the labels of PT-02 (GS1-128), PT-06 (GS1 QR Code) and PT-07 (EAN-13), and a UPC-A. Set the scanner to send the AIM identifier and the GS character.
- Give the complete text to `BarcodeReading.Parse`, without changing it.
- Expected result: the types `Gs1128`, `Gs1QrCode` and `Ean13`, and the values of the labels. The UPC-A gives `Ean13` with 13 digits, or `UpcA` when the program gives that type.
- Write down if the scanner sends another character in place of GS, or a UPC-A without the zero at the start.

### PT-09. Code 128, control character

- Value: `Ab`, the control character U+0001 (SOH) and `x`, in `Code128ABC`
- Expected reading: four characters, `A`, `b`, U+0001 and `x`. Wrong if the reading has the digits `65`, or if nothing is printed.
- The scanner must show or send control characters. The data uses the pairs of digits of subset A (manual of Zebra, page 99): `65` is U+0001.

```text
^XA^BY2^FO50,50^BCN,150,N,N,N,N^FD>:Ab>765>6x^FS^XZ
```

### PT-10. Code 39 with check digit

- Value: `ABC-123`, in `Code39C`. The printer calculates the check digit, because the second parameter of `^B3` is `Y`.
- Expected reading: `ABC-123W` when the scanner does not check the digit, or sends it; `ABC-123` when it checks the digit and removes it. Wrong if there is no `W` with the check turned off in the scanner.

```text
^XA^BY2^FO50,50^B3N,Y,150,N,N^FDABC-123^FS^XZ
```

### PT-11. GS1 DataBar

- Print the three images without changing their scale, 1 pixel of the image for whole dots of the printer. There is no ZPL for this barcode.
- Values: `(01)09506000134352` in `Stacked` and in `StackedOmnidirectional`, and `(01)09506000134352(10)ABC(21)123456` in `ExpandedStacked`.
- Set the scanner to read GS1 DataBar, stacked included, and to send the AIM identifier and the GS character.
- Expected reading: `]e0` and `0109506000134352` in the first two; `]e0`, `0109506000134352`, `10ABC`, GS and `21123456` in the third.
- The third is the most important: ZXing.Net cannot check it, because it does not follow the rule of the standard for an AI after letters.

## Results

| Test | Result | Date | Printer and firmware |
|---|---|---|---|
| PT-01 | Pending | | |
| PT-02 | Pending | | |
| PT-03 | Pending | | |
| PT-04 | Pending | | |
| PT-05 | Pending | | |
| PT-06 | Pending | | |
| PT-07 | Pending | | |
| PT-08 | Pending | | |
| PT-09 | Pending | | |
| PT-10 | Pending | | |
| PT-11 | Pending | | |

PT-09 and PT-10 are the tests of P-4 and P-2, in [[07-Audits/Follow-Up/Proposed-Findings]].
