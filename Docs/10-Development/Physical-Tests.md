---
title: Physical tests
type: test-plan
status: current
updated: 2026-12-30
tags:
  - development
  - tests
---

# Physical tests

Tests that need a **printer that accepts ZPL and a scanner**. The automated tests only compare the ZPL text and read the images; they do not show what a printer does with the ZPL. The first ones were run on 2026-12-30.

## How to run them

1. Send the ZPL of the test to the printer. It is a complete label: the library gives the text between `^FD` and `^FS` (`ZplEncode`), and the rest was added here.
2. Read the printed barcode with a scanner that shows the symbology identifier and the GS character. For GS1-128 the identifier must be `]C1`.
3. Write the result, the date, the kind of printer and its dpi in the table. Do not write the brand, the model or other data that identifies the equipment.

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
- `_1D`, with `^FH`, is the GS character that the text of the library has. Until 2026-12-30 the library gave `>8` there.

```text
^XA^FO50,50^BQN,2,6^FH^FDMA,>8010950600013435210ABC123_1D21SERIAL^FS^XZ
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
- Expected result: the types `Gs1128`, `Gs1QrCode` and `Ean13`, and the values of the labels. The UPC-A gives `Ean13` with 13 digits, or `UpcA` when the program gives that type or the scanner sends 12 digits.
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
- The types with one row are in PT-13.

### PT-12. UPC-E in `BarcodeReading`

- Use a UPC-E with the number `04567840`, or the one of a product. The library does not generate UPC-E, so the barcode has to come from another program.
- Set the scanner to read UPC-E and to send the AIM identifier and the check digit. Give the complete text to `BarcodeReading.Parse`, without a type.
- Expected reading: `]E0` and `04567840` (`UpcE`), `045670000080` (`UpcA`) or `0045670000080` (`Ean13`). In the three, `ToGs1ElementString` gives `(01)00045670000080`.
- Write down which of the three the scanner sends. Wrong if the identifier is another one, or if the check digit is missing.

### PT-13. GS1 DataBar with one row

- Make the four images of the table with `DataBarBarcode`, and set the scanner as in PT-11.
- The third is the most important, for the same reason as in PT-11: ZXing.Net reads only as far as `10ABC`.

| Type | Value | Expected reading |
|---|---|---|
| `Omnidirectional` | `(01)09506000134352` | `]e00109506000134352` |
| `Truncated` | `(01)04006381333931` | `]e00104006381333931` |
| `Expanded` | `(01)09521234567899(10)ABC(21)123456` | `]e0010952123456789910ABC<GS>21123456` |
| `Expanded` | `(01)90614141000015(3103)001750(17)261231` | `]e00190614141000015310300175017261231` |

## Results

| Test | Result | Date | Printer |
|---|---|---|---|
| PT-01 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-02 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-03 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-04 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-05 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-06 | Correct after a correction in the library. With `>8` as the separator, it was read as text: `ABC123>821SERIAL`. With GS it is correct: with this value, sent as the byte 0x1D, and with other values, as the byte and as `_1D` with `^FH` (table below) | 2026-12-30 | ZPL printer, 203 dpi |
| PT-07 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-08 | `Gs1128`, `Gs1QrCode` and `Ean13` correct, with GS. The scanner sends a UPC-A as `]E0` and 12 digits, without the zero at the start: `Parse` without a type gave an error. Corrected in the library on the same day, and read again from paper: it gives `UpcA` | 2026-12-30 | ZPL printer, 203 dpi |
| PT-09 | Correct | 2026-12-30 | ZPL printer, 203 dpi |
| PT-10 | Correct, with the value `P2-B1`: the printer adds the check digit with `Y` | 2026-12-30 | ZPL printer, 203 dpi |
| PT-11 | Correct, the three images | 2026-12-30 | Office printer, 600 dpi, on paper |
| PT-12 | Correct: the scanner sends `]E0` and the 8 digits, `]E004567840`. `Parse` without a type gives `UpcE` and `(01)00045670000080` | 2026-12-30 | Image made with ZXing.Net |
| PT-13 | Correct, the four images, with GS in the third. `Parse` gives `Gs1DataBar` and the right values | 2026-12-30 | Images of the library |

### Separator of a GS1 QR Code

Run on 2026-12-30 with the same printer and scanner, to correct PT-06. The scanner had to give `]Q3`, and GS between the batch and AI 21.

| Separator | Field | Reading |
|---|---|---|
| `_1D` with `^FH` | `^FH^FDMA,>8010950600013435210SEPA_1D21QZ6^FS` | `]Q3010950600013435210SEPA<GS>21QZ6`: correct |
| The byte 0x1D | `^FDMA,>8010950600013435210SEPB<GS>21QZ6^FS` | `]Q3010950600013435210SEPB<GS>21QZ6`: correct |
| `%` | `^FDMA,>8010950600013435210SEPD%21QZ6^FS` | `]Q3010950600013435210SEPD<GS>21QZ6`: the printer gives GS for `%`, so a real `%` in the data would be lost |

`<GS>` is the byte 0x1D. Because of the third one, `ZplEncode` gives an error for `%` in GS1 mode.

### Images on paper

Run on 2026-12-30 with the same scanner and an office printer, at 600 dpi: 29 images, all read with the correct data. They are the linear barcodes, QR Code, GS1 QR Code, GS1 Digital Link and the three of PT-11. They include the long guard bars and the smaller digits of EAN and UPC, the three rotations, and Code 128 with bars of 0.169 mm and 0.127 mm.

Three images had colours: dark blue bars, dark green on light yellow, and black on orange. This printer is black and white, so they were read in greys. The colours were read only on a screen.

### Emulator (not a physical test)

On 2026-12-30 six fields of `^BQ` were drawn by [Labelary](https://labelary.com), an online emulator of ZPL, and read with ZXing.Net. The emulator is not the printer: it gave the same result as the real printer in three known cases, and another one for `%`.

| Field | Labelary | Real printer |
|---|---|---|
| `MA,QuietZone Z-17` | `]Q1`, correct | The same |
| `MA,>8010950600013435210ABC123<GS>21SERIAL` | `]Q3`, with GS | The same |
| `MA,>8010950600013435210ABC123>821SERIAL` | `]Q3`, with `>8` as text | The same |
| `MA,>8010950600013435210SEPD%21QZ6` | `]Q3`, with `%` | GS in place of `%` |
| `MA,Código Z-20 ção`, with `^CI28` | `]Q1`, correct: UTF-8, without ECI. Without `^CI28` the data is the same, so this does not test that command | Not printed |
| `MA,>8abc` | `]Q3` and `abc`: a GS1 QR Code without the `>8`. Since then, the library gives an error for this value | Not printed |

PT-09 and PT-10 are the tests of P-4 and P-2, in [[07-Audits/Follow-Up/Proposed-Findings]].

PT-01 to PT-11 used the same 2D scanner. The labels had other sizes than the ones above, with the same data.
