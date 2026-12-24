---
id: FIND-013
title: "No real tests"
type: finding
audit: AUD-2026-001
original_number: 13
severity_group: Should fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-013: No real tests

- Source: item 13 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Should fix.
- Locations cited by the report: Whole repo (as stated by the report).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-12-24: the test project exists since CR-002 and has the checks that the report asks for: `EncodedValue` of EAN-13, UPC-A, EAN-8 and I2of5C, and the regression checks of findings 1, 3, 4 and 10. The two that were missing were added in [VectorTests.cs](../../../QuietZone.Tests/VectorTests.cs), with the patterns of the standards: `Code128_has_the_bars_of_the_standard` and `Code39_with_check_digit_has_the_bars_of_the_standard`. 674 tests pass with .NET Framework, 675 with .NET 8 and 675 with .NET Standard. Status: Verified.
