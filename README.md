![QuietZone icon](https://raw.githubusercontent.com/joaopcmacha/QuietZone/master/Icons/quietzone-color-dark.png)
# QuietZone

A C#/.NET library that generates barcodes: linear barcodes, QR Codes and the GS1 barcodes used on products and logistics labels. It gives you an image (PNG or JPEG), the bars as vectors, or the data for a Zebra printer (ZPL).

GS1 data is checked with the official GS1 dictionary of Application Identifiers (AIs) before it is encoded, so a wrong check digit, date or combination of AIs gives an error instead of a bad label.

Based on the [original code](https://github.com/brettreynolds/Barcoded-dotNet-Framework) (Barcoded) by Brett Reynolds. Modified since June 2025 by Joao Machaqueiro: moved to .NET 8 and SkiaSharp, with QR Codes and GS1 validation added. Until December 2026 this version was also called Barcoded.

## Barcodes

| Barcode | Create with |
|---|---|
| Code 128 (subsets A, B and C) | `Symbology.Code128BAC`, `Code128ABC`, `Code128AB`, `Code128BA` |
| Code 39 (standard and full ASCII, with or without check digit) | `Symbology.Code39`, `Code39Full`, `Code39C`, `Code39FullC` |
| Interleaved 2 of 5 (with or without check digit) | `Symbology.I2of5`, `I2of5C` |
| EAN-13, EAN-8, UPC-A | `Symbology.Ean13`, `Ean8`, `UpcA` |
| GS1-128 | `Symbology.GS1128` |
| QR Code | `QrCodeBarcode` |
| GS1 QR Code | `QrCodeBarcode.FromElementString` |
| QR Code with GS1 Digital Link | `QrCodeBarcode.FromDigitalLink` |
| GS1 DataBar: Omnidirectional, Truncated, Stacked, Stacked Omnidirectional, Expanded, Expanded Stacked | `DataBarBarcode` |

## Install

The library has two projects. Add a reference to the one you need:

| A program that needs to | References | Receives |
|---|---|---|
| Read, check or write GS1 data | `QuietZone.BarcodeCore/QuietZone.BarcodeCore.csproj` | `QuietZone.BarcodeCore.dll` |
| Generate images or ZPL | `QuietZone/QuietZone.csproj` | `QuietZone.dll`, `QuietZone.BarcodeCore.dll`, SkiaSharp |
| Do both | `QuietZone/QuietZone.csproj` | The same as the row above |

Both target .NET 8, .NET Standard 2.0 and .NET Framework 4.6.2 and use the namespace `QuietZone`. SkiaSharp is a package of `QuietZone` only; `QuietZone.BarcodeCore` has no dependencies. If you reference the DLL files directly, `QuietZone.dll` also needs `QuietZone.BarcodeCore.dll`.

`QuietZone` works with SkiaSharp 3.119.0 and with SkiaSharp 4.x: the tests run with 3.119.0 and with the latest 4.x. Your program receives 3.119.0 if it does not choose a version. To use 4.x, add the package `SkiaSharp` to your program in the version that you want. On .NET Framework, that also needs a binding redirect for `SkiaSharp`, which Visual Studio and `dotnet build` create by themselves for SDK-style programs (`.exe`).

On Linux, a program that generates images also needs the package `SkiaSharp.NativeAssets.Linux`, in the same version as SkiaSharp: SkiaSharp brings its native files only for Windows, macOS and mobile systems. That package uses the system library fontconfig (`libfontconfig1` in Ubuntu). A font that is not installed, such as Arial, is replaced by another one, so the text can look different; the bars are the same as on Windows.

## Usage

```C#
using QuietZone;

var barcode = new LinearBarcode("SomeValue", Symbology.Code128BAC);
barcode.Encoder.Dpi = 300;
barcode.Encoder.BarcodeHeight = 200;
barcode.SaveImageToFile("code128.png", ImageFormat.Png);

var qr = new QrCodeBarcode("https://example.com") { ModuleSize = 6 };
qr.SaveImageToFile("qr.png", ImageFormat.Png);
```

### GS1

```C#
// GS1-128
var gs1 = new LinearBarcode("(01)09506000134352(10)ABC123", Symbology.GS1128);
gs1.SaveImageToFile("gs1-128.png", ImageFormat.Png);

// The same data in a GS1 QR Code, and as a web address (GS1 Digital Link)
var data = Gs1ElementString.Parse("(01)09506000134352(10)ABC123(17)261231");
QrCodeBarcode.FromElementString(data).SaveImageToFile("gs1-qr.png", ImageFormat.Png);
QrCodeBarcode.FromDigitalLink(data.ToDigitalLink("https://example.com")).SaveImageToFile("digital-link.png", ImageFormat.Png);
Console.WriteLine(data.ToDigitalLink("https://example.com"));   // https://example.com/01/09506000134352/10/ABC123?17=261231
```

> **A GS1-128 holds at most 48 characters.** This is a limit of the GS1 standard. The AIs and the separators count, the parentheses do not. Longer data gives an error: use two barcodes or a GS1 QR Code, which does not have this limit.

The AIs are encoded in the order that GS1 recommends, whatever the order given: the GTIN first, then the AIs of predefined length, such as the date, and the others at the end, such as the batch. A scanner sends them in that order. To keep the order given, use `Gs1Rules = Gs1Validation.All | Gs1Validation.IgnoreOrder`.

### GS1 DataBar

```C#
// Only a GTIN, in two rows: 50 x 13 modules
var small = new DataBarBarcode("(01)09506000134352", DataBarType.Stacked);
small.SaveImageToFile("databar.png", ImageFormat.Png);

// GTIN, weight and date, in rows of 4 segments. SegmentsPerRow is an even number, from 2 to 20
var fresh = new DataBarBarcode("(01)90614141000015(3103)001750(17)261231", DataBarType.ExpandedStacked) { SegmentsPerRow = 4 };
fresh.SaveImageToFile("databar-expanded.png", ImageFormat.Png);
```

`Omnidirectional`, `Truncated`, `Stacked` and `StackedOmnidirectional` hold only a GTIN; `Expanded` and `ExpandedStacked` hold any AIs, up to 74 digits (with a GTIN) or 41 characters with letters, AIs included. `ModuleSize` is the pixels of each module, as in a QR Code. There is no text under the bars and no ZPL: print the image. The six types were read by a real scanner.

### Read and change GS1 data

Data that was read can be asked for a value and changed. An AI is given as text or by name:

```C#
Console.WriteLine(data.GetValue(Gs1Ai.BatchLot));   // ABC123, the same as data.GetValue("10")
DateTime? expiry = data.GetDate(Gs1Ai.ExpirationDate);   // 2026-12-31
data.Set(Gs1Ai.BatchLot, "NEW").SetDate(Gs1Ai.ExpirationDate, new DateTime(2027, 1, 31));
Console.WriteLine(data);   // (01)09506000134352(10)NEW(17)270131
```

Invalid GS1 data throws an `ArgumentException` when the barcode is generated. For internal labels that do not follow the rules between AIs, set `Gs1Rules = Gs1Validation.Relaxed`, which also keeps the order given; the format and the content of each value are still checked. More examples in the [GS1 guide](https://github.com/joaopcmacha/QuietZone/blob/master/Docs/04-Applications/GS1-Guide.md).

### Reading

`BarcodeReading` receives the text that a scanner sends, and says which barcode it was. It does not communicate with the scanner.

```C#
BarcodeReading reading = BarcodeReading.Parse("]C1010950600013435210ABC123\r\n");
Console.WriteLine(reading.Type);                       // Gs1128
Console.WriteLine(reading.GetValue(Gs1Ai.BatchLot));   // ABC123

BarcodeReading ean = BarcodeReading.Parse("4006381333931", BarcodeType.Ean13);
Console.WriteLine(ean.Text);                           // 4006381333931
```

Set the scanner to send the AIM identifier (`]C1`), or give the `BarcodeType`. Without both, the type is deduced from the data and `IsDeduced` is `true`: it is the most likely type, not a certain one. When it cannot be deduced, it is an error.

### Options of linear barcodes

```C#
barcode.Encoder.HumanReadableValue = "S O M E V A L U E";      // text to show, when it is not the value; an error in EAN and UPC, which show the number
barcode.Encoder.SetHumanReadablePosition("Above");             // Above, Below, Embedded or Hidden
barcode.Encoder.SetHumanReadableFont("Arial", 8);              // points; smaller when it does not fit
barcode.Encoder.Quietzone = true;                              // blank margin that scanners need
barcode.Encoder.Rotation = Rotation.Rotate90;                  // clockwise
barcode.Encoder.ShowEncoding = true;                           // shows the encoded characters
barcode.Encoder.TargetWidth = 400;                             // the widest image that is not wider than this, in pixels
```

`TargetWidth` includes the blank margin and has priority over the minimum bar width for the DPI. With a small value the bars can be too thin for the scanner: check it. When the barcode or its text cannot fit, it is an error.

### Height of the bars

`BarcodeHeight` is the height that you want, in pixels. `HeightRule` is the rule for the minimum: when your height is less, the library uses the minimum of the rule. There is no maximum in the rules; the library stops at 2400 pixels.

```C#
var label = new LinearBarcode("(00)106141411234567897", Symbology.GS1128);
label.Encoder.Dpi = 300;
label.Encoder.BarcodeHeight = 200;                      // wanted
label.Encoder.HeightRule = BarcodeHeightRule.Gs1;       // the minimum is 31.75 mm: 375 pixels at 300 dpi
label.SaveImageToFile("sscc.png", ImageFormat.Png);
Console.WriteLine(label.Encoder.BarcodeHeight);         // 375, the height that was used
```

| `HeightRule` | Use it for | GS1-128 and ITF-14 | EAN-13 and UPC-A | EAN-8 |
|---|---|---|---|---|
| `Default` | Any barcode. Not a rule of GS1 | 15% of the width of the bars, at least 6.35 mm | The same | The same |
| `None` | Your own height, without a minimum | Exactly `BarcodeHeight` | The same | The same |
| `Gs1` | GS1 labels with normal space | 31.75 mm | 69.24 times the X-dimension, at least 18.28 mm | 55.24 times the X-dimension, at least 14.58 mm |
| `Gs1SmallItem` | An item too small for the normal height | 15% of the width with the blank margins, at least 12.70 mm | The same as `Gs1` | The same as `Gs1` |
| `Gs1Minimum` | An item too small even for `Gs1SmallItem` | 5.08 mm, the lowest that GS1 accepts | The same as `Gs1` | The same as `Gs1` |

- With `None`, when `BarcodeHeight` was not set the height is the one of `Default`. Low bars are harder to read: check them with your scanner.
- The X-dimension is the width of the thinnest bar. For 0.33 mm, the normal size of a product in a shop, an EAN-13 has 22.85 mm and an EAN-8 has 18.23 mm. EAN and UPC cannot be reduced, because the scanners of the shops read them in any direction.
- ITF-14 is `Symbology.I2of5` with the 14 digits, or `I2of5C` with the first 13, because it adds the check digit. In any other barcode, a GS1 rule is an error, because GS1 has no height for it.
- The height is of the bars only, without the text and without the extra length of the guard bars of EAN and UPC.
- The library does not know where the label is used, and does not check the X-dimension that GS1 asks for there. The values are from the GS1 General Specifications 26.0, 5.12.3, tables 1 to 5. Healthcare, tobacco, returnable assets and some other uses have their own tables, which have no rule here yet: see [the list](https://github.com/joaopcmacha/QuietZone/blob/master/Docs/02-Architecture/GS1-Rules.md#height-of-the-bars-heightrule).
- In ZPL the height is in the command that your code writes (such as `^BC`), so `HeightRule` changes only the image and the vectors.

### Errors in the value

A character that the barcode cannot encode is an `ArgumentException` that says which one and where. It is never replaced or removed. These are the only changes to a value:

- Code 39 without full ASCII changes lower case to upper case.
- The barcodes with only digits ignore spaces and hyphens.
- Interleaved 2 of 5 needs an even number of digits, so a zero can be added in front.
- EAN and UPC add zeros in front of a short value, and remove extra ones.
- The symbologies with a check digit add it. In EAN and UPC, one that is already in the value is checked.

GS1-128 has its own rules, for GS1 data. A value too long for the maximum width (12000 pixels) is also an error, and so is a `ModuleSize` that makes a QR Code or a GS1 DataBar wider or higher than that.

### Language of the messages

The messages of the errors are in English and in Portuguese. The language is `CultureInfo.CurrentUICulture`; any other language gives English. In code, use the name of the message, which is the same in every language, and not the text:

```C#
catch (InvalidOperationException e) when ((string)e.Data["QuietZone.Error"] == "TargetWidthTooSmall")
```

The names are in `Messages.resx` of [QuietZone](https://github.com/joaopcmacha/QuietZone/blob/master/QuietZone/Messages.resx) and of [QuietZone.BarcodeCore](https://github.com/joaopcmacha/QuietZone/blob/master/QuietZone.BarcodeCore/Messages.resx). For invalid GS1 data, the name is the one of the first problem. To add a language, add one file `Messages.<language>.resx` to each of the two projects. Each translation has the English text as its `<comment>`.

### Colours

`BarColor` is the colour of the bars and the text, and `BackgroundColor` the colour of the rest, blank margin included. The defaults are black and white.

```C#
using SkiaSharp;

// Linear barcode: dark blue on light yellow
var blue = new LinearBarcode("5901234123457", Symbology.Ean13);
blue.Encoder.BarColor = SKColors.DarkBlue;
blue.Encoder.BackgroundColor = SKColors.LightYellow;
blue.SaveImageToFile("blue.png", ImageFormat.Png);

// Transparent background, to put over a label or a web page (PNG only: JPEG is an error)
var overlay = new LinearBarcode("SomeValue", Symbology.Code128BAC);
overlay.Encoder.BackgroundColor = SKColors.Transparent;
overlay.SaveImageToFile("overlay.png", ImageFormat.Png);

// QR Code, with colours from RGB values or from text
var green = new QrCodeBarcode("https://example.com")
{
    BarColor = new SKColor(0, 100, 0),
    BackgroundColor = SKColor.Parse("#FFFACD")
};
green.SaveImageToFile("green.png", ImageFormat.Png);
```

The same in VB.NET:

```VB
Dim blue As New LinearBarcode("5901234123457", Symbology.Ean13)
blue.Encoder.BarColor = SKColors.DarkBlue
blue.Encoder.BackgroundColor = SKColors.Transparent
blue.SaveImageToFile("blue.png", ImageFormat.Png)
```

Use dark bars on a light background. Many scanners use red light and see red, orange and yellow as white. With a transparent background, what is behind the barcode counts, also in the blank margin. The library does not check the colours, so test them with your scanner.

### Images

The saved file has the DPI in its metadata, so it prints at the right size. For bytes instead of a file, use `barcode.SaveImage(ImageFormat.Png)` or `barcode.SaveImage("png")`: the linear barcodes, the QR Code and the GS1 DataBar have both. `barcode.Image` is an `SKBitmap`, which has no DPI: saving it yourself loses the size. Each call draws a new image, so keep it in a variable and dispose it:

```C#
using (SKBitmap image = barcode.Image)
{
    Console.WriteLine(image.Width + " x " + image.Height);
}
```

### Zebra printers (ZPL)

```C#
string fieldData = gs1.ZplEncode;
Console.WriteLine(fieldData);   // >;>8010950600013435210>6ABC123
```

`ZplEncode` is only the text that goes between `^FD` and `^FS`. Your code writes the rest of the label, with the barcode command (`^BC`, `^BQ`, ...). For `Code39C` and `Code39FullC` the text does not have the check digit: ask the printer for it in the command, with `^B3N,Y`. For a QR Code, a value with `^` or `~` is an error, because the printer would read it as a command: print the image instead. In a GS1 QR Code `%` is also an error, because the printer can read it as the separator. In the other QR Codes, a value that starts with `>8` is an error, because the printer would make a GS1 QR Code.

The text of a GS1 QR Code has the GS character (0x1D) between the AIs. Send it to the printer as it is, or as text in a field with `^FH`: first replace each `_` with `_5F`, and then each GS with `_1D`. It needs Link-OS 6.6 or later.

The ZPL was tested on one printer, at 203 dpi: see the [results](https://github.com/joaopcmacha/QuietZone/blob/master/Docs/10-Development/Physical-Tests.md).

## Known limits

- GS1-128: at most 48 characters. The standard also limits the printed length to 165.10 mm, which the library does not check.
- Compressed GS1 Digital Link URIs are not supported.
- GS1 DataMatrix, GS1 DataBar Limited and GS1 Composite are not supported.
- GS1 DataBar: some programs that read barcodes, such as the ones that use ZXing.Net 0.16.9, can lose the data after an AI that ends in letters.
- Images are saved as PNG or JPEG only.

## Repository

- `QuietZone`: barcode images, vectors and ZPL.
- `QuietZone.BarcodeCore`: reading, checking and writing GS1 data.
- `QuietZone.TestApp`: a Windows application to try the barcodes and send them to a Zebra printer.
- `QuietZone.Tests`: the tests, for .NET Framework and .NET 8. `QuietZone.Tests.NetStandard` runs the same tests with the .NET Standard version of the library. Run all with `dotnet test QuietZone.sln`, on Windows. On Linux, run `dotnet test QuietZone.Tests -f net8.0` and `dotnet test QuietZone.Tests.NetStandard`.
- `Icons`: the icon, in one colour (black or white) and in two colour versions. The `small` files are for 64 pixels or less. Edit the SVG files; each PNG is exported from the SVG with the same name.
- [`Docs`](https://github.com/joaopcmacha/QuietZone/blob/master/Docs/README.md): documentation of the project.

## Licence

[GPL-3.0](https://github.com/joaopcmacha/QuietZone/blob/master/LICENSE). It includes the GS1 Barcode Syntax Dictionary and code based on it, under the Apache License 2.0, a QR encoder that follows the MIT-licensed one by Project Nayuki, and a GS1 DataBar encoder rewritten from Zint, under the BSD 3-Clause License: see [THIRD-PARTY-NOTICES.txt](https://github.com/joaopcmacha/QuietZone/blob/master/THIRD-PARTY-NOTICES.txt). This library is not made or endorsed by GS1.
