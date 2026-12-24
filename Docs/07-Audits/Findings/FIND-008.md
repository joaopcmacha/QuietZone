---
id: FIND-008
title: "BMP crashes"
type: finding
audit: AUD-2026-001
original_number: 8
severity_group: Must fix
status: "Confirmed (reproduced on a copy; not fixed)"
request_origin: "Proposed by the assistant"
approval_status: "Not established"
tags:
  - finding
---

# FIND-008: BMP crashes

- Source: item 8 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/ImageWriter.cs:40,75`, `Barcoded/LinearRenderer.cs:157`, `Barcoded/Enums.cs:84`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: no remediation was requested or approved. Whether and how to fix it is the user's decision.

## Reassessment log

- 2026-11-16: `ImageFormat.Bmp` is still declared in [Enums.cs](../../../QuietZone/Enums.cs) (read in the source). Status unchanged; nothing was run. The report cites `Barcoded/Enums.cs:84`, but the current file has 78 lines and declares `Bmp` at line 67, so that line reference does not match the current file (the other line references were not checked).
- 2026-11-16: reproduced. `SaveImage("BMP")` and `SaveImageToFile(..., ImageFormat.Bmp)` both threw `NullReferenceException`. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
