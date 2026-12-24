---
title: External documentation
type: reference-register
status: current
updated: 2026-11-16
tags:
  - references
---

# External documentation

## Manufacturer document: ZPL guide

- Document: "ZPL II, ZBI 2, Set-Get-Do, Mirror, WML Programming Guide", reference `P1134473-11EN Rev A`, Zebra Technologies, copyright date printed as 2026/07/05.
- Applies to: the ZPL language used by Zebra printers (and by printers that emulate it, according to the user). No printer model or firmware is identified, so it is not linked to an equipment record.
- Location: [zpl-zbi2-pg-en.pdf](../../Manuals/zpl-zbi2-pg-en.pdf), file size 17 576 408 bytes, file date 2026-11-16, 1769 pages (text extraction page count). Placed there by the user on 2026-11-16. The original is not copied; this register points to it and the link breaks if the file is moved.
- Summary and the pages read: [[02-Architecture/ZPL-Language-Reference]].
- Licence warning: the manual carries a proprietary statement that limits reproduction and disclosure to other parties without the manufacturer's written permission. The `Manuals/` folder is not tracked by Git (checked 2026-11-16) and the repository has a remote on GitHub (`origin`). Adding the PDF to a public repository could be a redistribution; whether to exclude it from version control is the user's decision (no Git configuration was changed).

## Upstream project

- GitHub `brettreynolds/Barcoded-dotNet-Framework`: the original library this fork continues (the Git remote `upstream` and [README](../../README.md) name it). Its last commit is `6ae2734` (2020-04-22). Not read online during the documentation set-up.

## Licence

- [LICENSE](../../LICENSE): GPL-3.0 text.
- [THIRD-PARTY-NOTICES.txt](../../THIRD-PARTY-NOTICES.txt): GS1 material (Apache License 2.0) and the QR encoder by Project Nayuki (MIT).

## GS1

- GS1 Barcode Syntax Dictionary: `github.com/gs1/gs1-syntax-dictionary`, commit `d8d212a56f1c11d50fdd1a43ed6bb5176f64554e`, retrieved 2026-12-22.
- GS1 Barcode Syntax Engine: `github.com/gs1/gs1-syntax-engine`, retrieved 2026-12-22. Only its tests were used, as data.
- GS1 vocabulary: `https://ref.gs1.org/ai/?format=text/turtle`, version 1.2, retrieved 2026-12-22. An extract is used by the tests. Licence: Apache 2.0. The Turtle file does not state it; the JSON-LD file of the same address does (`schema:license` of `https://ref.gs1.org/ai`), with the same version, date and data (checked 2026-12-24).
- GS1 General Specifications 26.0 and GS1 Digital Link Standard 1.1.1: copyrighted PDF files, kept on the user's computer and not in the repository.
