---
id: FIND-015
title: "The EAN-13 left quiet zone can be too small"
type: finding
audit: AUD-2026-001
original_number: 15
severity_group: Should fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-015: The EAN-13 left quiet zone can be too small

- Source: item 15 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Should fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:98`
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-12-24: reproduced with a test, then fixed. The GS1 General Specifications 26.0, table 5-44 (section 5.12.3.1, PDF page 410), ask for 11X on the left of EAN-13, 9X for UPC-A and 7X for EAN-8. The margin of EAN-13 is now at least 11X, on both sides, because the image is symmetric. The images of the other symbologies did not change. Test, which failed for EAN-13 before the change (.NET 8) and passes on the three builds: `Quiet_zone_is_large_enough` in [LinearBarcodeTests.cs](../../../QuietZone.Tests/LinearBarcodeTests.cs). Status: Verified.
