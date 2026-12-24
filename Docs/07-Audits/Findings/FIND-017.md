---
id: FIND-017
title: "Dead code and stray files"
type: finding
audit: AUD-2026-001
original_number: 17
severity_group: Should fix
status: "Fixed"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-017: Dead code and stray files

- Source: item 17 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Should fix.
- Locations cited by the report: Various (as stated by the report).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: `Barcoded/Barcoded.nuspec`, `NewReport1.upgrade.json`, `Barcoded/Barcoded.sln` and `<ApplicationIcon>` in `Barcoded/Barcoded.csproj` are still present (read in the file list and source). The other items of the report were not rechecked. Status unchanged.
- 2026-12-24: removed `GetCharacterType` (one line in the EAN encoder now), `WriteImageToFile`, the empty `LinearVectors()` constructor, the `SAB` and `SBA` entries, the commented-out `switch`, and the unused `using` lines, variable and `dpi` parameters. The stray files of the report no longer exist. `InjectPhysChunk` is private. The solution builds without warnings, and `ZplEncode`, `EncodedValue` and the width of 5600 random values are the same as before. Status: Fixed.
