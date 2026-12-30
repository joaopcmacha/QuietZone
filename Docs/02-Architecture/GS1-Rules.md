---
title: GS1 rule catalogue
type: architecture
status: current
updated: 2026-12-30
tags:
  - architecture
  - gs1
---

# GS1 rule catalogue

Every GS1 rule that the library applies and where it comes from. How they are run: [[02-Architecture/GS1-Engine]].

The rules of each AI are not copied here. They are in [gs1-syntax-dictionary.txt](../../QuietZone.BarcodeCore/gs1-syntax-dictionary.txt), one line per AI or range of AIs, with the syntax explained at the top. That file is what the library reads, so it is always the correct list. It has 541 AIs.

## Format (always applied)

| Rule | Error code | Source |
|---|---|---|
| The AI exists | `UnknownAi` | Dictionary |
| Minimum and maximum length of each part of the value | `Length` | Dictionary, for example `N14` or `X..20` |
| Type N: digits | `Character` | `lint_csetnumeric.c` |
| Type X: the 82 characters of GS1 | `Character` | `lint_cset82.c` |
| Type Y: the 39 characters of GS1 | `Character` | `lint_cset39.c` |
| Type Z: base64url | `Character` | `lint_cset64.c` |

## Content (always applied)

Error code `Linter`; the message ends with the name of the rule. The code is in [Gs1Linters.cs](../../QuietZone.BarcodeCore/Gs1Linters.cs), ported from the C files in the last column (`src/` of the GS1 dictionary repository, commit `d8d212a56f1c11d50fdd1a43ed6bb5176f64554e`). The AIs are the ones that use the rule in the dictionary.

| Rule | Checks | AIs | C source |
|---|---|---|---|
| `couponcode` | North American coupon data (AI 8110) | 8110 | `lint_couponcode.c` |
| `couponposoffer` | North American positive offer file coupon data | 8112 | `lint_couponposoffer.c` |
| `csum` | GS1 check digit (modulo 10), at the end | 00, 01, 02, 03, 253, 255, 402, 410, 411, 412, 413, 414, 415, 416, 417, 8003, 8006, 8017, 8018, 8026 | `lint_csum.c` |
| `csumalpha` | GS1 check character pair, at the end | 8013, 8014 | `lint_csumalpha.c` |
| `gcppos1` | Starts with a GS1 Company Prefix. Only checks that there are four digits | 253, 255, 401, 402, 410, 411, 412, 413, 414, 415, 416, 417, 7023, 8003, 8004, 8010, 8013, 8014, 8017, 8018 | `lint_gcppos1.c` |
| `gcppos2` | The same, from the second character | 00, 01, 02, 03, 8006, 8026 | `lint_gcppos2.c` |
| `hasnondigit` | At least one character is not a digit | 8014 | `lint_hasnondigit.c` |
| `hh` | Hour, 00 to 23 | 8008 | `lint_hh.c` |
| `hhmi` | Hour and minute | 4324, 4325, 7003, 7011, 7251 | `lint_hhmi.c` |
| `hyphen` | Only hyphens | 4330, 4331, 4332, 4333 | `lint_hyphen.c` |
| `iban` | IBAN: country, characters and check digits | 8007 | `lint_iban.c` |
| `importeridx` | One importer index character | 7040 | `lint_importeridx.c` |
| `iso3166` | Country, three digits | 421, 422, 423, 424, 425, 426 | `lint_iso3166.c` |
| `iso3166999` | Country, three digits, or 999 | 7030, 7031, 7032, 7033, 7034, 7035, 7036, 7037, 7038, 7039 | `lint_iso3166999.c` |
| `iso3166alpha2` | Country, two letters | 4307, 4317 | `lint_iso3166alpha2.c` |
| `iso4217` | Currency, three digits | 3910-3919, 3930-3939 | `lint_iso4217.c` |
| `iso5218` | Biological sex code: 0, 1, 2 or 9 | 7252 | `lint_iso5218.c` |
| `latitude` | Latitude | 4309 | `lint_latitude.c` |
| `longitude` | Longitude | 4309 | `lint_longitude.c` |
| `mediatype` | AIDC media type | 7241 | `lint_mediatype.c` |
| `mi` | Minute, 00 to 59 | 8008 | `lint_mi.c` |
| `nonzero` | Not zero | 8001 | `lint_nonzero.c` |
| `nozeroprefix` | Does not start with 0 | 8011 | `lint_nozeroprefix.c` |
| `packagetype` | Package type code | 7041 | `lint_packagetype.c` |
| `pcenc` | Valid percent-encoding | 4300, 4301, 4302, 4303, 4304, 4305, 4306, 4310, 4311, 4312, 4313, 4314, 4315, 4316, 4320, 7253, 7254, 7256, 7257, 7259 | `lint_pcenc.c` |
| `pieceoftotal` | Piece and total: neither is zero, and the piece is not above the total | 8006, 8026 | `lint_pieceoftotal.c` |
| `posinseqslash` | "position/end" in a sequence | 7258 | `lint_posinseqslash.c` |
| `ss` | Second, 00 to 59 | 8008 | `lint_ss.c` |
| `winding` | Winding direction: 0, 1 or 9 | 8001 | `lint_winding.c` |
| `yesno` | 0 or 1 | 4321, 4322, 4323 | `lint_yesno.c` |
| `yymmd0` | Date YYMMDD; day 00 is allowed | 11, 12, 13, 15, 16, 17, 4324, 4325 | `lint_yymmd0.c` |
| `yymmdd` | Date YYMMDD | 4326, 7003, 7006, 7007, 7011, 8008 | `lint_yymmdd.c` |
| `yyyymmdd` | Date YYYYMMDD | 7250, 7251 | `lint_yyyymmdd.c` |
| `zero` | Only zeros | 8003 | `lint_zero.c` |

In 4324 and 4325, the time `9999` is also accepted. It means that there is no time (General Specifications 26.0, 3.7.45 and 3.7.46). The dictionary does not have this rule, so it is in `Gs1Validator.cs`.

## Rules between AIs (off in relaxed mode)

| Rule | Error code | Source |
|---|---|---|
| An AI needs another one that is not there | `MissingRequired` | Dictionary, `req` |
| Two AIs cannot be together | `Excluded` | Dictionary, `ex` |
| An AI is repeated with different values | `DuplicateAi` | GS1 reference engine |
| 253, 255 and 8003 need their serial part when used with 8030 | `MissingRequired` | GS1 reference engine |

A Digital Link holds one value of each AI. In a URI with a repeated AI, the last value replaces the one before: decision of the user, 2026-12-30. `Gs1ElementString.Add` replaces the value in the same way, also decided by the user. Data that was read keeps every value: an element string with two values for one AI cannot become a Digital Link, in relaxed mode too. A URI with two values for the key is an error.

## Digital Link URI (off in relaxed mode)

| Rule | Error code | Source |
|---|---|---|
| Only an AI with `dlpkey` can be the key | `UriKey` | Dictionary, `dlpkey` |
| Qualifiers of the key, their order and their alternatives | `UriQualifierOrder` | Dictionary, `dlpkey` |
| Only an AI with the `?` flag can be a query attribute | `UriAttributeNotAllowed` | Dictionary, flag `?` |
| Names that an extension parameter cannot have | none (`ArgumentException`) | GS1 Digital Link Standard 1.1.1, 5.9.1 |
| Emojis, in the domain and in the extension parameters, also percent-encoded | none (`ArgumentException`) | Decision of the user, 2026-12-24 |
| Text that is not valid Unicode: percent-encoded bytes that are not UTF-8, or half of a character | none (`ArgumentException`) | It cannot be written as UTF-8 |

These are applied in every mode: http or https, no spaces, backslashes or control characters in the domain, no fragment, valid percent-encoding, query parameters with "=", and no numeric names that are not an AI, and no extension parameter named `lot`, `exp` or `expdt`. In the query, only these three short names are read as AIs; the others, such as `ser` and `cpv`, are extension parameters (GS1 Digital Link Standard 1.1.1, 5.9).

## Typed values (`Gs1ElementString.Get...` and `Set...`)

| Rule | Source |
|---|---|
| A number has more digits than decimal places. `Validate` accepts fewer digits in 390n to 393n, as the dictionary does | General Specifications 26.0, 7.8.7 |
| Day 00 is the last day of the month | General Specifications 26.0, 3.4.2 to 3.4.7, 3.7.45, 3.7.46 |
| A year of two digits is between 49 years before the current year and 50 years after it | General Specifications 26.0, 7.12 |
| A range of dates ends after it starts. One day is written as one date | General Specifications 26.0, 3.8.8 |
| A temperature has two decimal places, and "-" at the end when it is negative | General Specifications 26.0, 3.7.48 to 3.7.51 |

## Changing data (`Set` and `Add`)

The same rules for `Gs1ElementString.Set`, `Gs1ElementString.Add` and `Gs1DigitalLink.Set`, by decision of the user on 2026-12-30. The other pairs of AIs that cannot be together, such as 01 and 37, are reported only by `Validate` and by the encoding, also by decision of the user: the relaxed rules accept them.

| Rule | Source |
|---|---|
| A GTIN of 8, 12 or 13 digits is filled with zeros to 14 in 01 and 02. In 03 only 12 or 13 digits, because it does not accept a GTIN-8 | General Specifications 26.0, 3.3.2 to 3.3.4 |
| AIs of four digits that start with 3 have the number of decimal places in the last digit. An item has only one of each group, so with `Set` 3102 replaces 3103. With `Add` it is an error, whatever the rules in use (decision of the user, 2026-12-30) | General Specifications 26.0, 3.2, note 3; dictionary, `ex` |

## Readings (`BarcodeReading`)

| Rule | Source |
|---|---|
| The identifier says the symbology | General Specifications 26.0, Table 5-2 and 7.2.7; the ones that GS1 does not use are in [[12-References/AIM-Identifiers]] |
| EAN, UPC and ITF-14 have the right number of digits and check digit | General Specifications 26.0, 7.2.7 and 7.9 |
| The number of an EAN, a UPC or an ITF-14 is AI 01, with 14 digits | General Specifications 26.0, 7.2.8 |
| A UPC-E stands for 12 digits | General Specifications 26.0, Table 5-7 |
| `]E0` with 12 digits is a UPC-A, and with 8 digits a UPC-E | None: the standard says 13 digits. Decisions of the user, 2026-12-30, in [[05-Requirements/Change-Requests/CR-006-Readings]] |
| Numbers for internal use, refunds and coupons are not GTINs and have no AI | General Specifications 26.0, 1.2.2.2.1, Tables 1-4 and 1-5, and 2.1.11.3 |
| Without identifier or type, the type is deduced from the address, the check digit, a date or the GS character | None: rules of the library, in [[05-Requirements/Change-Requests/CR-006-Readings]] |
| Parentheses are not in the barcode | General Specifications 26.0, 4.14 |

## GS1-128 (always applied)

| Rule | Source |
|---|---|
| At most 48 characters, with the AIs and the separators | General Specifications 26.0, 5.4.4.3 |

## Height of the bars (`HeightRule`)

Source: General Specifications 26.0, 5.12.3. The rules `Gs1`, `Gs1SmallItem` and `Gs1Minimum` are explained in the README and come from the symbol specification tables 1 to 5 (retail, general distribution, other trade items and logistic units).

**In the standard, but not implemented.** These tables have no rule of their own in the library. Registered on 2026-12-26 at the request of the user, because they may be needed later. The heights are only of the barcodes that the library generates:

| Table | Use | GS1-128 | ITF-14 | EAN and UPC |
|---|---|---|---|---|
| 6 (5.12.3.6) | Regulated healthcare, non-retail, not in general distribution | 12.70 mm | 12.70 mm | As `Gs1` |
| 7 (5.12.3.7) | Direct part marking | Not used | Not used | Not used |
| 8 (5.12.3.8) | Pharmacy (retail or not) and general distribution | 31.75 mm | 31.75 mm | As `Gs1` |
| 9 (5.12.3.9) | GDTI, GRAI, GIAI and GLN | 12.70 mm | Not used | Not used |
| 10 (5.12.3.10) | Regulated healthcare, retail, not in general distribution | 12.70 mm | 12.70 mm | As `Gs1` |
| 11 (5.12.3.11) | GSRN | 12.70 mm | Not used | Not used |
| 12 (5.12.3.12) | Tobacco, European Regulation 2018/574 | 31.75 mm | Not used | Not used |
| 13 (5.12.3.13) | Durable labels, read from far | 12.70 mm | Not used | Not used |

Until there is a rule for them:

- 31.75 mm: `Gs1` gives this height.
- 12.70 mm: `Gs1SmallItem` gives at least this height, and more when 15% of the width is higher. For exactly 12.70 mm, use `None` and set `BarcodeHeight` to 12.70 / 25.4 x DPI (150 pixels at 300 dpi).
- The tables also have limits for the X-dimension and the print quality, which the library does not check in any table.

## Not covered

- Compressed Digital Link URIs (standard, section 8). A partly compressed URI is recognised by its form (8.7), and the error says that it is compressed. Left out on purpose: the General Specifications require the uncompressed form in QR Code.
- Whether GS1 issued a company prefix. Only its shape is checked.
- The printed length of a GS1-128 (at most 165.10 mm) and the other print rules, such as sizes and quality.
- Rules that the dictionary does not have, such as when a GTIN must change.
