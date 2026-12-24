---
id: FIND-019
title: "The constructor's 14-case `switch` maps to only 4 encoders"
type: finding
audit: AUD-2026-001
original_number: 19
severity_group: Nice to have
status: "Fixed"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-019: The constructor's 14-case `switch` maps to only 4 encoders

- Source: item 19 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Nice to have.
- Locations cited by the report: `Barcoded/LinearBarcode.cs:115-162`
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-12-24: the cases are grouped by encoder. The solution builds and the tests of all the symbologies pass. Status: Fixed.
