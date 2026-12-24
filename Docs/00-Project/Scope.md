---
title: Scope of the documentation
type: scope
status: current
updated: 2026-12-24
tags:
  - project
  - scope
---

# Scope of the documentation

## Covered

- The library [[04-Applications/QuietZone]] (folders `QuietZone/` and `QuietZone.BarcodeCore/`).
- The ZPL output of the library and the Zebra ZPL language as described by the manual stored in `Manuals/` ([[02-Architecture/ZPL-Output]], [[02-Architecture/ZPL-Language-Reference]]).
- The two existing assistant reports, imported as [[07-Audits/Audit-Records/AUD-2026-001]] and [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]].

## Excluded by the user

Nothing was excluded.

## How the information was gathered (first set-up, 2026-11-16)

- Source files were read selectively. Lists in the documents (symbologies, enums, public members, ZPL control mappings) were taken item by item from their definitions; any list that was not is labelled partial.
- Not read in detail: the drawing code in `LinearRenderer.cs`, the Code 128 analysis and pattern tables, the Code 39 and Interleaved 2 of 5 pattern tables, `ImageDpiInjector.cs`.
- Nothing was built with the project's own solution. To observe the ZPL string, a copy of the library (net8.0 only) was compiled and run outside the project on 2026-11-16 (.NET SDK 10.0.404). Facts obtained this way are labelled "observed by execution of a copy".
- No barcode was scanned and no ZPL was sent to a printer.
- Git history is available from commit `85c6230` (2019-04-15) to `1504dfb` (2025-06-24); there are no tags.
- Earlier user sessions: two sessions about this folder were read (see [[00-Project/Project-History]]). Sessions kept on the user's previous computer are not available yet; the user will ask for them to be analysed later.
