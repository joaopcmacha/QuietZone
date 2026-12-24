---
id: FIND-007
title: "JPEG files lose their DPI"
type: finding
audit: AUD-2026-001
original_number: 7
severity_group: Must fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-007: JPEG files lose their DPI

- Source: item 7 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Must fix.
- Locations cited by the report: `Barcoded/ImageDpiInjector.cs:44-75`
- The report states that this item was confirmed by running a copy of the library in a scratch project (not re-checked on import).
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-11-16: reproduced. A JPEG at 300 dpi contains two JFIF blocks: units 1 with 300x300, then units 0 with 1x1 (which block comes from the library and which from the encoder was not determined; the report says the second is the encoder's). Windows GDI+ (System.Drawing) read the JPEG as 96x96 dpi; the PNG was read as about 300 dpi. Run on 2026-11-16 on a copy of the library source outside the project (working tree equal to commit `1504dfb` apart from line endings), net8.0, SkiaSharp 3.119.0, .NET SDK 10.0.404; public API only. Evidence label: observed by execution of a copy. Status: Confirmed. Nothing in the project was changed and no fix exists.
- 2026-12-24: reproduced again on the current code, then fixed. The DPI is written in the JFIF block that Skia creates. A JPEG without that block still gets a new one. Windows (System.Drawing) now reads 300 dpi from linear and QR Code images saved at 300 dpi. Tests, which pass on the three builds (the ones that show the fault failed before the change, on .NET 8): `Jpeg_has_jfif_header_with_dpi`, `Jpeg_without_jfif_block_gets_one_and_the_input_is_not_changed` in [ImageOutputTests.cs](../../../QuietZone.Tests/ImageOutputTests.cs). Status: Verified.
