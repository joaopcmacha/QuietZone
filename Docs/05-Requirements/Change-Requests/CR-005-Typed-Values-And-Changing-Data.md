---
id: CR-005
title: Typed values and changing data
type: change-request
status: approved
request_origin: "Requested by the user"
request_note: "The user asked to get values in their .NET type and set them from it, and to change data already read and write the code again."
approval_status: "Approved by the user"
approval_date: 2026-12-24
implementation_state: "Implemented (2026-12-24)"
report_date: 2026-12-24
tags:
  - change-request
  - gs1
---

# CR-005: Typed values and changing data

## Origin and approval

Requested by the user (2026-12-24):

- Typed values: AIs with implied decimals as `decimal`, dates as dates, date-times as date-times, and the inverse direction.
- Change data that was already read, and write the code again.
- An AI can be given as text or with an enum. The enum makes the code clear to someone who does not know the standard.

Reading the text of a scanner was also requested. It is in [[05-Requirements/Change-Requests/CR-006-Readings]].

Everything else, including the API: proposed by the assistant.

Approval status: Approved by the user on 2026-12-24, with the recommendations in "Decisions of the user".

## Description (mandatory)

All of this goes in `QuietZone.BarcodeCore` (called `QuietZone.Gs1` until phase 1 of CR-006), without dependencies.

1. **Digital Link as element string.** A link gives the same AIs and values as the equivalent element string.
2. **Typed values.** `Gs1ElementString` gives and accepts `decimal`, `int` and `DateTime` values.
3. **Changing data.** `Gs1ElementString` can get, replace and remove values, and read without exceptions.
4. **Names for the AIs.** The enum `Gs1Ai` can be used in place of the text of the AI.

## Reason and evidence (mandatory)

Observed by execution of a copy (2026-12-24, copy of `QuietZone.Gs1` at commit `6ecf45a` outside the project, .NET 8).

| Text given to `Gs1ElementString.Parse` | Result today |
|---|---|
| `(00)395060001343520001(4324)2612319999` | Rejected: "illegal hour" |
| `(3922)05`, `(3929)5` | Accepted, although they have fewer digits than the standard asks for |
| `(7007)261231261201` | Accepted, although the range ends before it starts |

What this shows:

- There is no method to get a value by AI, to replace it or to remove it. `Elements` is a read-only list, and `Add` only adds.
- A weight arrives as `3103` and `001500`. Each program has to do the conversion.
- `Gs1DigitalLink` shows only its key. Its other AIs can only be seen in the text of the URI.

## Rules of the standard used here

GS1 General Specifications 26.0 (the page of the document is the page of the PDF). DL is the GS1 Digital Link Standard 1.1.1.

| Rule | Source |
|---|---|
| Shorter GTINs are filled with zeros on the left to 14 digits | 3.3.2 to 3.3.4, p. 208-209 |
| Limit of implied decimal places: number of digits minus 1, and at most 9 | 7.8.7, p. 543 |
| Century of a two-digit year: 49 years back to 50 years ahead | 7.12, p. 553-554 |
| A partly compressed URI can be recognised; a fully compressed one has only one coded segment | DL 8.7, p. 78-79 |

## Approaches considered

### How typed values are offered

1. **Methods on `Gs1ElementString`, one pair for each .NET type (recommended).** `GetDecimal`, `SetDecimal`, and so on. The type is known when the program is compiled, in C# and VB.NET.
2. One property for each AI (`NetWeightKg`, `ExpiryDate`). Easy to find, but there are 541 AIs, and each new dictionary would need new code.
3. One method that returns `object`. Little code here, but every caller has to convert the result.

### Tuples

Not used in the public API. .NET Framework 4.6.2 does not have `System.ValueTuple`, and the package that adds it would be a dependency. The two values that have two parts get a small `struct`.

## Proposed public API

```C#
// New
public struct Gs1Amount    { public decimal Value { get; }  public string Currency { get; } }
public struct Gs1DateRange { public DateTime Start { get; } public DateTime End { get; } }

// New in Gs1DigitalLink
public Gs1ElementString ToElementString();

// New in Gs1ElementString
public static bool TryParse(string text, out Gs1ElementString elements, out string error);
public bool Has(string ai);
public string GetValue(string ai);
public Gs1ElementString Set(string ai, string value);
public Gs1ElementString Remove(string ai);

public decimal? GetDecimal(string ai);          public Gs1ElementString SetDecimal(string ai, decimal value);
public Gs1Amount? GetAmount(string ai);         public Gs1ElementString SetAmount(string ai, decimal value, string currency);
public int? GetInt32(string ai);                public Gs1ElementString SetInt32(string ai, int value);
public DateTime? GetDate(string ai);            public Gs1ElementString SetDate(string ai, DateTime date);
public DateTime? GetDateTime(string ai);        public Gs1ElementString SetDateTime(string ai, DateTime value);
public Gs1DateRange? GetDateRange(string ai);   public Gs1ElementString SetDateRange(string ai, DateTime start, DateTime end);
```

Every method above that receives `string ai` has a second form that receives `Gs1Ai`. Only the ones that write decimals have one more parameter:

```C#
public enum Gs1Ai { Sscc = 0, Gtin = 1, BatchLot = 10, ExpirationDate = 17, SerialNumber = 21, NetWeightKg = 310 /* ... */ }

public bool Has(Gs1Ai ai);                      // and so on
public Gs1ElementString SetDecimal(Gs1Ai ai, decimal value, int? decimals = null);
public Gs1ElementString SetAmount(Gs1Ai ai, decimal value, string currency, int decimals);
```

### Examples

Observed by execution of a copy (2026-12-24): a prototype of this API, outside the project and based on commit `6ecf45a`, gave these results. The C# ran on .NET 8 and on .NET Framework 4.8 (with the .NET Framework 4.6.2 build); the VB.NET ran on .NET Framework 4.8 only. It is not the implementation and has no tests.

Change what was read and write it again:

```C#
Gs1ElementString item = Gs1ElementString.Parse("(01)09506000134352(3103)001500(17)260200(10)ABC123");
decimal? weight = item.GetDecimal("310n");    // 1.500
DateTime? expiry = item.GetDate("17");        // 2026-02-28

item.SetDecimal("3102", 12.5m)                // replaces the 3103
    .SetDate("17", new DateTime(2027, 1, 31))
    .Remove("10")
    .Set("21", "S1");
Console.WriteLine(item);                      // (01)09506000134352(3102)001250(17)270131(21)S1
string data = item.ToFnc1String();            // raw data for a new barcode
```

VB.NET, with `Option Strict On`:

```vb
Dim item = Gs1ElementString.Parse("01095060001343523103001500")
Dim weight As Decimal? = item.GetDecimal("310n")   ' 1.500
```

## Names for the AIs

```C#
item.Has(Gs1Ai.BatchLot)                          // the same as item.Has("10")
item.GetDecimal(Gs1Ai.NetWeightKg)                // the same as item.GetDecimal("310n")
item.SetDecimal(Gs1Ai.NetWeightKg, 12.5m, 2)      // writes (3102)001250
```

- **The number of each member is the AI**, so `(Gs1Ai)10` is the batch. A family such as 3100 to 3105 is one member, with the number 310.
- **232 names cover the 541 AIs** of the dictionary, without two AIs with the same number (counted by a program on 2026-12-24).
- The names are in English, clear and complete: `BatchLot`, `ExpirationDate`, `NetWeightKg`. They start from the titles of the GS1 dictionary, which are often abbreviations and are sometimes repeated: `SHIP TO LOC` is the title of 410 and 4305. The full list is reviewed in the pull request.
- Each member has a comment with the AI and its meaning, for example "(310n) Net weight, in kilograms". Visual Studio shows it while the user writes the code.
- To write a value of a family, the number of decimal places is given in `decimals`. Without it, it is an error; the library does not choose it. For an AI outside the families, giving `decimals` is an error.
- `GetValue` and `Set` with a family are an error, as with `310n`. The message says to use `GetDecimal`, `SetDecimal`, or the methods for amounts.
- Text stays for AIs that are not in the enum yet, and for programs that receive the AI as data.
- A test compares the enum with the dictionary, so a new version of the dictionary cannot leave a name out.

Observed by execution of a copy (2026-12-24): a prototype with a few of the names gave the same results with both forms, in the three builds of the library with C#, and with VB.NET (`Option Strict On`) on .NET Framework 4.8.

## Digital Link as element string

- The AIs come in this order: key, path, query. Parameters that are not AIs are not carried over.
- To change a link: `link.ToElementString()`, change it, and `ToDigitalLink(link.Domain)`.
- Compressed Digital Link stays unsupported. When the URI has a key, its value and one coded segment, the error says that it is compressed. A fully compressed URI cannot be told apart from an ordinary web address without decompressing it, so the error says "not a GS1 Digital Link, or a compressed one".

## Typed values in detail

General rules:

- `null` means that the AI is not in the data. An AI that does not have that type, or a value that is not valid, gives an error.
- The original text never changes when it is read, and is always available with `GetValue`.
- In `Has`, `Remove`, `GetDecimal` and `GetAmount`, `310n` means any of 3100 to 3105, as in the standard. To write, the caller gives the exact AI, whose last digit is the number of decimal places.
- Writing one AI of a family replaces another one of the same family, because the dictionary does not allow both. This also applies to `Set` with text.
- Nothing is cut or rounded. A value that does not fit gives an error.

| Kind | AIs | Format | .NET type | Methods | Section, page |
|---|---|---|---|---|---|
| Measures | 310n-316n, 320n-337n, 340n-357n, 360n-369n (n: 0-5) | N6 | `decimal` | `GetDecimal` | 3.6.2-3.6.4, p. 220-223 |
| Amount, price | 390n, 392n (n: 0-9) | N..15 | `decimal` | `GetDecimal` | 3.6.6, p. 223; 3.6.8, p. 224 |
| Amount, price, with currency | 391n, 393n (n: 0-9) | N3 + N..15 | `Gs1Amount` | `GetAmount` | 3.6.7, p. 224; 3.6.9, p. 225 |
| Percentage discount | 394n (n: 0-3) | N4 | `decimal`; 5.5 is 5.5 % | `GetDecimal` | 3.6.10, p. 225 |
| Price per unit of measure | 395n (n: 0-5) | N6 | `decimal` | `GetDecimal` | 3.6.11, p. 226 |
| Temperature | 4330-4333 | N6 + optional `-` | `decimal`, always two places | `GetDecimal` | 3.7.48-3.7.51, p. 244-245 |
| Counts | 30, 37 | N..8 | `int` | `GetInt32` | 3.6.1, p. 220; 3.6.5, p. 223 |
| Date, day can be 00 | 11, 12, 13, 15, 16, 17 | YYMMDD | `DateTime` | `GetDate` | 3.4.2-3.4.7, p. 210-213 |
| Date | 4326, 7006 | YYMMDD | `DateTime` | `GetDate` | 3.7.47, p. 243; 3.8.7, p. 248 |
| Date of birth | 7250 | YYYYMMDD | `DateTime` | `GetDate` | 3.8.25, p. 259 |
| Delivery date and time | 4324, 4325 | YYMMDD (day can be 00) + HHMM or 9999 | `DateTime` | `GetDate`, `GetDateTime` | 3.7.45-3.7.46, p. 242-243 |
| Expiration date and time | 7003 | YYMMDDHHMM | `DateTime` | `GetDate`, `GetDateTime` | 3.8.4, p. 247 |
| Test by date | 7011 | YYMMDD + optional HHMM | `DateTime` | `GetDate`, `GetDateTime` | 3.8.12, p. 251 |
| Date and time of birth | 7251 | YYYYMMDDHHMM | `DateTime` | `GetDate`, `GetDateTime` | 3.8.26, p. 259 |
| Production date and time | 8008 | YYMMDDHH + optional MM and SS | `DateTime` | `GetDate`, `GetDateTime` | 3.9.8, p. 267 |
| Harvest date or range | 7007 | YYMMDD, one or two | `Gs1DateRange` | `GetDateRange` | 3.8.8, p. 249 |

Each `Get` has its `Set`. AI 8005 (price per unit) stays as text, because the standard leaves its structure to the trading partners (3.9.5, p. 266).

**Decimals**

- The number of decimal places is kept: `(3103)001500` gives `1.500`.
- Reading `(3922)05` as a number gives an error, because two decimal places need at least three digits (7.8.7). `Validate` still accepts it, as the GS1 dictionary does.
- Writing 0.05 in 3922 gives `005`. Writing 1.555 in 3102 is an error, and so is 1000 in 3103.
- Only temperatures can be negative.
- `GetDecimal` on 391n or 393n is an error that points to `GetAmount`, so that the currency is not lost without notice. The currency is the three-digit ISO 4217 code, as text.

**Dates**

- Day 00 gives the last day of the month, as the standard says. `GetValue` shows whether the text had 00. `SetDate` always writes the real day; to write 00, use `Set` with text.
- The century follows 7.12 and the current year of the computer. The calculation is an internal function that receives the year, so tests can fix it.
- Writing a date outside the period of 7.12 is an error, because it would be read back in another century. This does not apply to 7250 and 7251, which have four digits.
- The time zone is not used: the standard speaks of local time. `DateTime.Kind` is not converted, and is `Unspecified` when reading.
- The year 0000 in 7250 and 7251 passes the GS1 dictionary, but no `DateTime` can hold it, so reading it as a date is an error.

**Time**

- `GetDate` gives the date only. `GetDateTime` gives `null` when the value has no time. So "until the 31st, no time" never becomes "until the 31st at 00:00".
- `SetDate` writes `9999` in 4324 and 4325, and no time in 7011. In 7003, 7251 and 8008 it is an error, because the time is mandatory.
- `SetDateTime` writes minutes, and seconds only in 8008, always in the full form. A `DateTime` with more precision than the AI is an error. So is a date with a time in `SetDate`.

**Range of dates.** With one date, `Start` and `End` are the same, and it is written once, as the standard asks. An end before or equal to the start in the text is an error when it is read as a range.

**`9999` in 4324 and 4325.** The standard says that the time must be filled with nines when there is none (p. 242-243). The GS1 dictionary uses the rule `hhmi`, which only accepts real times. Proposal: `Gs1Validator` accepts `9999` in these two AIs only. The dictionary file stays unchanged, and so does `hhmi`, which 7003, 7011 and 7251 also use. The engine already has one rule in code that the dictionary does not have (8030).

## Changing data in detail

| Method | Behaviour |
|---|---|
| `Has` | Says whether the AI is there |
| `GetValue` | The text of the value, or `null`. Error when the AI is repeated with different values, instead of choosing one. Error for `310n`: the text means nothing without the exact AI |
| `Set` | Replaces the value in the same position, or adds the AI at the end. If the AI is repeated, or another one of its family is there, only the new one stays |
| `Remove` | Removes the AI, repeated or not. Nothing happens when it is not there |
| `TryParse` | Same form as `Gs1DigitalLink.TryParse` |

- `Set` does not check the value, like `Add` today: `Validate` and `ToFnc1String` do. The typed methods check it immediately.
- `Set` fills a GTIN with zeros to 14 digits: 8, 12 or 13 digits in 01 and 02; 12 or 13 in 03, which does not allow GTIN-8 (3.3.4, p. 209).
- `Add` and `Parse` do not change. Changed on 2026-12-30, decided by the user: `Add` follows the rules of `Set`. It replaces the value of an AI that is already there, fills a GTIN with zeros and rejects `310n`. The difference is that 3102 is an error when there is a 3103. `Parse` still keeps every value. `Gs1DigitalLink.Set` follows the rules of `Set` too.

## Errors

- As today: `ArgumentException` with a message in English, or `TryParse` with the message in `error`.
- Errors in values keep the messages of `Gs1Error`, with the AI.
- If the program needs to tell these cases apart, an error code can be added later without breaking anything.

## Technical decisions

| Subject | Decision |
|---|---|
| Check digit of EAN and UPC (left for this change by CR-003) | The code in `LinearHelpers` stays in `QuietZone`, because it calculates the digit to draw. To check a number, `QuietZone.BarcodeCore` already has the `csum` rule. No new public method |
| Too-long EAN/UPC input when generating | Not touched; it is [[07-Audits/Findings/FIND-001]] |
| Language and targets | The same three targets, and no `DateOnly` or `TimeOnly`, which only exist in .NET 6 and later |

## Compatibility with the current API

- Every current method stays, with the same parameters.
- Behaviour that changes: `9999` in 4324 and 4325 becomes valid, also when generating barcodes. The text of the error for a URI without a GS1 key changes.
- No package was published, so the new API can still change before the first release.

## Phases

Each one can be tested and merged alone.

| Phase | Content | Tests |
|---|---|---|
| 1. Changing data | `Has`, `GetValue`, `Set`, `Remove`, `TryParse`, GTIN to 14 digits, `Gs1Ai` | Position, repeated AIs, padding, round trip, enum against the dictionary |
| 2. Digital Link as element string | `ToElementString`, errors for compressed URIs | Same AIs in both directions; the compressed examples of DL 8.7 |
| 3. Typed values, reading | The `Get` methods, `Gs1Amount`, `Gs1DateRange`, `9999` | Every example of the standard for each kind, century limits, day 00 in leap years |
| 4. Typed values, writing | The `Set` methods | Read back what was written, and each error of "does not fit" |

The typed methods of phases 3 and 4 have both forms, text and enum. Phase 3 uses phase 1. Phase 4 uses phases 1 and 3. The documentation ([[02-Architecture/GS1-Engine]], [[02-Architecture/GS1-Rules]], [[04-Applications/GS1-Guide]], root `README.md`) is updated in each phase.

## Acceptance

- `QuietZone.BarcodeCore` still has no dependencies, and a C# and a VB.NET program that reference only it can read, change and write data.
- The solution builds for all targets with 0 warnings. All existing tests pass; a test changes only if it expects `9999` in 4324 or 4325 to fail, or the old text of the URI error.
- The same item from an element string and from a Digital Link gives the same AIs and values.
- For each row of the typed table: read, write and read again gives the same value. A value that does not fit gives an error, and the data does not change.
- All tests pass against the three builds of the library (.NET Framework 4.6.2, .NET Standard 2.0 and .NET 8), as described in CR-006.
- Every AI of the dictionary has one name in `Gs1Ai`, and text and enum give the same result in every method.
- Results are the same with a culture that uses a decimal comma.
- The examples of this document run and give the results shown.

## Risks

- **Other programs reject `9999`,** if they follow only the GS1 dictionary.
- **The century depends on the year of the computer.** The same text gives another date decades later. This is how the standard works.

## Not in this change

- Reading the text of a scanner: [[05-Requirements/Change-Requests/CR-006-Readings]].
- Compressed Digital Link, rejected in [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]].
- Changing a `Gs1DigitalLink` directly beyond what `Set` does today.
- Links with `linkType` or `context`. `Gs1DigitalLink.Parse` rejects them today (observed on the same copy), and the standard reserves these names (DL 5.9.1, p. 31). Whether to accept them is left for later.
- Units of measure, currency names, and conversion between units.
- Typed values for the other AIs, such as coordinates (4309), dimensions (8001) and yes/no (4321 to 4323).

## Decisions of the user (2026-12-24)

The user approved the recommendation of each point.

1. **`9999` in 4324 and 4325.** Recommendation: accept it when reading and writing, because the standard requires it.
2. **Form of the typed values.** Methods such as `GetDecimal("310n")`, with `null` when the AI is not there. Recommendation: yes.
3. **Values with too few digits,** such as `(3922)05`. Recommendation: error only when asked for as a number; the text and `Validate` stay as today.
4. **Delivery.** Recommendation: four phases in the order above, with one pull request for each.
5. **Names of the AIs.** The enum `Gs1Ai` with all the names, in English, together with text. Recommendation: all 232, confirmed by the user; a shorter list would leave the user guessing which ones exist.

## Related records (optional)

- [[05-Requirements/Change-Requests/CR-003-GS1-Package-Split]]: the input for this change.
- [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]]: the engine.
- [[02-Architecture/GS1-Engine]], [[02-Architecture/GS1-Rules]], [[04-Applications/GS1-Guide]].
- Code: [Gs1ElementString.cs](../../../QuietZone.BarcodeCore/Gs1ElementString.cs), [Gs1DigitalLink.cs](../../../QuietZone.BarcodeCore/Gs1DigitalLink.cs), [Gs1Validator.cs](../../../QuietZone.BarcodeCore/Gs1Validator.cs), [LinearHelpers.cs](../../../QuietZone/LinearHelpers.cs).
