---
id: CR-009-plan
title: Implementation plan for CR-009
type: implementation-brief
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

# CR-009 implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** generate GS1 DataBar images: Omnidirectional, Truncated, Stacked, Stacked Omnidirectional, Expanded and Expanded Stacked.

**Architecture:** two internal encoders turn data into a `bool[,]` grid, `[row, column]`, `true` for dark, as `QrEncoder` does. The drawing code of `QrCodeBarcode` moves to a shared `MatrixRenderer`. The public class `DataBarBarcode` validates the data, picks the encoder and draws.

**Tech stack:** C#, SkiaSharp 3.119.0, xUnit, ZXing.Net 0.16.9 (tests only).

**Spec:** [[05-Requirements/Change-Requests/CR-009-GS1-DataBar|CR-009]]

## Global constraints

- Targets: `netframework4.6.2;netstandard2.0;net8.0`. No new dependencies.
- Port from Zint, commit `f54fa2c9ff9d45e16ecfbdbeacfb00a551737749`: `backend/rss.c` and `backend/general_field.c`. Not from `tc-lib-barcode`, and not from the parts of the prototype marked as "upstream".
- Every error uses `Message`, with its text in `Messages.resx` and `Messages.pt.resx`. The Portuguese entry has the English text as its `<comment>`.
- CRLF in every text file. Keep the BOM of each file; new `.cs` files of `QuietZone` have one.
- Commits need the authorization of the user each time. Stage files by name.
- Work on the branch `feature/databar`, after implementing CR-010 in the same branch: this plan uses its flag `Gs1Validation.IgnoreOrder`.

## Review focus

- `#` in a value (AI 8010 allows it): DataBar Expanded cannot encode it. Expected: `ArgumentException` that names the character. Task 3.
- An AI after a value that ends in letters, `(10)ABC(21)123456`: expected the FNC1 followed by numeric mode. Task 3.
- AIs in any order: expected the same symbol, unless `Gs1Rules` has `IgnoreOrder`. Task 4.
- A large `ModuleSize` in a tall symbol: the height can be much larger than the width. Expected: `InvalidOperationException`, not an image of gigabytes. Task 4.
- A GTIN type with more AIs than 01: expected an error, never a barcode without part of the data. Task 4.

---

## Task 1: Shared drawing code

**Files**

- Create: `QuietZone/MatrixRenderer.cs`
- Modify: `QuietZone/QrCodeBarcode.cs` (`Render`), `QuietZone/Messages.resx`, `QuietZone/Messages.pt.resx`
- Test: the existing `QuietZone.Tests/QrCodeTests.cs`

**Interfaces**

- Produces: `internal static SKBitmap MatrixRenderer.Draw(bool[,] modules, int moduleSize, int quietZone, SKColor barColor, SKColor backgroundColor, Rotation rotation)`

- [ ] **Step 1:** move the body of `QrCodeBarcode.Render` to `MatrixRenderer.Draw`. The width and the height come from the two dimensions of `modules`, and `quietZone` is in modules. The limit `LinearRenderer.MaximumPixelWidth` applies to the larger side. `Render` becomes one call, with `Quietzone ? 4 : 0`.
- [ ] **Step 2:** `ModuleSizeTooLarge` becomes "The image would be wider or higher than {0} pixels, the maximum. The largest ModuleSize for this value is {1}." In Portuguese: "A imagem teria mais do que {0} píxeis de largura ou de altura, o máximo. O maior ModuleSize para este valor é {1}."
- [ ] **Step 3:** run `dotnet test QuietZone.sln -c Release`. Expected: 0 failed, with the same number of tests as before.
- [ ] **Step 4:** ask to commit: `Move the QR Code drawing to a shared class`

## Task 2: GTIN types

**Files**

- Create: `QuietZone/DataBarType.cs`, `QuietZone/DataBarEncoder.cs`, `QuietZone.Tests/DataBarEncoderTests.cs`
- Create: `QuietZone.Tests/Resources/zint-databar-vectors.tsv`, from the tests of Zint
- Modify: `THIRD-PARTY-NOTICES.txt`

**Interfaces**

- Produces: `public enum DataBarType { Omnidirectional, Truncated, Stacked, StackedOmnidirectional, Expanded, ExpandedStacked }`
- Produces: `internal static bool[,] DataBarEncoder.EncodeGtin(string gtin14, DataBarType type)`
- Produces, for task 3: `internal static int[] DataBarEncoder.GetWidths(int value, int modules, int elements, int widest, bool needsNarrow)`, the element widths of one subset

The vector file has the columns `type`, `segments`, `data` and `rows`. `rows` has one text of 0 and 1 for each different row, separated by `|`: a symbol row appears once, whatever its height.

Two test helpers:

- `public static IEnumerable<object[]> Vectors(string types)` reads the file and returns the four columns, as text, of the lines whose type is in the list separated by commas.
- `private static string[] DifferentRows(bool[,] grid)` returns each row as 0 and 1, and consecutive equal rows only once.

- [ ] **Step 1: write the failing tests**

```csharp
[Theory]
[MemberData(nameof(Vectors), "Omnidirectional,Stacked,StackedOmnidirectional")]
public void Gtin_symbols_match_zint(string type, string segments, string data, string rows)
{
    bool[,] grid = DataBarEncoder.EncodeGtin(data.Substring(4), (DataBarType)Enum.Parse(typeof(DataBarType), type));
    Assert.Equal(rows.Split('|'), DifferentRows(grid));   // consecutive equal rows count as one
}

[Theory]
[InlineData(DataBarType.Omnidirectional, 96, 33)]
[InlineData(DataBarType.Truncated, 96, 13)]
[InlineData(DataBarType.Stacked, 50, 13)]
[InlineData(DataBarType.StackedOmnidirectional, 50, 69)]
public void Gtin_symbols_have_the_size_of_the_standard(DataBarType type, int width, int height)
{
    bool[,] grid = DataBarEncoder.EncodeGtin("00012345678905", type);
    Assert.Equal((height, width), (grid.GetLength(0), grid.GetLength(1)));
}
```

`Stacked` must also have 5 equal rows, 1 separator and 7 equal rows. `StackedOmnidirectional`: 33, 3 and 33. `Truncated` has the same row as `Omnidirectional`.

- [ ] **Step 2:** run `dotnet test QuietZone.Tests -f net8.0 --filter DataBarEncoderTests`. Expected: it does not compile, `DataBarEncoder` does not exist.
- [ ] **Step 3:** port `zint_dbar_omn_cc`, `dbar_widths`, `dbar_getWidths`, `dbar_omn_separator` and `dbar_omn_finder_adjust`, without the parts for Composite (`cc_rows`). The value of 13 digits fits in a `long`.
- [ ] **Step 4:** run the filter again. Expected: PASS.
- [ ] **Step 5:** add entry 5 to `THIRD-PARTY-NOTICES.txt`: Zint, "Copyright (C) 2008-2026 Robin Stuart <rstuart114@gmail.com>", the address and commit, package `QuietZone`, the full BSD-3-Clause text of `rss.c`, and the files `DataBarEncoder.cs` and `DataBarExpandedEncoder.cs` (MODIFIED, rewritten in C#) and `zint-databar-vectors.tsv` (MODIFIED, converted to data; used only by the tests, in no package; "Copyright (C) 2019-2026 Robin Stuart"). Each ported `.cs` file has one comment line that points to this entry.
- [ ] **Step 6:** ask to commit: `Add the encoder of the GS1 DataBar types for a GTIN`

## Task 3: Expanded types

**Files**

- Create: `QuietZone/DataBarExpandedEncoder.cs`
- Modify: `QuietZone/Messages.resx`, `QuietZone/Messages.pt.resx`
- Test: `QuietZone.Tests/DataBarEncoderTests.cs`

**Interfaces**

- Consumes: `DataBarEncoder.GetWidths`
- Produces: `internal static bool[,] DataBarExpandedEncoder.Encode(string data, int segmentsPerRow)`; `data` is the text of `Gs1ElementString.ToFnc1String`, already in the final order, and `segmentsPerRow` 0 is one row
- Produces: `internal static string DataBarExpandedEncoder.Compact(string data)`, the bits of the general purpose field before the last single digit and the padding

Messages, English and Portuguese:

- `DataBarTooLong`: "Data too long for a GS1 DataBar Expanded." / "Dados demasiado longos para um GS1 DataBar Expanded."
- `DataBarCharacter`: "The character \"{0}\" cannot be used in a GS1 DataBar Expanded." / "O carácter \"{0}\" não pode ser usado num GS1 DataBar Expanded."

- [ ] **Step 1: write the failing tests**

```csharp
[Theory]
[MemberData(nameof(Vectors), "Expanded,ExpandedStacked")]
public void Expanded_symbols_match_zint(string type, string segments, string data, string rows)
{
    bool[,] grid = DataBarExpandedEncoder.Encode(ToRaw(data), segments == "" ? 0 : int.Parse(segments));
    Assert.Equal(rows.Split('|'), DifferentRows(grid));
}

// ISO/IEC 24724, 7.2.5.5.2 a: FNC1 (01111) also returns to numeric mode, so "21" follows without a "000" latch.
[Fact]
public void Fnc1_after_letters_returns_to_numeric_mode()
{
    Assert.Equal("0010011" + "0000" + "100000" + "100001" + "100010" + "01111" + "0011111" + "0010101" + "0101101" + "1000101",
        DataBarExpandedEncoder.Compact("10ABC" + (char)29 + "21123456"));
}

[Fact]
public void Expanded_rejects_what_it_cannot_encode()
{
    Assert.Contains("#", Assert.Throws<ArgumentException>(() => Encode("(8010)12345#1")).Message);
    Assert.Contains("too long", Assert.Throws<InvalidOperationException>(() => Encode("(240)" + new string('a', 30) + "(241)" + new string('a', 30))).Message);
}
```

Two test helpers. `ToRaw` joins the AIs of `Gs1ElementString.Parse(data)`, with GS after each value that `Gs1SyntaxDictionary.Find(ai).FixedLength` does not mark as fixed, except the last. It does not use `ToFnc1String`, which rejects some symbols of Zint (AI 8110 and values with a wrong check digit). `Encode(string)` is `DataBarExpandedEncoder.Encode(ToRaw(data), 0)`.

- [ ] **Step 2:** run the filter `DataBarEncoderTests`. Expected: it does not compile.
- [ ] **Step 3:** port `dbar_exp_binary_string`, `zint_dbar_exp_date`, `zint_dbar_exp_cc` and `dbar_exp_separator`, and the general field encoder of `general_field.c`, without Composite and without the limit of rows. The layout rules, which are easy to get wrong:
  - a pair is two segments; an even row (2, 4, ...) is reversed when a full row has an even number of pairs;
  - except a last row that is even and incomplete with an odd number of pairs: it is not reversed, and moves one module to the right;
  - when a full row has an odd number of pairs, no row is reversed, but the even rows start with a bar;
  - the separator is built from the row before it is reversed or moved, and then reversed or moved with it.
- [ ] **Step 4:** run the filter again. Expected: PASS for every vector. No vector has an FNC1 after letters: only `Fnc1_after_letters_returns_to_numeric_mode` covers it.
- [ ] **Step 5:** ask to commit: `Add the encoder of GS1 DataBar Expanded and Expanded Stacked`

## Task 4: Public class

**Files**

- Create: `QuietZone/DataBarBarcode.cs`, `QuietZone.Tests/DataBarBarcodeTests.cs`
- Modify: `QuietZone/Messages.resx`, `QuietZone/Messages.pt.resx`, `QuietZone.Tests/TestHelpers.cs`

**Interfaces**

- Consumes: `MatrixRenderer.Draw`, `DataBarEncoder.EncodeGtin`, `DataBarExpandedEncoder.Encode`
- Produces: `public class DataBarBarcode`, with the constructor `(string valueToEncode, DataBarType type)` and `static DataBarBarcode FromElementString(Gs1ElementString elements, DataBarType type)`
- Members with the name, default and behaviour of `QrCodeBarcode`: `ValueToEncode`, `Gs1Rules`, `ModuleSize`, `Dpi`, `BarColor`, `BackgroundColor`, `Rotation`, `ImageCodec`, `Image`, `SaveToFile`, `SaveImageToFile`
- Produces: `internal static string DataBarBarcode.ToCompressedOrder(string data)`, raw data in and out
- New: `DataBarType Type { get; }` and `int SegmentsPerRow { get; set; } = 4`, even, from 2 to 20, used only by `ExpandedStacked`

Messages, English and Portuguese:

- `DataBarOnlyGtin`: "This type of GS1 DataBar holds only a GTIN, AI (01). Use Expanded or ExpandedStacked for other data." / "Este tipo de GS1 DataBar só tem um GTIN, AI (01). Use Expanded ou ExpandedStacked para outros dados."
- `SegmentsPerRow`: "SegmentsPerRow must be an even number from 2 to 20." / "SegmentsPerRow tem de ser um número par de 2 a 20."
- `UnknownDataBarType`: "Unknown type of GS1 DataBar." / "Tipo de GS1 DataBar desconhecido."

- [ ] **Step 1: write the failing tests**

| Test | Assertion |
|---|---|
| `Gtin_types_decode` | ZXing `RSS_14` reads `09506000134352` from `(01)09506000134352` in the four GTIN types |
| `Expanded_types_decode` | ZXing `RSS_EXPANDED` reads `(01)90614141000015(3202)000150` in `Expanded`, and in `ExpandedStacked` with 4 segments |
| `Image_has_whole_modules` | `Stacked` with `ModuleSize` 3 is 150 x 39 pixels |
| `Gtin_types_reject_other_ais` | `(01)09506000134352(10)ABC` in `Stacked`: `ArgumentException` that contains "only a GTIN" |
| `Invalid_gs1_data_is_an_error` | `(01)09506000134353` (wrong check digit): `ArgumentException`, in all types |
| `Compressed_ais_go_after_the_gtin` | `ToCompressedOrder`, with the cases below |
| `Order_of_the_user_does_not_matter` | `Expanded`: `(17)261231(3103)001750(01)90614141000015` gives the same pixels as `(01)90614141000015(3103)001750(17)261231`, and `ValueToEncode` keeps the text given |
| `Order_can_be_kept` | The same two texts with `Gs1Rules = All | IgnoreOrder`: different pixels |
| `Empty_value_is_an_error` | `""` and `null`: `InvalidOperationException` |
| `Segments_must_be_even` | 0, 3, 22 and -2: `ArgumentOutOfRangeException` |
| `Undefined_type_is_an_error` | `(DataBarType)9`: `ArgumentOutOfRangeException` |
| `Tall_image_is_limited` | `ExpandedStacked`, `SegmentsPerRow` 2, 60 digits in AI 91, `ModuleSize` 100: `InvalidOperationException` |

Cases of `Compressed_ais_go_after_the_gtin`, in parentheses here and raw in the test. The data given is already in the order of CR-010:

| Given | Expected |
|---|---|
| `(01)90614141000015(17)261231(3103)001750` | `(01)90614141000015(3103)001750(17)261231` |
| `(01)90614141000015(17)261231(3103)001750(3922)1299(10)A` | `(01)90614141000015(3922)1299(17)261231(3103)001750(10)A` |
| `(01)90614141000015(17)261231(3924)1299` | the same: only n from 0 to 3 is compressed |
| `(01)09506000134352(17)261231(3922)1299` | the same: the GTIN does not start with 9 |
| `(00)106141411234567897(10)A` | the same: there is no AI 01 |

`TestHelpers.DecodeMatrix(SKBitmap image, BarcodeFormat format)` is the body of `DecodeQr` with the format as a parameter, and `DecodeQr` calls it. `TestHelpers.WithMargin(SKBitmap image, int pixels)` returns a copy with a white margin, which ZXing needs. The decode tests use `ModuleSize` 2 and a margin of 20 pixels, 10 modules.

- [ ] **Step 2:** run `dotnet test QuietZone.Tests -f net8.0 --filter DataBarBarcodeTests`. Expected: it does not compile.
- [ ] **Step 3:** implement the class. The data goes through `Gs1ElementString.ToValidData(ValueToEncode, Gs1Rules)`. For the Expanded types, `ToCompressedOrder` follows when `Gs1Rules` does not have `IgnoreOrder`, and the result goes to the encoder. No `ZplEncode`.
- [ ] **Step 4:** run `dotnet test QuietZone.sln -c Release`. Expected: 0 failed in the three builds. `MessagesTests` confirms the translations.
- [ ] **Step 5:** run on Linux, as the CI does: `dotnet test QuietZone.Tests -f net8.0` and `dotnet test QuietZone.Tests.NetStandard`, in WSL, on a copy with LF. Expected: 0 failed.
- [ ] **Step 6:** ask to commit: `Add GS1 DataBar images, with the stacked types`

## Task 5: Documentation and samples

**Files**

- Modify, in Git: `README.md` (table of barcodes, one example, and in "Known limits" only GS1 DataMatrix and DataBar Limited stay unsupported; DataBar has no ZPL), `QuietZone/QuietZone.csproj` (`databar` in `PackageTags`)
- Modify, not committed: `Docs/04-Applications/QuietZone.md`, `Docs/10-Development/Physical-Tests.md` (PT-11), `Docs/README.md`, `Docs/00-Project/Progress.md`, CR-001 (the licence of Zint), CR-009 (log of the implementation)

- [ ] **Step 1:** PT-11 prints and scans three samples: `Stacked` and `StackedOmnidirectional` with `(01)09506000134352`, and `ExpandedStacked` with `(01)09506000134352(10)ABC(21)123456`. Expected from the scanner: `]e0` and the raw data, with GS after `ABC`. The third one is the check that ZXing.Net cannot do.
- [ ] **Step 2:** generate the three PNG files. If the user agrees to install the Python package `zxing-cpp`, read them with it outside the repository: unlike ZXing.Net, it returns to numeric mode after an FNC1. Then give the files to the user, to print without changing their scale.
- [ ] **Step 3:** check the line endings: `git ls-files --eol | grep -E 'w/(lf|mixed)'` prints nothing.
- [ ] **Step 4:** ask to commit the README and the project file: `Document GS1 DataBar`

The test application (`QuietZone.TestApp`) does not change in this plan.
