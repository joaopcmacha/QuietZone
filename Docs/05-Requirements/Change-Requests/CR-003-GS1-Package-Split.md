---
id: CR-003
title: Move the GS1 engine to its own project and package (Barcoded.Gs1)
type: change-request
status: approved
request_origin: "Requested by the user"
request_note: "The user asked for the GS1 processing to be usable without the image generation, so that a program that only processes GS1 data does not need the whole library."
approval_status: "Approved by the user"
approval_date: 2026-12-24
implementation_state: "Implemented"
report_date: 2026-12-24
tags:
  - change-request
  - gs1
  - packaging
---

# CR-003: Move the GS1 engine to its own project and package (Barcoded.Gs1)

## Origin and approval

- Request origin: Requested by the user (2026-12-24).
- The design and the technical decisions below: Proposed by the assistant.
- Approval status: Approved by the user on 2026-12-24 (the document as a whole, including one notices file for both packages).

## Description (mandatory)

Split the library into two projects in this repository. Each one gives its own DLL and NuGet package.

```mermaid
flowchart BT
    B["Barcoded: images, vectors, ZPL"] -->|references| G["Barcoded.Gs1: read, check and write GS1 data"]
    B --> S[SkiaSharp]
```

| A program that needs to | References | Receives |
|---|---|---|
| Read, check or write GS1 data | `Barcoded.Gs1` | `Barcoded.Gs1.dll` |
| Generate images or ZPL | `Barcoded` | `Barcoded.dll`, `Barcoded.Gs1.dll`, SkiaSharp |
| Do both | `Barcoded` | The same as the row above |

This change only moves code. The same input gives the same output, errors included.

## Reason and evidence (mandatory)

- Today a program that only processes GS1 data also has to take SkiaSharp and its native files.
- The GS1 code uses nothing from the rest of the library. Only the other direction exists: `LinearBarcode`, `QrCodeBarcode` and `Code128Encoder` use the GS1 types.
- Observed by execution of a copy (2026-12-24, copy of commit `d85085b` outside the project, with the split applied):
  - The solution builds for the three targets without warnings.
  - Tests: 234 passed, 0 failed, 1 skipped.
  - `dotnet pack` gives a `Barcoded.Gs1` package without dependencies, and a `Barcoded` package that depends on `Barcoded.Gs1` and SkiaSharp.

## Approaches considered

1. **Two projects in one repository (chosen).** Programs can reference only the part they need. One solution, one CI run, and the tests that generate a barcode and read it back stay together.
2. Two repositories. The result for the programs is the same, but each change to both parts needs two pull requests and a package version in between. Rejected.
3. One project, as today. Does not solve the request. Rejected.

## Decisions (approved by the user, 2026-12-24)

| Subject | Decision |
|---|---|
| Names | Project, assembly and package `Barcoded.Gs1`. The other one stays `Barcoded` |
| Namespace | Stays `Barcoded` in both, so source code that uses the library does not change |
| Direction | `Barcoded` references `Barcoded.Gs1`, never the opposite |
| Internal members used by `Barcoded` | Become public and documented: `Gs1ElementString.Gs` and `Gs1ElementString.ToValidData` |
| Versions | Both packages always have the same version number |
| Targets | The same three in both: .NET Framework 4.6.2, .NET Standard 2.0 and .NET 8 |
| Tests | One test project. The build of `Barcoded.Gs1` stops with an error if the project gets a dependency, and a test checks the same |
| Check digit of EAN and UPC | Stays in `Barcoded`; reviewed in CR-005 |
| Licence | GPL-3.0 for both. A different licence for `Barcoded.Gs1` would be a separate decision |
| Publishing | No package is published in this change. The names on nuget.org were not checked |

## What changes

1. New project `Barcoded.Gs1/Barcoded.Gs1.csproj`, added to `Barcoded.sln`, without package or project references. It has `InternalsVisibleTo` for `Barcoded.Tests`.
2. Moved with `git mv`, so the history is kept: `Gs1DigitalLink.cs`, `Gs1ElementString.cs`, `Gs1Linters.cs`, `Gs1SyntaxDictionary.cs`, `Gs1Validation.cs`, `Gs1Validator.cs` and `gs1-syntax-dictionary.txt`.
3. The embedded dictionary keeps its resource name (`Barcoded.gs1-syntax-dictionary.txt`), because the code reads it by that name.
4. `Barcoded.csproj`: the dictionary goes out and the project reference comes in.
5. `Gs` and `ToValidData` become public, with documentation for users.
6. The comments of `Gs1DigitalLink` and `Gs1ElementString` that link to `QrCodeBarcode` (`<see cref>`) become plain text, because that type is no longer visible from there.
7. `THIRD-PARTY-NOTICES.txt`: new paths, and the DLL that has the dictionary. The same file goes in both packages; it says which material belongs to each one.
8. Documentation: links and paths to the moved files, [[02-Architecture/System-Overview]], [[02-Architecture/GS1-Engine]], [[04-Applications/QuietZone]], [[04-Applications/GS1-Guide]], [[10-Development/Dependencies]] and the root `README.md`, with which package to choose.

The CI needs no change: it builds the solution and runs the test project.

## Compatibility

- Source code: no change needed. A program with a project or package reference to `Barcoded` receives `Barcoded.Gs1` with it. A program that references the DLL file directly must add `Barcoded.Gs1.dll`.
- Compiled programs that use the GS1 types must be compiled again, because the types move to another DLL. `TypeForwardedTo` would avoid that; it is left out, because these types were merged into `master` on 2026-12-24 and no package has them.

## Acceptance

- `Barcoded.Gs1` has no package or project references, and a small program that references only it reads, checks and writes GS1 data.
- The solution builds for the three targets and all existing tests pass without changes to what they expect.
- `dotnet pack` gives the two packages, both with the notices and the `LICENSE` file, and only `Barcoded` depends on SkiaSharp.

## Implementation log

### Project split and documentation (2026-12-24): Implemented

Branch: `feature/cr-003-gs1-package`.

Done:

- The points of "What changes". The licence texts in `THIRD-PARTY-NOTICES.txt` are unchanged.
- Also added: the new project in the second solution, `Barcoded/Barcoded.sln`. Without it, a Release build of that solution compiled `Barcoded.Gs1` as Debug.
- New test `Barcoded.Tests/Gs1PackageTests.cs`: the GS1 types are in the `Barcoded.Gs1` assembly, which does not reference SkiaSharp or `Barcoded`. It failed before the move and passed after it.
- A reference that the code does not use is not listed in the assembly, but NuGet still passes it on to the users of the package. So the build of `Barcoded.Gs1` stops with an error if the project has a package or project reference (except `PrivateAssets="all"`, which is not passed on), and a second test reads the resolved dependencies. Both were checked in a copy with an unused SkiaSharp reference.
- `LICENSE` goes in both packages.

Run:

- `dotnet build -c Release --no-incremental` of both solutions: 0 warnings, 0 errors.
- `dotnet test Barcoded.Tests -c Release`: 236 passed, 0 failed, 1 skipped.
- A console program that references only `Barcoded.Gs1` read, checked and wrote GS1 data; its output folder had no SkiaSharp and no `Barcoded.dll`.
- `dotnet pack -c Release`: `Barcoded.Gs1` 1.0.0 has no dependencies; `Barcoded` 1.0.0 depends on `Barcoded.Gs1` 1.0.0 and SkiaSharp 3.119.0. Both have the three targets, the same notices and `LICENSE`. Nothing was published.
- The demo application's output folder has `Barcoded.Gs1.dll`.

Not run:

- The tests ran on .NET 8 only. On .NET Framework 4.8, console programs used the .NET Framework 4.6.2 build of both packages and the .NET Standard 2.0 build of `Barcoded.Gs1`, with the same results as on .NET 8. The .NET Standard 2.0 build of `Barcoded` was not run.
- The demo application was built, not launched.

Before a package is published: description, author, licence (GPL-3.0) and one shared version number in both project files.

## Not in this change: input for CR-005

The points below were requested or discussed on 2026-12-24. They add behaviour, so they go to their own change request, after this one. They are recorded here so that they are not lost; the design is still open.

### Typed values (requested by the user)

An AI whose value has a specific format should also give that value in the matching .NET type. The text of the value stays available.

| Kind | AIs | Type | Rule |
|---|---|---|---|
| Measures | 310n to 369n | `decimal` | The last digit of the AI is the number of decimal places: `(3103)001500` is 1.500 |
| Amounts and prices | 390n, 392n, 395n | `decimal` | Same |
| Amounts and prices with currency | 391n, 393n | `decimal` and currency code | Same, after three digits of ISO 4217 currency |
| Discount | 394n | `decimal` (percentage) | Same: `(3941)0055` is 5.5 % |
| Counts | 30, 37 | `int` | |
| Temperatures | 4330 to 4333 | `decimal` | Always two decimal places; a `-` at the end means negative |
| Dates | 11, 12, 13, 15, 16, 17, 4326, 7006, 7250 | `DateTime` | See below |
| Dates with time | 4324, 4325, 7003, 7011, 7251, 8008 | `DateTime` | The time is optional in 7011; the minutes and seconds are optional in 8008; `9999` means no time in 4324 and 4325 |
| Date or range of dates | 7007 | One or two `DateTime` | |

- Dates with day `00` mean the last day of the month (General Specifications 26.0, sections of each AI). The dictionary marks the AIs that allow it with `yymmd0`.
- The century of a two-digit year depends on the current year: from 49 years in the past to 50 years in the future (General Specifications 26.0, section 7.12). The tests need to be able to fix the current year.
- To decide: the General Specifications (sections 3.7.45 and 3.7.46) ask for `9999` in 4324 and 4325 when there is no time, but the engine rejects it, because the `hhmi` rule of the dictionary only accepts real times (observed by execution of a copy, 2026-12-24).
- The number of decimal places has a limit (General Specifications 26.0, section 7.8.7): the number of digits minus 1, and 9 at most. In 390n to 393n it depends on the number of digits in the value.
- AI 8005 (price per unit) stays as text: the standard leaves its structure to the trading partners.
- The other direction is also needed: set an AI from a `decimal` and a number of decimal places, or from a date. A number that does not fit the AI must give an error and never be cut.

### Reading barcodes (requested by the user)

- Input: the text that the scanner sends. Communication with the device is out of scope.
- Many scanners add CR, LF or Tab at the end. Reading must remove them; `Gs1ElementString.Parse` only removes GS, and only from raw data.
- Decided by the user (2026-12-24): reading accepts the AIM symbology identifier at the start (such as `]C1` for GS1-128), or a clear indication from the caller of which type of barcode to process.
- Proposed by the assistant: with neither, the result is an error and not a guess. If both are given and they disagree, it is also an error. Why not guess: the EAN-13 `4006381333931` is accepted today as `(400)6381333931`, because its first digits are also an AI.
- EAN-13, EAN-8, UPC-A and UPC-E carry a GTIN, so they belong in the same package.
- `Gs1DigitalLink` has no public way to list all its AIs or to give an element string. Both are needed to read a link and print the data again as GS1-128.
- Compressed Digital Link was rejected in [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]]. Reading does not change that; the error should say that the URI is compressed.

### Working with the data

To read a barcode, change something and print it again, `Gs1ElementString` also needs to:

- change the value of an AI that is already there (requested by the user; today it only adds).

Proposed by the assistant:

- get a value by AI, and say whether the AI is present;
- remove an AI;
- accept a GTIN of 8, 12 or 13 digits and fill it to 14, as `Gs1DigitalLink` already does;
- read without exceptions (`TryParse`), as `Gs1DigitalLink` already does.

## Related records (optional)

- [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]], the engine that is moved.
- [[02-Architecture/GS1-Engine]], [[10-Development/Dependencies]].
