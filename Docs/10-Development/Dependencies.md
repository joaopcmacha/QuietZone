---
title: Dependencies
type: development
status: current
updated: 2026-11-16
tags:
  - development
---

# Dependencies

From the project files (read on 2026-11-16):

- `Barcoded/Barcoded.csproj`: `SkiaSharp` 3.119.0 (the only package reference); targets `netframework4.6.2` ([[08-Issues-Risks/Technical-Debt/DEBT-001-Target-Framework-Alias]]), `netstandard2.0` and `net8.0`; Release builds use `DebugType` none; `Barcoded.ico` is set as `ApplicationIcon` and included as content (the audit lists the icon setting for a library as dead configuration, [[07-Audits/Findings/FIND-017]]).
- `Barcoded/Barcoded.nuspec`: mentions `System.Drawing` framework assemblies for `net40`, the original author's URLs and `GPL-3.0-only`; whether it is used for packaging is not verified (the audit says the SDK project does not read it).
- `Barcoded.Tests` (net8.0, xUnit, ZXing.Net) was added after this list was made.
- Embedded in the DLL since CR-002: the GS1 Barcode Syntax Dictionary (Apache-2.0). Licences of third-party material: [THIRD-PARTY-NOTICES.txt](../../THIRD-PARTY-NOTICES.txt), which `dotnet pack` puts in the package.

Build status: the solution was not built with its own configuration during the documentation set-up. Only a copy targeting `net8.0` was compiled and run for observation ([[00-Project/Scope]]).

The upstream SkiaSharp migration is recorded in [[00-Project/Project-History]].
