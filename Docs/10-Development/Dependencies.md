---
title: Dependencies
type: development
status: current
updated: 2026-12-29
tags:
  - development
---

# Dependencies

From the project files (read on 2026-11-16; the split into two projects added on 2026-12-24):

- `QuietZone/QuietZone.csproj`: `SkiaSharp` `[3.119.0,5.0.0)` (the only package reference; see [SkiaSharp versions](#skiasharp-versions)) and a project reference to `QuietZone.BarcodeCore`; targets `netframework4.6.2` ([[08-Issues-Risks/Technical-Debt/DEBT-001-Target-Framework-Alias]]), `netstandard2.0` and `net8.0`; Release builds use `DebugType` none.
- `QuietZone.BarcodeCore/QuietZone.BarcodeCore.csproj`: no package or project references (the build stops with an error if one is added); the same three targets; Release builds use `DebugType` none.
- `Directory.Build.props`: the data that both packages share (version, authors, licence `GPL-3.0-only`, address and README). The description and the tags are in each project.
- `QuietZone.Tests` (xUnit, ZXing.Net; the shared settings are in `QuietZone.Tests/Tests.props`) runs the tests against two builds of the library: on `net48`, the .NET Framework 4.6.2 build; on `net8.0`, the .NET 8 one. `QuietZone.Tests.NetStandard` has no tests of its own: it runs the same files on .NET 8 against the .NET Standard 2.0 build. A test checks that each run loads the build that it is meant to test. All of them: `dotnet test QuietZone.sln`.
- The .NET Framework run needs Windows. `QuietZone.Tests/net48.config` stops the tests from getting the binding redirects of the test runner, which make SkiaSharp fail to load.
- Embedded in `QuietZone.BarcodeCore.dll` (in the main DLL from CR-002 until CR-003): the GS1 Barcode Syntax Dictionary (Apache-2.0). Licences of third-party material: [THIRD-PARTY-NOTICES.txt](../../THIRD-PARTY-NOTICES.txt), which `dotnet pack` puts, with `LICENSE`, in both packages (`QuietZone` and `QuietZone.BarcodeCore`).

## SkiaSharp versions

Requested by the user on 2026-12-29: one package that works with SkiaSharp 3.119.0 and with 4.x.

- The library is compiled with 3.119.0, the lowest version of the range, and the program that uses it can choose any version up to the last 4.x. Do not compile it with 4.x: `SKCanvas.DrawBitmap` with `SKSamplingOptions`, which 4.x recommends, does not exist in 3.119.0.
- 5.0 is out of the range because it can remove the methods that are obsolete in 4.x and that the library uses (`DrawBitmap` and `DrawText` without the new parameters).
- `SkiaSharpTestVersion` (`QuietZone.Tests/Tests.props`) runs the tests with another version, without compiling the library with it: `dotnet test QuietZone.Tests -p:SkiaSharpTestVersion=4.159.0`.
- The job `skiasharp-4` of the CI runs the tests with the latest 4.x, on Windows and Linux, on each pull request and every Monday. If only that job fails, a new version of SkiaSharp changed something.
- Checked on 2026-12-29 with 3.119.0 and 4.159.0, not with the versions between them: all the tests pass, and 938 images (all the symbologies, rotations and label positions) have the same pixels.

Build status: the solution was not built with its own configuration during the documentation set-up. Only a copy targeting `net8.0` was compiled and run for observation ([[00-Project/Scope]]).

The upstream SkiaSharp migration is recorded in [[00-Project/Project-History]].
