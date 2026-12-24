---
id: FIND-004
title: "Settings only ever grow"
type: finding
audit: AUD-2026-001
original_number: 4
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-004: Settings only ever grow

- Source: item 4 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:79-82`, `SetMinXDimension` / `SetMinBarcodeHeight` in all 4 encoders
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. (a) `TargetWidth` 1000 then 300 on one object: width 948 then 948; a fresh object at 300: 237. (b) a long value then `A`: height 170 then 170 (`BarcodeHeight` 170); fresh object: 75. (c) 600 dpi then 200 dpi: width 395 then 395; fresh object at 200: 158. The numbers differ from the report because the inputs differed; the behaviour (values that never go back down) is the same. The `*Changed` flags were not checked. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. The values that the caller sets are kept apart from the ones used, and each image starts from the first. `XDimension` and `BarcodeHeight` still return the value used after an image is generated. `XDimensionChanged`, `BarcodeHeightChanged` and `DpiChanged` go back to `false`. The calculation is now in `LinearEncoder`, once ([[07-Audits/Findings/FIND-016]]). Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `Reused_object_gives_the_same_image_as_a_new_one`, `Changed_flags_compare_the_last_request_with_the_value_used`, `Reading_the_zpl_or_the_width_does_not_change_the_size_of_the_image`. For new objects without a label, 1792 combinations of symbology and settings gave the same image and sizes as before the change in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
