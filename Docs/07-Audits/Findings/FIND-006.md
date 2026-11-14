---
id: FIND-006
title: "Unknown names quietly fall back to a default"
type: finding
audit: AUD-2026-001
original_number: 6
severity_group: Must fix
status: "Confirmed (reproduced on a copy; not fixed)"
request_origin: "Proposed by the assistant"
approval_status: "Not established"
tags:
  - finding
---

# FIND-006: Unknown names quietly fall back to a default

- Source: item 6 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearBarcode.cs:198-235`, `Barcoded/LinearEncoder.cs:125-152`, `Barcoded/ImageHelpers.cs:74-94`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: no remediation was requested or approved. Whether and how to fix it is the user's decision.

## Reassessment log

- 2026-11-16: reproduced. (a) the string symbology `EAN-13` gave `Code128BAC`; (b) `SetHumanReadablePosition("2")` gave `Hidden` while `"Below"` gave `Below`; (c) `SaveImage("GIF")` returned bytes starting with the PNG signature. The claim that VB converts the enum to the string `"2"` was not tested. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
