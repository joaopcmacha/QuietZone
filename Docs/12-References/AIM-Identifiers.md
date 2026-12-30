---
title: AIM symbology identifiers
type: reference
status: current
updated: 2026-12-30
tags:
  - references
  - readings
---

# AIM symbology identifiers

A scanner can send three characters before the data, to say which symbology it read: `]`, a letter for the symbology, and a modifier. They are case sensitive: `]E0` is EAN, `]e0` is GS1 DataBar.

This list has all the identifiers found in the three sources below, including the ones that the library is not planned to support. It is a reference, not a requirement: what the library reads is decided in [[05-Requirements/Change-Requests/CR-006-Readings|CR-006]].

## Sources

| Letter | Source | Read on |
|---|---|---|
| G | GS1 General Specifications 26.0, Table 5-2 (p. 323); `]I0` in 7.2.7 (p. 529) | 2026-12-24 |
| Z | [Zebra, RS6100 Product Reference Guide, AIM Code Identifiers](https://docs.zebra.com/us/en/mobile-computers/wearable/rs6-series/rs6100-prg/programming-reference/aim-code-identifiers.html) | 2026-12-24 |
| H | [Honeywell, List of barcode symbology AIM Identifiers](https://sps-support.honeywell.com/s/article/List-of-barcode-symbology-AIM-Identifiers), article 000063426 | 2026-12-24 |

The identifiers are defined by ISO/IEC 15424, which was not read. So this list may not be complete. When the sources disagree, use G first, then Z.

## Words used

- **CR-006**: `yes`, the identifier is enough to know the type; `error`, rejected on purpose; `no`, not planned, so it is an error unless the caller gives the type.
- **FNC1**: a special character that marks GS1 data when it is in the first position.
- **ECI**: a way to say which character set the data uses. The scanner can then add codes to the text.
- **Full ASCII**: Code 39 with pairs of characters that stand for the ones it does not have.

## List

### UPC and EAN

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]E0` | EAN-13, UPC-A or UPC-E, always 13 digits (note 7) | G, H, Z | yes |
| `]E1` | Add-on of 2 digits, alone | G, H, Z | error |
| `]E2` | Add-on of 5 digits, alone | G, H, Z | error |
| `]E3` | EAN-13, UPC-A or UPC-E together with its add-on: 15 or 18 digits | G, H, Z | error |
| `]E4` | EAN-8, 8 digits | G, H, Z | yes |

### Code 128 and GS1-128

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]C0` | Code 128, no FNC1 at the start | H, Z | yes |
| `]C1` | GS1-128 (FNC1 in the first position). Also GS1 DataBar and Composite when the scanner emulates GS1-128 | G, H, Z | yes |
| `]C2` | FNC1 in the second position (note 1) | H, Z | yes |
| `]C4` | ISBT 128, already concatenated by the scanner | H | yes |

### GS1 DataBar and GS1 Composite

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]e0` | GS1 DataBar, or the first data of a GS1 Composite | G, H, Z | yes |
| `]e1` | Composite: data after a symbol separator. GS1 keeps it for future use | G, H, Z | error |
| `]e2` | Composite: data after an escape character, without ECI | G, H, Z | error |
| `]e3` | Composite: data after an escape character, with ECI | H, Z | no |

### Data Matrix

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]d0` | Old versions, ECC 000 to 140 | H, Z | yes |
| `]d1` | ECC 200. In GS1, a Digital Link | G, H, Z | yes |
| `]d2` | GS1 DataMatrix: ECC 200, FNC1 in the first or fifth position | G, H, Z | yes |
| `]d3` | ECC 200, FNC1 in the second or sixth position | H, Z | yes |
| `]d4` | ECC 200, with ECI | H, Z | yes |
| `]d5` | As `]d2`, with ECI | H, Z | error |
| `]d6` | As `]d3`, with ECI | H, Z | yes |

### QR Code

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]Q0` | Model 1 | H, Z | yes |
| `]Q1` | Model 2 without ECI; also Micro QR (Z). In GS1, a Digital Link | G, H, Z | yes |
| `]Q2` | Model 2, with ECI | H, Z | yes |
| `]Q3` | GS1 QR Code: model 2, FNC1 in the first position | G, H, Z | yes |
| `]Q4` | As `]Q3`, with ECI | H, Z | error |
| `]Q5` | Model 2, FNC1 in the second position | H, Z | yes |
| `]Q6` | As `]Q5`, with ECI | H, Z | yes |

### GS1 DotCode

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]J1` | GS1 DotCode | G | yes |

### Interleaved 2 of 5 and ITF-14

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]I0` | Check digit not checked | G, H, Z | yes |
| `]I1` | Check digit checked and sent. In GS1, ITF-14 | G, H, Z | yes |
| `]I3` | Check digit checked and removed | H, Z | yes |

### Code 39

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]A0` | No check character, no Full ASCII | H, Z | yes |
| `]A1` | Check character checked and sent | H, Z | yes |
| `]A2` | Check character checked and removed (note 2) | H | yes |
| `]A3` | Check character checked and removed (note 2) | Z | yes |
| `]A4` | Full ASCII | H, Z | yes |
| `]A5` | Full ASCII, check character checked and sent | H, Z | yes |
| `]A7` | Full ASCII, check character checked and removed | H, Z | yes |

### PDF417 and MicroPDF417

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]L0` | Protocol of 1994: the receiver cannot know whether ECI was used | H, Z | no |
| `]L1` | With ECI; each `\` in the data is sent twice | H, Z | no |
| `]L2` | Without ECI; `\` is sent once. Also TLC 39 | H, Z | no |
| `]L3` | MicroPDF417 as Code 128, FNC1 in the first position | H, Z | no |
| `]L4` | MicroPDF417 as Code 128, FNC1 after a letter or two digits | H, Z | no |
| `]L5` | MicroPDF417 as Code 128, no FNC1 (note 3) | H, Z | no |

### Aztec

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]z0` | No options | H, Z | no |
| `]z1` | FNC1 before the first character | H | no |
| `]z2` | FNC1 after a letter or two digits | H | no |
| `]z3` | With ECI | H | no |
| `]z4` | As `]z1`, with ECI | H | no |
| `]z5` | As `]z2`, with ECI | H | no |
| `]z6` | Part of a set of symbols (structured append) | H | no |
| `]z7` | As `]z6` and `]z1` | H | no |
| `]z8` | As `]z6` and `]z2` | H | no |
| `]z9` | As `]z6`, with ECI | H | no |
| `]zA` | As `]z7`, with ECI | H | no |
| `]zB` | As `]z8`, with ECI | H | no |
| `]zC` | Aztec Rune | H, Z | no |

### MaxiCode

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]U0` | Mode 4 or 5 | H, Z | no |
| `]U1` | Mode 2 or 3 | H, Z | no |
| `]U2` | Mode 4 or 5, with ECI | H, Z | no |
| `]U3` | Mode 2 or 3, with ECI in the secondary message | H, Z | no |

### Han Xin

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]h0` | No options | Z | no |
| `]h1` | With ECI | Z | no |

### Grid Matrix

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]g` | The source gives the letter, but no modifiers | Z | no |

### Codabar

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]F0` | Check digit not checked | H, Z | no |
| `]F1` | Check digit checked and sent (note 4) | H, Z | no |
| `]F3` | Check digit checked and removed (note 4) | H, Z | no |

### Code 93

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]G0` | No options | H, Z | no |

### Code 11

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]H0` | One check digit, checked and sent | H, Z | no |
| `]H1` | Two check digits, checked and sent | H, Z | no |
| `]H3` | Check digits checked and removed | H, Z | no |

### MSI

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]M0` | Check digit sent | H, Z | no |
| `]M1` | Check digit not sent (note 5) | H, Z | no |
| `]M2` | One check digit, checked and removed | H | no |
| `]M3` | Two check digits, checked and removed | H | no |

### Plessey

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]P0` | No options | H | no |

### 2 of 5, other types

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]R0` | Standard 2 of 5, check digit not checked | H | no |
| `]R1` | Standard 2 of 5, check digit checked and removed | H | no |
| `]R2` | Standard 2 of 5, check digit checked and sent | H | no |
| `]S0` | Discrete (Industrial) and IATA 2 of 5 | H, Z | no |

### Telepen

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]B0` | Full ASCII | H | no |
| `]B1` | Numeric, double density | H | no |
| `]B2` | Numeric, then full ASCII | H | no |
| `]B4` | Full ASCII, then numeric | H | no |

### Codablock

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]Om` | Codablock 256, no FNC1 (the source writes the letter `m`, not a value) | H | no |
| `]O1` | Codablock 256, FNC1 in the first position | H | no |
| `]O4` | Codablock F, no FNC1 | H | no |
| `]O5` | Codablock F, FNC1 in the first position | H | no |
| `]O6` | Codablock A | H | no |

### Code 49

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]T0` | Not described; the source only lists the modifiers 0, 1, 2 and 4 | H | no |
| `]T1` | Not described | H | no |
| `]T2` | Not described | H | no |
| `]T4` | Not described | H | no |

### Others

| Identifier | Meaning | Sources | CR-006 |
|---|---|---|---|
| `]X0` | Shared by many symbologies (note 6) | H, Z | no |
| `]Z` | No barcode data (the source gives no modifier) | H | no |

## Notes

1. `]C2`: H says "function code 2", which looks like a mistake. Z says FNC1 in the second position.
2. `]A2` and `]A3`: H uses `]A2` and Z uses `]A3` for the same meaning. `]A3` looks right, because both sources explain `]A7` as 3 + 4. Both mean Code 39.
3. `]L3` to `]L5`: this is the description of H. Z describes them by the first codeword of the symbol, and says that they contain a GS1-128.
4. `]F1` and `]F3`: H gives two descriptions for each one. `]F1` is also "ABC Codabar, concatenated", and `]F3` is also "check digit checked and sent". The table has the description of Z.
5. `]M0` and `]M1`: H gives two descriptions for each one. `]M1` is also "two check digits checked". The table has the description of Z.
6. `]X0` does not identify one symbology. The sources give it to Bookland EAN, ISSN EAN, Trioptic Code 39, Code 32, Matrix, Chinese, Korean and NEC 2 of 5, Han Xin, postal codes and signature capture. Z also gives other letters to Code 32 (`]A`) and Han Xin (`]h`).
7. `]E0`: 13 digits is what the sources say. A real scanner sent a UPC-A with 12, without the zero at the start (PT-08 in [[10-Development/Physical-Tests]]). A real scanner also sent a UPC-E with its 8 digits (PT-12). The library reads the three forms.
