---
id: FIND-005
title: "The font size the caller sets is ignored"
type: finding
audit: AUD-2026-001
original_number: 5
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-005: The font size the caller sets is ignored

- Source: item 5 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:215-224`, `Barcoded/ImageHelpers.cs:32`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. Two objects with the label below, font sizes 6 and 30: the PNG bytes were identical (5208 bytes, same hash), so the size had no effect. The pixel sizes quoted by the report (85 px) were not measured. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. The size is in points and is the maximum: the text is only drawn smaller when it does not fit. It is used for the centred label, the digits of EAN and UPC, and the encoding row. `HumanReadableFontSize` keeps the size that was set. Visible change: labels with the default 12 points are smaller than before. Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `Label_font_size_is_in_points`, `Label_too_wide_for_the_bars_gets_smaller_and_sets_the_flag`, `Encoding_row_font_size_is_used` in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
