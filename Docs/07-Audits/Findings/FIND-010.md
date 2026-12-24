---
id: FIND-010
title: "`MinimumPointWidth` grows on every call"
type: finding
audit: AUD-2026-001
original_number: 10
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-010: `MinimumPointWidth` grows on every call

- Source: item 10 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearBarcode.cs:71-87`, `Barcoded/LinearEncoder.cs:23-49`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. `MinimumPointWidth` read three times on one object (Code 128, `ABC`): 68, 136, 204. The report's numbers (101, 202, 303) came from another input; the growth is the same. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. The symbols of the previous call are cleared before each encoding, not only before an image. Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `MinimumPointWidth_is_stable_across_calls` in [VectorTests.cs](../../../QuietZone.Tests/VectorTests.cs), which was skipped until now. Status: Verified.
