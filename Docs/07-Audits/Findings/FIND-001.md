---
id: FIND-001
title: "Too-long EAN/UPC input becomes a different product number"
type: finding
audit: AUD-2026-001
original_number: 1
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-001: Too-long EAN/UPC input becomes a different product number

- Source: item 1 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/Ean138Validator.cs:5-17`, `Barcoded/LinearHelpers.cs:62`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. Input values from the report: `Ean13` with `05601234567892` gave EncodedValue `0560123456783`; `UpcA` with `0036000291452` gave `003600029143`. Same results as the report. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. Only extra zeros in front are removed. A check digit in the value is compared with the calculated one, and a wrong one is an `ArgumentException`; so is a value with too many digits. Digits are never cut from the end. `Ean13` with `05601234567892` now gives `5601234567892`, and `UpcA` with `0036000291452` gives `036000291452`. A value without the check digit, or shorter, works as before. Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `Ean_and_upc_keep_the_product_number`, `Ean_and_upc_reject_a_wrong_check_digit_or_too_many_digits` in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
