---
id: FIND-018
title: "Font fitting tries every size from 1 to 100"
type: finding
audit: AUD-2026-001
original_number: 18
severity_group: Nice to have
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-018: Font fitting tries every size from 1 to 100

- Source: item 18 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Nice to have.
- Locations cited by the report: `Barcoded/ImageHelpers.cs:32-48`, `Barcoded/LinearRenderer.cs:404`
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-12-24: fixed. The font is measured at the largest size and then close to the size that fits, and the bars share one paint. Measured on .NET 8 (400 images saved as PNG): 1.67 ms before and 1.53 ms after with a label, 2.42 ms and 2.10 ms with the encoding row too. The gain is smaller than the report estimated, because most of the time is now in the drawing and the PNG. With this change alone, 317 of 449 sample images are the same and the other 132, the centred labels, moved 1 pixel. Status: Verified.
