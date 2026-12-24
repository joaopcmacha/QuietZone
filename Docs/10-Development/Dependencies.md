---
title: Dependencies
type: development
status: current
updated: 2026-12-24
tags:
  - development
---

# Dependencies

From the project files (read on 2026-11-16; the split into two projects added on 2026-12-24):

- `QuietZone/QuietZone.csproj`: `SkiaSharp` 3.119.0 (the only package reference) and a project reference to `QuietZone.Gs1`; targets `netframework4.6.2` ([[08-Issues-Risks/Technical-Debt/DEBT-001-Target-Framework-Alias]]), `netstandard2.0` and `net8.0`; Release builds use `DebugType` none.
- `QuietZone.Gs1/QuietZone.Gs1.csproj`: no package or project references (the build stops with an error if one is added); the same three targets; Release builds use `DebugType` none.
- `Directory.Build.props`: the data that both packages share (version, authors, licence `GPL-3.0-only`, address and README). The description and the tags are in each project.
- `QuietZone.Tests` (net8.0, xUnit, ZXing.Net) was added after this list was made.
- Embedded in `QuietZone.Gs1.dll` (in the main DLL from CR-002 until CR-003): the GS1 Barcode Syntax Dictionary (Apache-2.0). Licences of third-party material: [THIRD-PARTY-NOTICES.txt](../../THIRD-PARTY-NOTICES.txt), which `dotnet pack` puts, with `LICENSE`, in both packages (`QuietZone` and `QuietZone.Gs1`).

Build status: the solution was not built with its own configuration during the documentation set-up. Only a copy targeting `net8.0` was compiled and run for observation ([[00-Project/Scope]]).

The upstream SkiaSharp migration is recorded in [[00-Project/Project-History]].
