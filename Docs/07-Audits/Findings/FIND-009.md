---
id: FIND-009
title: "Text is drawn half a character too far left"
type: finding
audit: AUD-2026-001
original_number: 9
severity_group: Must fix
status: "Open (per report, not reassessed)"
request_origin: "Proposed by the assistant"
approval_status: "Not established"
tags:
  - finding
---

# FIND-009: Text is drawn half a character too far left

- Source: item 9 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/LinearRenderer.cs:323-326, 338-341, 351-354, 522-526`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: no remediation was requested or approved. Whether and how to fix it is the user's decision.

## Reassessment log

- 2026-11-16: not reproduced. The finding is about text position in the drawn image, which needs a visual or pixel check that was not done. Status unchanged (Open, per report, not reassessed).
