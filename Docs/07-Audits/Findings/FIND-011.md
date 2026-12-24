---
id: FIND-011
title: "Changing `WideBarRatio` after the first image does nothing"
type: finding
audit: AUD-2026-001
original_number: 11
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-011: Changing `WideBarRatio` after the first image does nothing

- Source: item 11 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/Code39Encoder.cs:344-349`, `Barcoded/Interleaved2of5Encoder.cs:109-114`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. Code 39 `ABC`: width 237 with the default ratio 3; after setting `WideBarRatio` to 2 on the same object: 237; a fresh object with ratio 2: 192. Same numbers as the report. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. Code 39 and Interleaved 2 of 5 build the bar patterns every time. Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `Reused_object_gives_the_same_image_as_a_new_one`, `Wide_bar_ratio_can_change_in_interleaved_2_of_5` in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
