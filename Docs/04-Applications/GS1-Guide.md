---
title: GS1 usage guide
type: guide
status: current
updated: 2026-12-30
tags:
  - application
  - gs1
---

# GS1 usage guide

How to make GS1 barcodes with the library. `using QuietZone;` is assumed. To make barcodes, reference the project `QuietZone`. To only read, check or write GS1 data (`Gs1ElementString`, `Gs1DigitalLink`), the project `QuietZone.BarcodeCore` is enough. The examples were compiled and run on 2026-12-23, and the comment after each `Console.WriteLine` is what it prints.

## Which barcode

| Barcode | Class | Content |
|---|---|---|
| GS1-128 | `LinearBarcode`, `Symbology.GS1128` | AIs, at most 48 characters |
| GS1 QR Code | `QrCodeBarcode.FromElementString` | AIs, without the limit of 48 |
| QR Code with GS1 Digital Link | `QrCodeBarcode.FromDigitalLink` | A web address with the AIs, which a phone can open |
| GS1 DataBar | `DataBarBarcode` | Only a GTIN, or any AIs in the Expanded types |

## GS1-128

```C#
var gs1128 = new LinearBarcode("(01)09506000134352(10)ABC123", Symbology.GS1128);
gs1128.SaveImageToFile("gs1-128.png", ImageFormat.Png);
Console.WriteLine(gs1128.ZplEncode);   // >;>8010950600013435210>6ABC123
```

The text under the bars shows the AIs in parentheses.

**A GS1-128 holds at most 48 characters** (General Specifications 5.4.4.3). The AIs and the separators count; the parentheses do not. Longer data throws, also with relaxed rules: use two barcodes or a GS1 QR Code. The standard also limits the printed length to 165.10 mm, which the library does not check.

## GS1 QR Code

```C#
var item = new Gs1ElementString()
    .Add("01", "09506000134352")
    .Add("10", "ABC123")
    .Add("17", "261231");
QrCodeBarcode gs1Qr = QrCodeBarcode.FromElementString(item);
gs1Qr.SaveImageToFile("gs1-qr.png", ImageFormat.Png);
Console.WriteLine(item);   // (01)09506000134352(10)ABC123(17)261231
```

`Gs1ElementString.Parse` reads the same thing from a text, with parentheses or raw (without parentheses, with the GS character, `(char)29`, after each value of variable length). In a text with parentheses, a "(" that belongs to a value is written `\(`.

## GS1 DataBar

| `DataBarType` | Content | Modules, width x height |
|---|---|---|
| `Omnidirectional` | GTIN | 96 x 33 |
| `Truncated` | GTIN | 96 x 13 |
| `Stacked` | GTIN | 50 x 13 |
| `StackedOmnidirectional` | GTIN | 50 x 69 |
| `Expanded` | Any AIs, up to 74 digits (with a GTIN) or 41 characters with letters, AIs included | 102 to 543 x 34 |
| `ExpandedStacked` | The same | Rows of 34, with 3 modules between them |

- `Truncated` and `Stacked` are too low for the scanners of a point of sale.
- `SegmentsPerRow` (2 to 20, even; 4 by default) sets the maximum width of `ExpandedStacked`: 53 modules with 2, 102 with 4, and 49 more for each other 2.
- When the GTIN starts with 9 (variable measure), a weight (310n or 320n) or a price (392n or 393n) goes right after it, where the standard compresses it.
- There is no blank margin, because this barcode does not need one, no text and no ZPL.

## Order of the AIs

GS1-128, GS1 QR Code and GS1 DataBar have the AIs in the order that GS1 recommends, whatever the order given: 235 (tobacco), 01, then 00, 02 and 03, then the others of predefined length, such as 17, and the rest at the end, such as 10. The barcode of `(01)09506000134352(10)ABC123(17)261231` has the date before the batch, and a scanner sends it like that. `ValueToEncode` and `Gs1ElementString` keep the order given.

To keep the order given in the barcode, for example for a system that reads the AIs by position:

```C#
var asGiven = new LinearBarcode("(10)ABC123(01)09506000134352", Symbology.GS1128) { Gs1Rules = Gs1Validation.All | Gs1Validation.IgnoreOrder };
```

`Gs1Validation.Relaxed` includes `IgnoreOrder`. For relaxed rules in the recommended order, use `Gs1Validation.Relaxed & ~Gs1Validation.IgnoreOrder`.

## Read and change data

```C#
if (Gs1ElementString.TryParse("(01)09506000134352(3103)001500(10)ABC123", out Gs1ElementString data, out string error))
{
    Console.WriteLine(data.GetValue(Gs1Ai.BatchLot));     // ABC123
    Console.WriteLine(data.GetValue("10"));               // ABC123
    Console.WriteLine(data.Has(Gs1Ai.ExpirationDate));    // False
    Console.WriteLine(data.Has(Gs1Ai.NetWeightKg));       // True

    data.Set(Gs1Ai.BatchLot, "NEW").Set(Gs1Ai.SerialNumber, "S1").Remove(Gs1Ai.NetWeightKg);
    Console.WriteLine(data);                              // (01)09506000134352(10)NEW(21)S1
}
```

- An AI is given as text (`"10"`) or with the enum `Gs1Ai` (`Gs1Ai.BatchLot`). The number of each member is the AI, and its comment says what it means. `Add` only receives text.
- `GetValue` gives `null` when the AI is not present, and an error when it is repeated with different values. This happens only in data that was read, with `Parse` or from a scanner: it keeps every value, so that `Validate` can report them.
- `Set` replaces the value in the same position, or adds the AI at the end. It leaves only one when the AI is repeated. `Add` does the same, except that a 3102 is an error when there is a 3103.
- `Set` and `Add` fill a GTIN of 8, 12 or 13 digits with zeros to 14 (AI 03: 12 or 13).
- The last digit of some AIs is the number of decimal places: 3103 is a net weight in kilograms with three. `Gs1Ai.NetWeightKg` and `"310n"` mean any of them in `Has` and `Remove`. `GetValue`, `Set` and `Add` need the exact one, such as `"3103"`. `Set("3102", ...)` replaces a 3103, because an item has only one net weight. `Add("3102", ...)` throws an `ArgumentException` in that case, and the data does not change.
- `Set` and `Add` do not check the other rules, such as the check digit or 01 together with 37. They are checked by `Validate()` and when the data is encoded.

## Values as numbers and dates

```C#
var box = Gs1ElementString.Parse("(01)09506000134352(3103)001500(17)260200(3912)9781230");
Console.WriteLine(box.GetDecimal(Gs1Ai.NetWeightKg) == 1.5m);    // True
Console.WriteLine(box.GetDate(Gs1Ai.ExpirationDate) == new DateTime(2026, 2, 28));   // True: day 00 is the last day of the month
Gs1Amount? amount = box.GetAmount(Gs1Ai.AmountPayableWithCurrency);
Console.WriteLine(amount?.Value == 12.30m);                      // True
Console.WriteLine(amount?.Currency);                             // 978
Console.WriteLine(box.GetDate(Gs1Ai.ProductionDate) == null);    // True
```

| Method | Gives | AIs |
|---|---|---|
| `GetDecimal` | `decimal` | Measures (31nn to 36nn), 390n, 392n, 394n, 395n, temperatures (4330 to 4333) |
| `GetAmount` | `Gs1Amount`: value and currency | 391n, 393n |
| `GetInt32` | `int` | 30, 37 |
| `GetDate` | `DateTime` without the time | 11, 12, 13, 15, 16, 17, 4326, 7006, 7250, and the AIs of `GetDateTime` |
| `GetDateTime` | `DateTime` | 4324, 4325, 7003, 7011, 7251, 8008 |
| `GetDateRange` | `Gs1DateRange`: start and end | 7007 |

- All give `null` when the AI is not present. `GetDateTime` also gives `null` when the value has no time; `GetDate` gives the date.
- An invalid value, or an AI that does not have the type, throws an `ArgumentException`. For the wrong type, the message says which method to use.
- The number of decimal places is kept: `(3103)001500` is `1.500`.
- A year of two digits is between 49 years before the current year and 50 years after it.
- The times are local times. The standard does not give a time zone.

Each method has a `Set` that writes the value:

```C#
box.SetDecimal(Gs1Ai.NetWeightKg, 12.5m, 2)          // 2 decimal places: AI 3102, the same as SetDecimal("3102", 12.5m)
   .SetDate(Gs1Ai.ExpirationDate, new DateTime(2027, 1, 31))
   .SetAmount(Gs1Ai.AmountPayableWithCurrency, 9.99m, "978", 2);
Console.WriteLine(box);   // (01)09506000134352(3102)001250(17)270131(3912)978999
```

- The value goes in the same position, or at the end when the AI is not present, as with `Set`.
- The value is checked immediately. Nothing is rounded or cut: a value that does not fit throws an `ArgumentException`, and the data does not change.
- `SetDate` writes "no time" in 4324, 4325 and 7011. 7003, 7251 and 8008 need a time: use `SetDateTime`.
- `SetDateTime` writes hours and minutes, and also seconds in 8008. More precision is an error.
- `SetDate` always writes the real day. To write day 00, use `Set` with text.

## Read what a scanner sends

`BarcodeReading` receives the text of a scanner. It is not only for GS1.

```C#
BarcodeReading reading = BarcodeReading.Parse("]C1010950600013435231030015001726020010ABC\r\n");
Console.WriteLine(reading.Type);                          // Gs1128
Console.WriteLine(reading.GetValue(Gs1Ai.BatchLot));      // ABC
Console.WriteLine(reading.Has(Gs1Ai.SerialNumber));       // False

BarcodeReading ean = BarcodeReading.Parse("4006381333931", BarcodeType.Ean13);
Console.WriteLine(ean.Text);                              // 4006381333931
Console.WriteLine(ean.ToGs1ElementString());              // (01)04006381333931

BarcodeReading guess = BarcodeReading.Parse("4006381333931");
Console.WriteLine(guess.Type + " " + guess.IsDeduced);    // Ean13 True
```

- **Set the scanner to send the AIM identifier**, the three characters such as `]C1` at the start. It says which barcode was read. Without it, the program can give the `BarcodeType`. The identifiers are in [[12-References/AIM-Identifiers]].
- **Without both, the type is deduced and `IsDeduced` is `true`.** It is the most likely type, not a certain one. When the data proves nothing, such as `ABC123`, it is an error. Do not use a deduced type for something important without another check.
- What is deduced: a web address is `QrCode`; 13, 12, 14 or 8 digits with a correct check digit are `Ean13`, `UpcA`, `Itf14`, `Ean8` or `UpcE`; valid AIs with a GS character, a check digit or a date are `Gs1128`. GS1 DataMatrix and GS1 QR Code send the same text as GS1-128, so they also give `Gs1128`.
- When the text has an identifier and the program gives a type, they must agree. `]E0` is the same for EAN-13, UPC-A and UPC-E, so the result is `Ean13` unless the program gives another type. With 12 digits the result is `UpcA`: some scanners send a UPC-A without the zero at the start. With 8 digits it is `UpcE`.
- `Text` is the data as it was sent, without the identifier and the CR, LF or Tab at the end.
- `Has`, `GetValue`, `GetDecimal`, `GetDate` and the others work as in `Gs1ElementString`. They answer for the GS1 barcodes and for a QR Code or Data Matrix with a GS1 Digital Link. In the other barcodes, `Has` is `false` and the others give `null`.
- `ToGs1ElementString` gives a copy of the GS1 data, to change it or write it again. An EAN, a UPC or an ITF-14 gives AI 01. It is an error in a barcode without GS1 data, and for numbers that are not GTINs: internal use, refunds and coupons.
- The check digits, dates and characters are checked. The rules between AIs are not, because the AIs of one item can be in different barcodes: join them with `Add` and call `Validate`. `Add` replaces the value of an AI that is already there. If two barcodes can have different values, such as two batches, compare with `GetValue` first: `Validate` only sees the last one.

## GS1 Digital Link

```C#
var link = Gs1DigitalLink.ForGtin("9506000134352", "https://example.com").Set("lot", "ABC123").Set("17", "261231");
QrCodeBarcode.FromDigitalLink(link).SaveImageToFile("digital-link.png", ImageFormat.Png);
Console.WriteLine(link);   // https://example.com/01/09506000134352/10/ABC123?17=261231

Console.WriteLine(item.ToDigitalLink());   // https://id.gs1.org/01/09506000134352/10/ABC123?17=261231

Gs1DigitalLink read = Gs1DigitalLink.Parse("https://example.com/01/09506000134352?17=261231");
Console.WriteLine(read.KeyAi + " " + read.KeyValue);   // 01 09506000134352
```

- Do not turn on `QrCodeBarcode.Gs1` for a Digital Link: it is a normal QR Code with a web address.
- The keys are 00, 01, 253, 255, 401, 402, 414, 415, 417, 8003, 8004, 8006, 8010, 8013, 8017 and 8018.
- `SetExtension` adds a parameter that is not an AI. Its name cannot be `lot`, `exp` or `expdt`, which are short names of AIs. Other short names, such as `ser`, are AIs only in the path: in `?ser=X1` it is a free parameter.
- `Set` follows the rules of `Gs1ElementString.Set`: it replaces the value of an AI that is already there, a 3102 replaces a 3103, and a short GTIN is filled with zeros. The difference is that it checks the format and the content of the value immediately, because only some AIs can be in the URI of each key.
- In `Parse`, an AI that is repeated in the URI keeps the last value. The key is the exception: with two values, it is an error. A URI with both 3103 and 3102 is an error too.
- `Domain` cannot have spaces, backslashes, control characters, a query, a fragment or bad percent-encoding.
- Compressed URIs are not supported, and the error says so.
- `ToGs1ElementString` gives the data of a link. The domain and the parameters that are not AIs are left out. To change a link that was read:

```C#
Gs1ElementString change = read.ToGs1ElementString().Set(Gs1Ai.BatchLot, "NEW");
Console.WriteLine(change);                             // (01)09506000134352(17)261231(10)NEW
Console.WriteLine(change.ToDigitalLink(read.Domain));  // https://example.com/01/09506000134352/10/NEW?17=261231
```

## Rules: all or relaxed

By default all the GS1 rules apply. For internal labels, `Gs1Validation.Relaxed` turns off the rules between AIs and the rules of the URI. The format and the content of each value, such as the check digit, are always checked.

```C#
var batch = Gs1ElementString.Parse("(10)ABC123");
foreach (Gs1Error error in batch.Validate().Errors)
    Console.WriteLine(error);   // AI 10: This AI must be used together with 01, or 02, or 03, or 8006, or 8026.
Console.WriteLine(batch.Validate(Gs1Validation.Relaxed).IsValid);   // True

var internalLabel = new LinearBarcode("(10)ABC123", Symbology.GS1128) { Gs1Rules = Gs1Validation.Relaxed };
Console.WriteLine(internalLabel.ZplEncode);   // >:>810ABC123
Console.WriteLine(batch.ToDigitalLink(validation: Gs1Validation.Relaxed));   // https://id.gs1.org/10/ABC123
```

`QrCodeBarcode` and `DataBarBarcode` have the same `Gs1Rules` property. Relaxed mode also keeps the order given, and accepts an AI repeated with different values. `ToDigitalLink` gives an error for such data in every mode, because a URI cannot hold both values.

## Errors

Invalid data throws `ArgumentException` when the barcode is generated, not in the constructor. To check first, use `Validate()`, which gives a list of `Gs1Error` (`Ai`, `Code`, `Message`), or `Gs1DigitalLink.TryParse`.

```C#
try { new LinearBarcode("(01)09506000134353", Symbology.GS1128).SaveImageToFile("x.png", ImageFormat.Png); }
catch (ArgumentException e) { Console.WriteLine(e.Message); }   // Invalid GS1 data. AI 01: The numeric check digit is incorrect. (csum)
```

## Printing with ZPL

`ZplEncode` gives only the text of the `^FD` field; the caller writes the rest of the label ([[02-Architecture/ZPL-Output]]). GS1 QR Code by ZPL needs Link-OS 6.6 or later, and its text has the GS character (0x1D) between the AIs: send it as it is, or as text in a field with `^FH`. For that, first replace each `_` with `_5F`, and then each GS with `_1D`: the printer reads `_` and two hexadecimal digits, such as `_10` in a batch, as one byte. A value with `%` is an error. Tested on one printer on 2026-12-30: [[10-Development/Physical-Tests]].
