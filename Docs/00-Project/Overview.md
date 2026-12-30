---
title: Project overview
type: project-overview
status: current
updated: 2026-12-30
tags:
  - project
---

# Project overview

## What it is

QuietZone is a C#/.NET library that draws barcodes as images, and reads, checks and writes GS1 data. It draws linear barcodes, QR Codes and GS1 DataBar. For the linear ones it can also return the bar and space widths ([[04-Applications/QuietZone|vectors]]) and, as for QR Codes, a string with the encoded data for Zebra ZPL label printers ([[02-Architecture/ZPL-Output]]). Details of the code are in [[04-Applications/QuietZone]] and [[02-Architecture/System-Overview]].

Linear barcodes, from the `Symbology` enum in [Enums.cs](../../QuietZone/Enums.cs), where each one has a comment:

- `Code128ABC`, `Code128BAC`, `Code128AB` and `Code128BA`: Code 128. The letters say which subsets it uses and which it prefers. `Code128BAC` is the usual choice.
- `GS1128`: GS1-128.
- `Code39`, `Code39Full`, `Code39C` and `Code39FullC`: Code 39, `Full` with all the ASCII characters and `C` with check digit.
- `I2of5` and `I2of5C`: Interleaved 2 of 5, `C` with check digit.
- `Ean13`, `UpcA` and `Ean8`.

The others have their own classes:

- `QrCodeBarcode`: QR Code, GS1 QR Code and QR Code with a GS1 Digital Link.
- `DataBarBarcode`: the six types of GS1 DataBar in `DataBarType`.

## Origin

- The library continues an existing open-source tool: the upstream project is `brettreynolds/Barcoded-dotNet-Framework` on GitHub (named in [README](../../README.md) and in the Git remote called `upstream`). The last upstream commit is `6ae2734` (2020-04-22).
- This repository is a fork (Git remote `origin`). Its own commits start on 2025-06-07: conversion to .NET 8 with the Upgrade Assistant (`9860a80`) and migration to SkiaSharp (`238e309`). Commit messages are history, not decisions (see [[00-Project/Project-History]]).

## Licence

GPL-3.0: the licence text is in [LICENSE](../../LICENSE) and `Directory.Build.props` declares `GPL-3.0-only`. `AUD-2026-001` ([[07-Audits/Audit-Records/AUD-2026-001]]) adds a remark that closed-source software that distributes the library has GPL obligations; that remark is the report's, not a legal opinion confirmed by the project.

## Technology (from the project files)

- `QuietZone/QuietZone.csproj`: SDK-style class library, C#; `TargetFrameworks` = `netframework4.6.2;netstandard2.0;net8.0`; a project reference to `QuietZone.BarcodeCore` and one package reference, `SkiaSharp` (3.119.0 or 4.x). See [[08-Issues-Risks/Technical-Debt/DEBT-001-Target-Framework-Alias]] for the first target.
- `QuietZone.BarcodeCore/QuietZone.BarcodeCore.csproj`: class library with the GS1 engine ([[02-Architecture/GS1-Engine]]); same targets, no package or project references.
- `QuietZone.sln` (root) lists `QuietZone`, `QuietZone.BarcodeCore`, `QuietZone.Tests`, `QuietZone.Tests.NetStandard` and `QuietZone.TestApp`.
- Details and dependencies: [[10-Development/Dependencies]].

## Stated purpose of the ZPL output (user, 2026-11-16)

The user stated that the ZPL output is meant to make it possible to generate the correct command to print a barcode with the ZPL language of Zebra printers (many other printers also emulate ZPL). This is a statement of purpose, not an approved requirement. What the library generates today differs from a complete command, and on 2026-12-30 the user left that decision for later; see [[02-Architecture/ZPL-Output]] and [[07-Audits/Follow-Up/Proposed-Findings]]. The printer language itself is summarised in [[02-Architecture/ZPL-Language-Reference]].

## Not known

- Which printer models and firmware will receive the ZPL; the manufacturer manual that is stored in the project covers the language, not a specific model ([[12-References/External-Documentation]]).
- When the packages are published: the user decided (2026-12-24) to do it only after the tests with a physical printer. They were run on 2026-12-30 ([[10-Development/Physical-Tests]]); the packages are not published yet.
