---
id: FIND-009
title: "Text is drawn half a character too far left"
type: finding
audit: AUD-2026-001
original_number: 9
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-009: Text is drawn half a character too far left

- Source: item 9 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:323-326, 338-341, 351-354, 522-526`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: not reproduced. The finding is about text position in the drawn image, which needs a visual or pixel check that was not done. Status unchanged (Open, per report, not reassessed).
- 2026-12-24: reproduced with tests that measure the pixels, then fixed. The digits of EAN-13 and EAN-8 and the encoding row were 14 pixels too far left with a 50 pixel font. The text is now drawn at the middle of its cell. Tests, which failed before the change (.NET 8) and pass on the three builds: `Digits_are_centred_below_their_bars`, `Characters_of_the_encoding_row_are_centred` in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
