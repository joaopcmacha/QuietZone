---
title: Proposed findings (not opened)
type: audit-follow-up
status: proposed
request_origin: "Proposed by the assistant"
approval_status: "Not established"
updated: 2026-12-30
tags:
  - audit
  - proposal
---

# Proposed findings (not opened)

These observations come from comparing the ZPL manual ([[02-Architecture/ZPL-Language-Reference]]) with the output of the library ([[02-Architecture/ZPL-Output]]) on 2026-11-16. They are proposals: no finding identifier was assigned and none is opened until the user approves. Facts marked "observed" were obtained by running a copy of the library; nothing was verified on a printer then. All four are closed, and were verified on a printer on 2026-12-30.

## P-1. EAN-13 ZPL string loses the first digit

- Observed: `Ean13` with `5901234123457` gives `90123412345` (11 digits), and with `590123412345` also `90123412345`.
- Manual (page 109): `^BE` field data is exactly 12 characters and is padded on the left with zeros.
- Consequence if the string is used as `^BE` data: the printer would receive 11 digits and pad a leading `0`, so the printed number would differ from the intended one. Not verified on a printer.
- Source: the loop in [Ean138Encoder.cs](../../../QuietZone/Ean138Encoder.cs) started at position 1 for EAN-13 and added only those digits to `ZplEncode`.
- Fixed on 2026-12-23, approved by the user: the string has the 12 digits. Verified on a printer on 2026-12-30: [[10-Development/Physical-Tests]], PT-07.

## P-2. Code 39 with check digit: the ZPL string has no check information

- Observed: `Code39C` and `Code39` give the same string for `ABC-123`.
- Manual (page 70): `^B3` has a Mod-43 check-digit parameter; the printer generates the start and stop characters.
- Open question: whether the caller is expected to set that parameter itself. The library does not generate the command (see [[02-Architecture/ZPL-Output]]), so the symbology choice (`Code39C`) is not reflected in the string.
- Decided by the user on 2026-12-27: the string stays the same, and the README explains the parameter. Verified on a printer on 2026-12-30: [[10-Development/Physical-Tests]], PT-10.

## P-3. A `>` in Code 128 data is not escaped

- Observed: `A>B` gives `>:A>B`.
- Manual (pages 95 and 96): `>` followed by a character is an invocation code inside `^FD` data; the extracted table also lists a code for a literal `>` (garbled, check the PDF).
- Unconfirmed: what a printer does with `>B`. Possible misinterpretation of user data that contains `>`.
- Fixed on 2026-12-23, approved by the user: a `>` in subset B is written `>0`, the code in the invocation table of Zebra's `^BC` page (<https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-bc.html>). It covers Code 128 and GS1-128. The same was done for `^` (`><`) and `~` (`>=`), at the user's request; the table gives `><` as value 62 with no character, and 62 is `^` in Code 128. Verified on a printer on 2026-12-30: [[10-Development/Physical-Tests]], PT-01, PT-04 and PT-05.

## P-4. Subset A characters are written as two-digit symbol values

- Observed: Code128ABC with a control character U+0001 gives `>:Ab>765>6x`; the code writes the symbol value (`65`) for subset A characters.
- The manual text read does not show how control characters are given in `^FD`; `^FH` hexadecimal escapes exist (page 193). Whether the two-digit form is accepted by printers is not established.
- Checked on 2026-12-27: page 99 of the manual says that subsets A and C are programmed in pairs of digits, from 00 to 99, and that each pair is one character in subset A. The code follows it. Verified on a printer on 2026-12-30: [[10-Development/Physical-Tests]], PT-09.

## What is still to be decided

Nothing in P-1 to P-4. Only whether `ZplEncode` should stay a data string or become a complete command ([[00-Project/Overview]]). The user left it for later on 2026-12-30.
