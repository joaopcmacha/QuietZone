---
id: FIND-002
title: "Interleaved 2 of 5 hangs forever on input with no digits"
type: finding
audit: AUD-2026-001
original_number: 2
severity_group: Must fix
status: "Confirmed (reproduced on a copy; not fixed)"
request_origin: "Proposed by the assistant"
approval_status: "Not established"
tags:
  - finding
---

# FIND-002: Interleaved 2 of 5 hangs forever on input with no digits

- Source: item 2 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:545-556`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: no remediation was requested or approved. Whether and how to fix it is the user's decision.

## Reassessment log

- 2026-11-16: reproduced. `I2of5` with `N/A`: reading `Image` did not finish within 8 s (run in a task; the process was then ended). The report says it was still running after 5 s. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
