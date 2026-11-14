---
title: Documentation progress
type: work-log
status: current
updated: 2026-11-16
tags:
  - project
  - progress
---

# Documentation progress

## Done (2026-11-16)

- Discovery, clarification, architecture approved by the user with changes; structure created in `Docs/`.
- Reports imported by moving: [[07-Audits/Audit-Records/AUD-2026-001]] (18 findings as separate files) and [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]].
- Project, architecture, application, ZPL, dependency and reference documents written from the sources listed in [[00-Project/Scope]].
- Findings FIND-001 to FIND-008, FIND-010 and FIND-011 reproduced on a copy of the code outside the project (2026-11-16) and marked "Confirmed"; FIND-009 not reproduced (needs a visual check).

## Pending (user decisions or inputs)

- `netframework4.6.2` ([[08-Issues-Risks/Technical-Debt/DEBT-001-Target-Framework-Alias]]): decided on 2026-11-16 to leave it unchanged; nothing pending.
- Decide on the four proposed ZPL findings ([[07-Audits/Follow-Up/Proposed-Findings]]).
- Decide whether `Manuals/` should be kept out of version control ([[12-References/External-Documentation]]).
- Sessions from the user's previous computer to complete [[00-Project/Project-History]].
- Add the new files (`Docs/`, `Manuals/` as the user decides) to Git: the user makes the commits.

## Next

- 2D barcode work (CR-001) when the user continues it: record the approved decisions as ADRs and approved requirements.
- Reassess findings with evidence as they are fixed (statuses: Fixed pending verification, then Verified only with a test or the user's confirmation).
- Review ZPL generation once the user decides what `ZplEncode` should produce.
