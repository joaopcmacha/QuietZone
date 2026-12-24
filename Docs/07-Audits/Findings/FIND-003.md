---
id: FIND-003
title: "The label keeps showing the first value"
type: finding
audit: AUD-2026-001
original_number: 3
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-003: The label keeps showing the first value

- Source: item 3 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:206-209`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. Code 128 with the label below the bars: the label was `ABC`; after changing the value to `XYZ` and reading `Image` again, `HumanReadableValue` was still `ABC` while `EncodedValue` was `XYZ`. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. The label text is a local value and is no longer saved in `HumanReadableValue`, which stays as the caller set it. Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `Label_follows_the_value` in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
