---
title: Project history
type: history
status: current
updated: 2026-11-16
tags:
  - project
  - history
---

# Project history

Sources: the Git log of this repository (hash and date only; commit messages are not formal decisions and a commit does not prove that a requirement was approved) and the two earlier user sessions about this folder that were available on 2026-11-16. No conversation is linked or identified here.

## Git history until 2026-11-16 (19 commits, no tags)

Upstream author, 2019-2020:

- `85c6230` 2019-04-15: initial commit.
- `795dbbc` 2019-07-21: test project removed.
- `a418a89`, `b12d855` 2019-07-23: XML comments updated; .NET Framework target changed to 4.
- `8ec1595`, `25784ba`, `e917995`, `a0d0086`, `209552f` 2019-07-25: README updates.
- `f708e24` 2019-08-07: new symbologies EAN-13, EAN-8, UPC-A and Interleaved 2 of 5.
- `67cb39c`, `07e4227`, `7ea1970` 2019-08-07: merge and README updates.
- `6ae2734` 2020-04-22: improvements to exception handling.

This fork, 2025:

- `9860a80` 2025-06-07: converted to .NET 8 with the Upgrade Assistant.
- `238e309` 2025-06-07: migrated to SkiaSharp.
- `ccc03a5` 2025-06-07: README update.
- `c13a773` 2025-06-12: "Broader compatibility".
- `1504dfb` 2025-06-24: README update.

`Manuals/` and the two reports now in this documentation are not tracked by Git at the time of writing.

## User sessions (summaries)

- 2026-11-04, comparison of two folders: the user asked whether the code in an older local folder was newer than the code in this repository folder. Request origin: Requested by the user. The assistant's conclusion (by reading code, without building) was that this repository was the newer one, because the other folder held an unfinished migration from System.Drawing to SkiaSharp. The other folder no longer exists (stated by the user on 2026-11-16), so that conclusion cannot be rechecked. Approval: not applicable (analysis only).
- 2026-11-04/05, audit: the user ran a whole-repository audit and asked for the report to be written to a Markdown file. Request origin: Requested by the user. Result: [[07-Audits/Audit-Records/AUD-2026-001]]. No finding was approved or rejected by the user in the sessions read; approval status: Not established.
- 2026-11-05, 2D barcodes: the user asked what would have to change to add 2D barcode support (QR code, GS1 DataBar and others) and then asked for the report to be saved. Request origin: Requested by the user (a question). Result: [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]]. The proposed design is Proposed by the assistant; approval status: Not established. The user states that this work will continue in later sessions.

## 2026-11-16 events (user statements)

- The Git repository was set up for this folder (remotes: `origin` is the user's fork, `upstream` is the original project).
- The ZPL manual was added to `Manuals/`; the purpose of the ZPL output was stated (see [[00-Project/Overview]]).
- No client and no stakeholders exist; the project continues a tool that its original developer no longer updates.

## Not covered

Other sessions will be analysed later by the user's request; they are kept on the user's previous computer. Until then, the history above may omit requests or approvals. Absence from this page is not proof that something was never requested.
