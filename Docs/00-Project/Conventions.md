---
title: Documentation conventions
type: governance
status: current
updated: 2026-11-16
tags:
  - project
  - governance
---

# Documentation conventions

## Governance decision

On 2026-11-16 the user chose to keep all documentation governance in the documentation skill and not to create `AGENTS.md` or a separate project configuration file.

## Commits

Agents must not make Git commits. When documentation or code changes should be committed, the agent says so and the user makes the commit. This rule was stated by the user on 2026-11-16.

## Language and format

- Documentation language: English (chosen by the user). Code symbols, identifiers and API names stay as in the source.
- Markdown with Obsidian wikilinks between documents. Source files are linked with standard relative Markdown links (for example `../../QuietZone/Enums.cs`). No absolute paths, drive letters or links to previous conversations.
- Files are UTF-8 with CRLF line endings. The Git settings are `core.autocrlf=true` and `* text=auto`, so Git may show files as modified when only line endings differ.

## Identifiers

`AUD-2026-001` (audit), `FIND-001` (finding; numbers equal the item numbers of the imported report), `CR-001` (change request), `DEBT-001` (technical debt). New ones continue each series and are never reused. No `EQ-` (equipment) record exists because no printer model is identified.

## Status vocabulary

Origin and approval (used in `request_origin` and `approval_status`):

- Requested by the user
- Approved by the user
- Rejected by the user
- Proposed by the assistant
- Derived from code (not confirmed)
- Not established

Implementation state is a separate field: Not implemented, Implemented, Fixed (pending verification), Verified. Nothing is "Verified" unless a test, a reproduction or the user confirms it. Running a copy of the code outside the project (for example in a scratch folder) is allowed (user, 2026-11-16). A finding or other point reproduced that way may be recorded as confirmed or verified, stating the evidence (what was run, date, runtime); the label "observed by execution of a copy" stays on the evidence, and a requirement is not "Verified" by it.

Finding status: imported findings use "Open (per report, not reassessed)" until they are reassessed with evidence; a finding reproduced on a copy of the code uses "Confirmed (reproduced on a copy; not fixed)". The other statuses of the audit rules (Under investigation, Confirmed, In remediation, Fixed, Pending verification, Verified, Accepted risk, False positive, Superseded) are available when a reassessment is recorded.

## Moved files

On 2026-11-16, with the user's authorisation, two files were moved from the project root into this documentation: `AUDIT.md` to [[07-Audits/Audit-Records/AUD-2026-001]] and `2D-SUPPORT.md` to [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]]. Their text was kept unchanged below an added header.

## Manufacturer documents

The ZPL manual stays where the user put it (`Manuals/`) and is catalogued in [[12-References/External-Documentation]], not copied. See the licence warning there.
