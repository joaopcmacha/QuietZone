---
id: FIND-016
title: "The same two methods are copied four times"
type: finding
audit: AUD-2026-001
original_number: 16
severity_group: Should fix
status: "Fixed"
request_origin: "Proposed by the assistant"
approval_status: "Not established"
tags:
  - finding
---

# FIND-016: The same two methods are copied four times

- Source: item 16 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Should fix.
- Locations cited by the report: `Barcoded/Code128Encoder.cs:335-362`, `Barcoded/Code39Encoder.cs:117-144`, `Barcoded/Ean138Encoder.cs:146-173`, `Barcoded/Interleaved2of5Encoder.cs:80-107`
- Remediation: done on 2026-12-24 as part of [[07-Audits/Findings/FIND-004]], which had to change the four copies.

## Reassessment log

- 2026-12-24: the four copies were removed. One method, `SetSizes` in [LinearEncoder.cs](../../../QuietZone/LinearEncoder.cs), replaces them. Status: Fixed.
