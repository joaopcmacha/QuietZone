---
title: Documentation progress
type: work-log
status: current
updated: 2026-12-30
tags:
  - project
  - progress
---

# Documentation progress

## Done (2026-11-16)

- Discovery, clarification, architecture approved by the user with changes; structure created in `Docs/`.
- Reports imported by moving: [[07-Audits/Audit-Records/AUD-2026-001]] (18 findings as separate files) and [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]].
- Project, architecture, application, ZPL, dependency and reference documents written from the sources listed in [[00-Project/Scope]].
- Findings FIND-001 to FIND-008, FIND-010 and FIND-011 reproduced on a copy of the code outside the project (2026-11-16) and marked "Confirmed"; FIND-009 not reproduced (needs a visual check).

## Done (2026-12-22)

- [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]] approved by the user. Step 0, phase 1 (dictionary and parser), phase 2 (linters), phase 3 (validator), phase 4 (element string and GS1 QR Code), phase 5 (GS1-128), phase 6 (Digital Link on the engine), phase 7 (demo application) and phase 8 (documentation) done.
- QR, documentation and CR-002 branches joined into `feature/gs1-syntax-engine`.

## Pending (user decisions or inputs)

- `netframework4.6.2` ([[08-Issues-Risks/Technical-Debt/DEBT-001-Target-Framework-Alias]]): decided on 2026-11-16 to leave it unchanged; nothing pending.
- Physical tests: PT-01 to PT-13 were run on 2026-12-30. PT-06 and PT-08 found errors, which were corrected in the library and tested again. What was not tested is in [[07-Audits/Follow-Up/Open-Findings]] ([[10-Development/Physical-Tests]]).
- Sessions from the user's previous computer to complete [[00-Project/Project-History]].

## Next

- CR-002 is implemented and merged into `master` (2026-12-24). Compressed Digital Link (phase 9) was rejected by the user.
- [[05-Requirements/Change-Requests/CR-003-GS1-Package-Split|CR-003]] (GS1 engine in its own package): approved by the user and implemented on 2026-12-24.
- [[05-Requirements/Change-Requests/CR-004-Rename-To-QuietZone|CR-004]] (rename to QuietZone and package data): approved by the user and implemented on 2026-12-24.
- [[05-Requirements/Change-Requests/CR-005-Typed-Values-And-Changing-Data|CR-005]] (typed values and changing data): approved by the user and implemented on 2026-12-24, in four phases.
- [[05-Requirements/Change-Requests/CR-006-Readings|CR-006]] (reading scanned data of several symbologies): approved by the user and implemented on 2026-12-24, in three phases. Tested with a real scanner on 2026-12-30 (PT-08 in [[10-Development/Physical-Tests]]): correct, except a UPC-A sent with 12 digits, which was an error and is now read as `UpcA`.
- [[05-Requirements/Change-Requests/CR-008-Messages-In-Several-Languages|CR-008]] (error messages in several languages): approved by the user and implemented on 2026-12-26. Tests (Release): 0 failed; 705 passed with .NET Framework, 706 with .NET Standard and 706 with .NET 8.
- [[05-Requirements/Change-Requests/CR-009-GS1-DataBar|CR-009]] (GS1 DataBar, stacked included) and [[05-Requirements/Change-Requests/CR-010-Order-Of-The-AIs|CR-010]] (order of the AIs): approved by the user and implemented on 2026-12-29. Tests: 0 failed; 950 passed with .NET Framework, 951 with .NET Standard and 951 with .NET 8. The GS1 DataBar was read by a real scanner, from paper, on 2026-12-30: PT-11.
- Third audit: requested by the user on 2026-12-26. Its findings 1 to 8 were corrected on the same day, and `HeightRule`, the rule for the minimum height, was added at the request of the user. Tests after it: 0 failed; 734 passed with .NET Framework, 735 with .NET Standard and 735 with .NET 8.
- 2D barcode work (CR-001) when the user continues it: record the approved decisions as ADRs and approved requirements.
- Audit findings FIND-001 to FIND-011, FIND-015 and FIND-016: fixed on 2026-12-24, approved by the user ([[07-Audits/README]]). Tests (Release): 0 failed and 0 skipped in each of the three builds; 605 passed with .NET Framework, 606 with .NET Standard and 606 with .NET 8.
- Long guard bars of EAN and UPC (GS1 General Specifications 5.2.3.2) and smaller first and last digits of UPC-A (5.2.5): requested by the user and implemented on 2026-12-24 ([[04-Applications/QuietZone]]). Tests after it: 0 failed; 615 passed with .NET Framework, 616 with .NET Standard and 616 with .NET 8.
- Colours of the bars and the background, with transparency in PNG: requested by the user and implemented on 2026-12-24 ([[04-Applications/QuietZone]]). Tests after it: 0 failed; 624 passed with .NET Framework, 625 with .NET Standard and 625 with .NET 8. Read by a real scanner on a screen on 2026-12-30, not on colour paper.
- Second audit and the rest of the first one: requested by the user on 2026-12-24. Its problems 1 to 8, 10 and 13, and FIND-013, FIND-014 and FIND-017 to FIND-019, were corrected on the same day. Tests after it: 0 failed; 674 passed with .NET Framework, 675 with .NET Standard and 675 with .NET 8. What is still open is in [[07-Audits/Follow-Up/Open-Findings]].
- Open findings that should be corrected: requested by the user on 2026-12-24. Points 4 to 10 of that day's list were corrected, and point 11, the test on Linux, was done: the 686 tests pass on Ubuntu 24.04. Tests after it: 0 failed; 685 passed with .NET Framework, 686 with .NET Standard and 686 with .NET 8. The ZPL and the encoded value of 5600 random values, and 1164 of 1392 sample images and errors, are the same as before; the other 228 are the new error of `HumanReadableValue`.
- Review of the code given by the user on 2026-12-30: each point was checked against the code. Decided by the user and done on the same day: the text of the label cut on the right, the checks of `Domain`, `]E0` with 8 digits, a repeated AI in a Digital Link and in `Gs1ElementString.Add`, `SaveImage` in every kind of barcode, and this documentation ([[07-Audits/Follow-Up/Open-Findings]]). Tests after it: 0 failed; 993 passed with .NET Framework, 994 with .NET Standard and 994 with .NET 8.
- Review ZPL generation once the user decides what `ZplEncode` should produce. Left for later by the user on 2026-12-30.
