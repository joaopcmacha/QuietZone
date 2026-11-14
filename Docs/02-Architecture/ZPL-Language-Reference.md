---
title: ZPL language reference (manufacturer information)
type: equipment-technical-documentation
status: current
verification_status: "Read by text extraction; some tables garbled"
source_document: zpl-zbi2-pg-en.pdf
updated: 2026-11-16
tags:
  - architecture
  - zpl
  - manufacturer
---

# ZPL language reference (manufacturer information)

This page summarises what the manufacturer's manual says about the commands that matter for printing the barcodes the library can encode. It says nothing about what the project's code does (see [[02-Architecture/ZPL-Output]]) and it is not a replacement for the manual.

## Source

- Document: "ZPL II, ZBI 2, Set-Get-Do, Mirror, WML Programming Guide", reference `P1134473-11EN Rev A`, copyright date printed as 2026/07/05, Zebra Technologies. Catalogued in [[12-References/External-Documentation]] (the original PDF is not copied into this documentation).
- It is a language guide, not the manual of one printer model. The installed printer model and firmware are not known, so features that depend on firmware (for example `^BC` mode `D`, "x.11.x and newer firmware") cannot be assumed for any printer. The user adds that many printers emulate ZPL; the manual does not say which.
- How it was read: the PDF (1769 pages) was converted to text with a text extraction tool and only the sections below were read. Page numbers are the numbers printed in the manual. Table layouts in the extraction are partly garbled; items marked "check the PDF" must be confirmed visually.

## A label, in the examples of the manual (page 104)

A label is written between `^XA` and `^XZ`. In the manual's GS1 example: `^BY2,2.5,193` sets module width, wide-to-narrow ratio and height; `^FO33,400` sets the field position; `^BCN,,N,N,N,A` selects the Code 128 barcode; `^FD>;>80204017773003486100008535>8910001>837252^FS` gives the data and ends the field. The field data of that example starts with `>;>8` (start code C then FNC1).

## Commands

- `^BY` (page 148): default module width in dots (1 to 10; power-up value 2), wide-to-narrow bar ratio (2.0 to 3.0 in steps of 0.1; default 3.0; no effect on fixed-ratio barcodes) and default bar height in dots (power-up value 10). Table 6 shows how the effective ratio depends on the module width.
- `^FD` (page 190): data of a field, up to 3072 bytes; any printable character except the command prefixes `^` and `~`. `^FH` (page 193) lets hexadecimal values be written in the field data after an indicator, `_` by default.
- `^BC` Code 128 (pages 94 to 96): parameters orientation, height, interpretation line, interpretation line above the code, UCC check digit and mode (`N` none, `U` UCC case mode, `A` automatic, `D` UCC/EAN mode on newer firmware). Field data is limited to the label width. Subsets are chosen with invocation codes inside the field data; without a start code, subset B is used. Table 2 lists the invocation codes: `>9` start A, `>:` start B, `>;` start C, `>8` FNC1, `>5`, `>6`, `>7` change to subset C, B and A (the text states that `>7` changes to subset A from subset C); the table itself came out garbled, so check the PDF. Page 96 and later hold the character-set table (Table 3). GS1 examples with FNC1 are on pages 104 and 105. The extracted table also lists a code for printing a literal `>` (`><`); check the PDF before relying on it.
- `^B3` Code 39 (pages 70 and 71): parameters orientation, Mod-43 check digit (Y or N), height, interpretation line and line above the code. The printer generates the start and stop character (`*`). The full 128-character ASCII set can be encoded with paired characters (Table 1, page 71 onward, for example `$A` for SOH; not transcribed here). Print ratio 2.0:1 to 3.0:1.
- `^B2` Interleaved 2 of 5 (pages 68 and 69): the number of digits must be even and the printer adds a leading 0 when it receives an odd number. It uses a Mod 10 check digit; the check-digit parameter is part of the command. Print ratio 2.0:1 to 3.0:1.
- `^BE` EAN-13 (page 109): field data is exactly 12 characters; ZPL II truncates or pads on the left with zeros to reach that length. The check digit is Mod 10.
- `^BU` UPC-A (page 142): field data is exactly 11 characters; truncated or padded on the left with zeros.
- `^B8` EAN-8 (page 83): field data is exactly 7 characters; padded or truncated on the left with zeros.

Parameter defaults that are not stated above are not unambiguous in the extracted text; use the PDF.

## Not read

Everything else in the guide: other symbologies (including the 2D ones that [[05-Requirements/Change-Requests/CR-001-2D-Barcode-Support]] mentions: `^BQ`, `^BX`, `^B7`, `^BO`, `^BR`), printer configuration, fonts, ZBI, Set-Get-Do, Mirror and WML. The claims about ZPL commands for 2D codes in CR-001 were not checked against this manual.
