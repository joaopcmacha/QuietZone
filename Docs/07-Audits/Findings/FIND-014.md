---
id: FIND-014
title: "Each image is encoded and decoded three times, and bitmaps are never freed"
type: finding
audit: AUD-2026-001
original_number: 14
severity_group: Should fix
status: "Verified"
request_origin: "Proposed by the assistant"
approval_status: "Approved by the user"
tags:
  - finding
---

# FIND-014: Each image is encoded and decoded three times, and bitmaps are never freed

- Source: item 14 of [[07-Audits/Audit-Records/AUD-2026-001|AUD-2026-001]]. The original description, fix and consequence are kept there verbatim and are not repeated here.
- Report group: Should fix.
- Locations cited by the report: `Barcoded/LinearBarcode.cs:244-296`, `Barcoded/ImageWriter.cs`
- Remediation: approved by the user and done on 2026-12-24.

## Reassessment log

- 2026-12-24: fixed. No image is kept: each call draws a new one, and saving encodes it once. `Image` belongs to the caller. `ImageWriter`, `SkiaExtensions`, `LinearBarcode.ToBitmap` and `LinearEncoder.PropertyChanged` were removed from the public API; the packages were not published yet. Disposing `Image` and then saving ended the process; it is now a test. Tests: `Each_image_belongs_to_the_caller`, `Saving_a_jpeg_does_not_change_the_next_images`, `SaveToFile_uses_the_codec_and_rejects_a_transparent_jpeg` in [ImageOutputTests.cs](../../../QuietZone.Tests/ImageOutputTests.cs). Status: Verified.
