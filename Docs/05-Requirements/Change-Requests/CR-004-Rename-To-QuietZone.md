---
id: CR-004
title: Rename the library to QuietZone and complete the package data
type: change-request
status: approved
request_origin: "Requested by the user"
request_note: "The user asked for a new name for the library, to be used on NuGet, so that it is not confused with the original one."
approval_status: "Approved by the user"
approval_date: 2026-12-24
implementation_state: "Implemented"
report_date: 2026-12-24
tags:
  - change-request
  - packaging
---

# CR-004: Rename the library to QuietZone and complete the package data

## Origin and approval

- Request origin: Requested by the user (2026-12-24).
- The name `QuietZone`: chosen by the user on 2026-12-24, from names proposed by the assistant.
- Everything else in this document: Proposed by the assistant.
- Approval status: Approved by the user on 2026-12-24, with the decisions recorded below.

## Description (mandatory)

The library changes its name from `Barcoded` to `QuietZone`, in the projects, packages, DLL files, namespace and current documentation. The package data that is still missing for NuGet is added in the same change.

| Today | After |
|---|---|
| Project, DLL and package `Barcoded` | `QuietZone` |
| Project, DLL and package `Barcoded.Gs1` | `QuietZone.Gs1` |
| Namespace `Barcoded`, in both | `QuietZone`, in both |
| `Barcoded.Tests`, `Barcoded.TestApp` | `QuietZone.Tests`, `QuietZone.TestApp` |
| `Barcoded.sln` | `QuietZone.sln` |

The quiet zone is the blank margin that a scanner needs around a barcode.

This change does not alter what the library does. The same input gives the same output. No class, method or property changes its name.

## Reason and evidence (mandatory)

- On nuget.org the name `Barcoded` belongs to the original author (version 1.0.2), so this library cannot be published with it.
- Two libraries with the same name would confuse users. A program could not use both, because the DLL files and the namespace would be the same.
- `QuietZone` and `QuietZone.Gs1` were not in use on nuget.org on 2026-12-24. The names are not reserved until the first package is published.
- `dotnet pack` today writes "Package Description" as the description, the package name as the author, and no licence.
- Observed by execution of a copy (2026-12-24, copy of commit `75ed600` outside the project, with the names changed and trial package data):
  - The solution builds for all targets with 0 warnings and 0 errors.
  - `dotnet test` on net8.0: 236 passed, 0 failed, 1 skipped.
  - A VB.NET program that imports `QuietZone` and uses the property `Quietzone` compiles and runs. VB.NET does not distinguish upper and lower case, so a conflict was possible.
  - `dotnet pack` gives `QuietZone` and `QuietZone.Gs1`, with author, licence, project address and README. Only `QuietZone` depends on SkiaSharp.

## Approaches considered

1. **New name everywhere, namespace included (chosen).** One name to learn, and no conflict with the original library. Programs that use the library must change `using Barcoded;`.
2. New name only for the packages, and the namespace stays `Barcoded`. Programs do not change, but a program that also uses the original library gets types with the same full name. The name of the package would not match the code.
3. A name close to the original, such as `ReBarcoded` or `Barcoded.Next`. Rejected by the user: too attached to the original.

## Technical decisions

| Subject | Decision |
|---|---|
| Namespace | One, `QuietZone`, in both projects, as today |
| Version | `1.0.0` for both packages: a new package name starts its own numbering |
| Where the package data lives | One new file, `Directory.Build.props`, so that both packages always have the same version, authors and licence. The description is in each project |
| Authors | Brett Reynolds; Joao Machaqueiro |
| Licence | `GPL-3.0-only`, as in the original `Barcoded.nuspec` |
| Project and repository address | `https://github.com/joaopcmacha/QuietZone` |
| README in the packages | Yes, the root `README.md`. Its relative links must become full addresses, because they do not work on nuget.org |
| Name of the embedded GS1 dictionary | Changes to `QuietZone.gs1-syntax-dictionary.txt`, in the project and in the code that reads it |
| Classes marked with the old name (`TypeForwardedTo`, `Obsolete`) | None. No package of this version was ever published |
| Historical documents | Keep the name `Barcoded` in their text; see point 6 below |
| Icon | New, chosen by the user on 2026-12-24: three corners of a QR Code and a linear barcode. In one colour, black or white; the colour versions are for documentation, which uses the dark one. The packages use black on a white square, so that it is visible on any background |
| Publishing | Not in this change |

### Descriptions of the packages

- `QuietZone`: "Generates linear barcodes, QR Codes and GS1 barcodes as images, vectors or Zebra ZPL data. Checks GS1 data with the official GS1 dictionary."
- `QuietZone.Gs1`: "Reads, checks and writes GS1 data: Application Identifiers, element strings and GS1 Digital Link. No dependencies."

## What changes

1. Folders, projects and solution renamed with `git mv`, so the history of each file is kept. The CI workflow uses the new paths.
2. Namespace, `using` lines, XAML classes, resource name, comments, and the names that the tests check.
3. `Directory.Build.props` with the package data, and one description in each project.
4. Removed, because the change would otherwise have to rename files that nothing uses ([[07-Audits/Findings/FIND-017]]):
   - `Barcoded/Barcoded.nuspec`: old data of the original package; the project does not read it.
   - `Barcoded/Barcoded.sln`: a second solution; the one in the root has all the projects.
   - `NewReport1.upgrade.json`: a report left by the .NET Upgrade Assistant.
   - `Barcoded.ico` and its two settings: a library does not show an icon, and the package copies the file into the programs that install it.
5. Current documentation: root `README.md`, `CLAUDE.md`, `THIRD-PARTY-NOTICES.txt`, and the project, architecture, application and development documents. `Docs/04-Applications/Barcoded.md` becomes `QuietZone.md`.
6. Historical documents (CR-001 to CR-003, audits, findings, [[00-Project/Project-History]]): the text stays, because it says what was true at the time. Only links to moved files are corrected. The documentation index explains the change of name.
7. New icon in `Icons/`, used in the README, the documentation index and both packages. The two images of the original project in `SVGs/` are removed.
8. Credit to the original author stays in the README, which also says that this version was modified, and since when.

## Compatibility

- Source code that uses the library: change the reference, and `using Barcoded;` to `using QuietZone;`. Full names such as `Barcoded.ImageFormat` change too.
- Compiled programs must be compiled again.
- Images, vectors and ZPL are the same.

## Risks

- **A reference to the old name is missed.** The compiler finds most of them. The name of the embedded dictionary is only checked when the program runs; the GS1 tests use it. A final search for `Barcoded` must show only the original author's credit, historical documents, and the explanation of the change of name.
- **The name is taken before the first package.** Only publishing prevents it.
- **Trademarks.** A quick search found "QuietZone" and "Quiet Zone" marks in other areas (building acoustics, hearing aids), and no barcode library with the name. The European and Portuguese registers were not checked. This is not legal advice.

## Acceptance

- The solution builds for all targets with 0 warnings, and all existing tests pass. The tests change only in names.
- A C# and a VB.NET program that use only the new names work.
- `dotnet pack` gives the two packages with version, authors, licence, description, icon, README, `LICENSE` and notices. Only `QuietZone` depends on SkiaSharp.
- The search described in "Risks" finds nothing else.
- The CI passes on the pull request.

## Decisions of the user (2026-12-24)

1. **Authors:** "Brett Reynolds; Joao Machaqueiro", written without the accent.
2. **First version:** `1.0.0`. The packages are created only after the tests with a physical printer.
3. **Removals of point 4:** approved.

## Implementation log

### Rename and package data (2026-12-24): Implemented

Branch: `feature/cr-004-quietzone`.

Done:

- The points of "What changes". The sample values of the demo application changed too, from `Barcoded-123` to `QuietZone-123`.
- Also added: search tags in both packages.

Run:

- `dotnet build QuietZone.sln -c Release`: 0 warnings, 0 errors.
- `dotnet test` on net8.0: 236 passed, 0 failed, 1 skipped.
- `dotnet pack` of both projects: version, authors, licence, description, icon, README, `LICENSE` and notices are in both packages. Only `QuietZone` depends on SkiaSharp. Nothing was published.
- On .NET 8, a C# program that uses only the package `QuietZone.Gs1` and a VB.NET program that uses the package `QuietZone` compiled and ran.
- Search for `Barcoded` outside the historical documents: only the credit to the original project and the explanation of the change of name.

Not run:

- The tests ran on .NET 8 only. The demo application was built, not launched.
- How nuget.org shows the README and the icon was not checked.

## Not in this change

- Publishing the packages. The user will do it only after the tests with a physical printer ([[10-Development/Physical-Tests]]).
- Help text in the editor for users of the packages (the XML documentation file). A trial gave about 660 warnings for members without a comment and about 80 for comments with errors, so it needs its own work.
- Reading barcodes, typed values and changing values: CR-005. The input for it is in [[05-Requirements/Change-Requests/CR-003-GS1-Package-Split]].

## Related records

- [[05-Requirements/Change-Requests/CR-003-GS1-Package-Split]]: created the two packages and listed the missing package data.
- [[07-Audits/Findings/FIND-017]]: files that nothing uses.
- [[10-Development/Dependencies]]
