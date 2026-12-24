---
id: CR-002-BRIEF
title: CR-002 implementation brief for a session without the conversation
type: implementation-brief
status: approved
request_origin: "Requested by the user"
approval_status: "Approved by the user"
approval_date: 2026-12-22
implementation_state: "Implemented (phases 1 to 8). Phase 9, compressed Digital Link, rejected by the user on 2026-12-24"
report_date: 2026-12-20
tags:
  - change-request
  - gs1
  - brief
---

# CR-002 implementation brief

> Update of 2026-12-22: the plan is approved, and step 0 and phases 1 to 8 are done (results in the implementation log of [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]]). Section 2 and the branch rules below describe the situation before that: code and documentation now share the branch `feature/gs1-syntax-engine`.

Self-contained instructions for a Claude session that has **not** seen the conversation that produced [[05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link|CR-002]]. Read CR-002 first (goals, decisions, sources, design); this brief adds what it does not say: starting state, facts about the current code, contracts, gates, and how to behave. Everything here was checked on 2026-12-20 unless it says "not verified".

## 0. Prompt to paste into the new session

> Read `Docs/05-Requirements/Change-Requests/CR-002-GS1-Syntax-Engine-and-Digital-Link.md` and `CR-002-Implementation-Brief.md` in the same folder, and the repository `CLAUDE.md`. Do step 0 of the brief (validate the plan against the sources and the code) and report to me before writing any product code. Then implement one phase at a time; after each phase stop, report, and wait for me. Never commit, push or switch branches: I make the commits.

## 1. What is being built (short)

A GS1 syntax engine driven by the official GS1 Barcode Syntax Dictionary (`gs1-syntax-dictionary.txt`), used by: `Gs1DigitalLink` (URI), a new `Gs1ElementString` (`(01)...(10)...` and raw FNC1 data), `QrCodeBarcode` (GS1 QR mode) and `LinearBarcode` with `Symbology.GS1128`. Validation has four layers: **Format** and **Linters** (always on), **Associations** (`req`/`ex`) and **UriStructure** (Digital Link path/qualifier rules), the last two switchable. Decisions already taken by the user are in CR-002 "Decisions"; do not reopen them, but report if a fact below contradicts one.

## 2. Starting state (verify first; stop and ask if it differs)

At the time of writing, `git` showed on branch `master` (last commit `d69f47f Add project documentation`):

- Modified, uncommitted: `Barcoded.sln`, `Barcoded/Barcoded.csproj`, `Barcoded/Code128Encoder.cs`, `Barcoded/LinearRenderer.cs`.
- Untracked (all the QR and Digital Link work lives here): `Barcoded/QrCodeBarcode.cs`, `Barcoded/QrEncoder.cs`, `Barcoded/Gs1DigitalLink.cs`, `Barcoded/Gs1AiRegistry.cs`, `Barcoded.Tests/`, `Barcoded.TestApp/`, `CLAUDE.md`, `Manuals/`, `.github/`, `.claude/`, and the two CR-002 documents.
- Last full test run (before this brief): `dotnet test Barcoded.Tests` on net8.0, 107 passed, 2 skipped, 0 failed (about 1.5 minutes).

**Open point for the user (not yet answered):** this work must be committed (or otherwise made part of the base) before the implementation branch is cut from it. If `git status` shows these files still untracked, ask the user which commit/branch is the base. Do not create a branch from `master` without them: `master` does not contain QR support.

## 3. Environment and rules

- Windows, PowerShell and Git Bash. `dotnet` SDK installed. `gh` CLI is installed and authenticated; use it for GitHub reads.
- `Barcoded/Barcoded.csproj` targets `netframework4.6.2;netstandard2.0;net8.0` (SkiaSharp 3.119.0). **Library code must stay C# 7.3 compatible** (no ranges, no switch expressions, no records, no nullable annotations, no `Span`). Tests (`Barcoded.Tests`, xUnit, net8.0) use modern C#.
- Every text file uses **CRLF**; keep a file's UTF-8 BOM as it is (`.cs` files normally have it, new `.cs` files in `Barcoded/` get it too). See `CLAUDE.md` for the PowerShell snippet. Verify with `git ls-files --eol -o --exclude-standard` that nothing is `w/lf` or `w/mixed`.
- `pdftotext` exists in `/ucrt64/bin` (Git Bash). The `Read` tool cannot render PDFs here (no poppler). Extract text with `pdftotext -layout file.pdf out.txt`.
- Local PDFs: `D:\Documentos\GS1\GS1_Digital_link_Standard_i1.1.1.pdf` (Digital Link 1.1.1) and `D:\Documentos\GS1\Gen-Specs-2026-compressed.pdf` (General Specifications 26.0, Jan 2026, 579 pages). Read, do not embed their text (copyright).
- Documentation (anything under `Docs/`) is committed on the branch `docs/project-docs`, never on the code branch; follow the templates in `Docs/11-Templates` and the vocabulary in `Docs/00-Project/Conventions.md`.
- Do not commit, push, merge or delete branches. Do not run the WPF TestApp interactively unless asked.

## 4. Sources and how to fetch them

| Source | How to get it |
|--------|---------------|
| Dictionary | Pin commit `d8d212a56f1c11d50fdd1a43ed6bb5176f64554e` (2026-12-16) of `github.com/gs1/gs1-syntax-dictionary`: `gh api repos/gs1/gs1-syntax-dictionary/contents/gs1-syntax-dictionary.txt?ref=<sha> --jq .content`, base64-decoded. The file says "Release: UNSET"; the commit is the version. Embed it verbatim. |
| Linters | Same repository, `src/lint_*.c` (about 40 files, one per linter, ISO tables inside e.g. `lint_iso3166.c`), same commit. Port to C#. `CHANGES` (5384 bytes) lists release notes. |
| Engine tests | `github.com/gs1/gs1-syntax-engine`, `src/c-lib` (`gs1encoders-test.c`, `unittest.h`). Not read in detail: **where the element-string and association test vectors are is not verified**; locating them is part of step 0. `src/dotnet-lib` is a P/Invoke wrapper of a native DLL: do not use it. |
| Turtle / JSON-LD | `https://ref.gs1.org/ai/?format=text/turtle` and `...application/ld+json` (vocabulary 1.2, modified 2026-01-26). Cross-check only: they lack linters and flatten `req=01+21` into separate `requires`. Commit a compact extract (AI, formatString, regex, separatorRequired, gs1DigitalLinkPrimaryKey, gs1DigitalLinkQualifier, validAsDataAttribute) as a test resource so tests run offline. |
| Licences | Dictionary and engine: Apache-2.0. The project (`LICENSE`, `Barcoded.nuspec`): GPL-3.0-only; Apache-2.0 code can be included in a GPLv3 work, but state it in a notices file and keep each ported file's copyright header with a "modified" note. JSON-LD carries a GS1 IP-policy licence text: not analysed, so do not embed it. |

## 5. Facts about the current code (with locations)

- **GS1-128 today:** `Symbology.GS1128` (`Barcoded/Enums.cs:15-16`) creates a `Code128Encoder` (`LinearBarcode.cs:133`). The encoder drops leading/trailing GS (char 29), encodes inner GS as FNC1 and keeps subset C (`Code128Encoder.cs:64-65, 87, 210-211, 265-266`). `Code128Validator.Parse` only strips non-ASCII: **no AI validation exists**.
- **Constructors:** `new LinearBarcode(string value, Symbology)` and `(string value, string symbology)` (`LinearBarcode.cs:104, 114`); property `ValueToEncode`; `ZplEncode` produces `>:` plus `>8` for FNC1 (tests in `ZplEncodingTests.cs:24-29`).
- **QR:** `QrCodeBarcode(string, QrErrorCorrection)`, property `Gs1` (FNC1 indicator, raw AI string with GS), `ZplEncode`, `FromDigitalLink(...)`.
- **Human readable line:** `LinearRenderer.GetHumanReadableImageCentered` falls back to `EncodedValue` when `HumanReadableValue` is empty (`LinearRenderer.cs:232-234`). **Not verified:** what that prints for GS1-128 (raw digits, with or without the GS), and that the standard asks for the AIs in parentheses. Step 0 item.
- **EAN/UPC:** `Ean138Validator` takes 12/11/7 digits and **computes** the check digit; it does not validate a supplied one (`Ean138Validator.cs`). ITF handling not read. Phase 5 only reviews whether the GTIN linter should be reused.
- **Existing tests that will change under strict-by-default GS1-128** (the user accepted that data breaking AI rules will throw; these tests must be updated, using valid data or relaxed rules, and each change reported):
  - `ZplEncodingTests.cs:28-29`: `"10ABC123" + GS + "21SERIAL"` and `GS + "10ABC" + GS` (AI 10/21 without the AI 01 they require).
  - `RoundTripDecodeTests.cs:28`: `"0105601234567891" + "10ABC123" + GS + "21SERIAL"`; the GTIN check digit looks wrong (computed 2, value ends in 1): **verify with the linter** and, if confirmed, record it as a test-data error.
  - GS1 QR tests in `QrCodeTests.cs:121-148` use `"0109506000134352" + GS + "10ABC123"` (valid) and `ZplEncode` with a trailing GS; check each against the new rules.
- **Demo apps:** `Barcoded.TestApp/MainWindow.xaml.cs` (WPF; sample values at line ~24-31; QR/GS1 checkbox at ~108, ~163; ZPL command text at ~239).
- **Current Digital Link v1** (`Gs1DigitalLink.cs`, `Gs1AiRegistry.cs`): public members to keep working: `Gs1DigitalLink(string key, string value, string domain)`, `ForGtin(string, string)`, `Set(string ai, string value)`, `SetExtension(string, string)`, `Domain`, `KeyAi`, `KeyValue`, `Parse`, `TryParse`, `ToString()`, `Gs1DigitalLink.DefaultDomain`; `QrCodeBarcode.FromDigitalLink(Gs1DigitalLink | string, QrErrorCorrection)`. Tests: `Barcoded.Tests/Gs1DigitalLinkTests.cs` (the standard's canonical example, qualifier order, percent-encoding, bad GTINs, SSCC/GLN, custom domain, round trip, invalid URIs, QR round trip). `Gs1AiRegistry.cs` is replaced by the engine and then deleted. Known error in v1: GMN is declared X..30 (the dictionary says X..25 with `csumalpha`); GIAI lacks qualifier `7040`; `235` and `7040` (UPUI/EOID/FID/MID paths) are missing.

## 6. Step 0: validate the plan before coding

Report each item as confirmed, contradicted (with evidence) or not verifiable.

1. Dictionary vs Turtle: expand ranges of the 224 dictionary lines; expect 541 AIs identical to the Turtle's 541 (this was confirmed on 2026-12-20 for the AI list only). Then compare per AI: format, regex, separator flag (`*` means no separator), `?` against `validAsDataAttribute`/DL flags.
2. Version agreement: dictionary commit date 2026-12-16 vs General Specifications 26.0 (Jan 2026). Read `CHANGES` and say whether they correspond.
3. Linter inventory: list every distinct linter name in the dictionary (about 40; includes `csum`, `csumalpha`, `gcppos1/2`, `key`, `keyoff1`, `yymmd0`, `yymmdd`, `yyyymmdd`, `yyyymmd0`, `hh`, `mi`, `ss`, `hhmi`, `iso3166*`, `iso4217`, `iso5218`, `iban`, `pcenc`, `hyphen`, `nonzero`, `nozeroprefix`, `zero`, `winding`, `yesno`, `mediatype`, `packagetype`, `couponcode`, `couponposoffer`, `importeridx`, `pieceoftotal`, `posinseqslash`, `latitude`, `longitude`, `hasnondigit`, `cset*`) and map each to its `.c` file. Anything without a source file is a finding.
4. Locate the engine's test vectors for element strings, FNC1 handling and associations; list file and approximate count.
5. Check the facts in section 5 that say "not verified" (human readable line for GS1-128, ITF, ZPL for GS1-128) and the GTIN check digit of the RoundTrip test.
6. Build baseline: `dotnet test Barcoded.Tests` on the starting state; record the result. Also `dotnet build Barcoded/Barcoded.csproj` for all three targets.
7. Say anything in CR-002 or this brief that you think is wrong or unclear.

Stop after step 0 and give the user the report.

## 7. Contracts (proposals; adjust names, keep behaviour)

```csharp
[Flags] public enum Gs1Validation
{
    Format = 1,          // always applied, cannot be removed
    Linters = 2,         // always applied in practice (decision: linters stay on)
    Associations = 4,    // req / ex between AIs of one item
    UriStructure = 8,    // Digital Link only: key from dlpkey, qualifier order/alternatives, '?' attributes
    All = 15,
    Relaxed = Format | Linters
}
```

Default everywhere: `Gs1Validation.All`. Validation runs when the data is encoded or exported (image, `ZplEncode`, `ToString()` of the barcode value), not in the constructor, so a caller can set `Gs1Rules = Gs1Validation.Relaxed` after construction. The existing tests that use incomplete AI sets (section 5) keep their data and only set `Gs1Rules = Relaxed`. Setting a value that lacks Format or Linters is treated as if they were present.

Result: `Gs1ValidationResult { bool IsValid; IReadOnlyList<Gs1Error> Errors }`, `Gs1Error { string Ai; Gs1ErrorCode Code; string Message }` with codes at least: UnknownAi, Length, Character, Linter (message names the linter), MissingRequired, Excluded, DuplicateAi, UriKey, UriQualifierOrder, UriAttributeNotAllowed. A throwing variant raises `ArgumentException` whose message lists all errors.

Usage the implementation must support:

```csharp
// 1. Element string -> result / exceptions
var es = Gs1ElementString.Parse("(01)09506000134352(10)ABC123(17)261231");
Gs1ValidationResult r = es.Validate(Gs1Validation.Relaxed);
string paren = es.ToString();                // (01)09506000134352(10)ABC123(17)261231
string raw   = es.ToFnc1String();            // 010950600013435210ABC123<GS>17261231 ... GS only after variable-length AIs that are not last
Gs1DigitalLink dl = es.ToDigitalLink();      // https://id.gs1.org/01/09506000134352/10/ABC123?17=261231

// 2. Barcodes
var qr  = QrCodeBarcode.FromElementString(es);             // GS1 QR Code (Gs1 = true) with raw data
var qr2 = QrCodeBarcode.FromDigitalLink(dl);                // plain QR with the URI
var lin = new LinearBarcode("(01)09506000134352(10)ABC123", Symbology.GS1128) { Gs1Rules = Gs1Validation.All };
```

Conversion rules parenthesised → raw: AIs flagged `*` in the dictionary (predefined length) need no separator; any variable-length AI that is not last is followed by one GS (char 29); no GS at the start or end (the `Code128Encoder` drops them anyway); the raw form with GS stays accepted by `LinearBarcode` as input. A value that does not start with `(` is treated as raw.

Relaxed mode, exactly: with `Associations` off, AIs may appear without the AIs they require and pairs marked `ex` are allowed; with `UriStructure` off, any AI may be the path key, qualifiers may be in any order or omitted, and AIs not flagged `?` are accepted as query attributes. Format and linters always apply. Unknown AIs are always rejected.

`req` semantics (from the dictionary header): comma separates alternatives, `+` joins AIs that must all be present: `req=01+21,02,35nn` means (01 and 21) or 02 or any 35nn. `ex=` lists AIs/patterns that must not be present; an AI never excludes itself even if it matches its own pattern. Evaluate over the combined set of element strings of the item.

## 8. Phases and gates

Each phase ends with: build for all three targets, `dotnet test Barcoded.Tests` green, a short report to the user, and a stop. Do not start the next phase without the user.

1. **Dictionary and parser.** Embedded resource, `Gs1SyntaxDictionary`, range expansion, offline Turtle extract. Gate: all 541 AIs load; per-AI comparison against the extract passes (list any difference and its cause).
2. **Linters.** Port every linter and its ISO data; port the unit tests. Gate: a test enforces that every linter name in the dictionary has an implementation; every ported linter has valid and invalid cases; behaviour differences between C and C# (integer width, char handling, culture) are covered by invariant-culture code and tested.
3. **Validator.** Format, linters, associations (`req`/`ex`, patterns such as `310n`, `35nn`, `393n`), result object and throwing variant. Gate: truth-table tests for `req`/`ex`; engine vectors ported.
4. **Element string and QR.** `Gs1ElementString`, converters, `QrCodeBarcode.FromElementString`, GS1 QR mode validation. Gate: round trip with ZXing as in `QrCodeTests`.
5. **GS1-128.** `Gs1Rules`, parenthesised input, validation before encode; resolve the section 5 open facts; review EAN/UPC/ITF for GTIN linter reuse; update the tests listed in section 5. Gate: existing GS1-128 tests green after the documented updates; ZXing round trip with fixed and variable-length AIs mixed; relaxed mode test.
6. **Digital Link on the engine.** Rebuild `Gs1DigitalLink`, add `235` and `7040` paths (`dlpkey` alternatives), `?` attributes, `Validation` option; delete `Gs1AiRegistry.cs`. Gate: the existing 11 Digital Link tests unchanged and green, plus the standard's section 6 examples, strict vs relaxed side by side.
7. **Demo app.** `Barcoded.TestApp` only.
8. **Documentation** (on `docs/project-docs`, by the user's instruction): architecture page, usage guide with the examples above, rule catalogue (every AI/linter and its source file), third-party notices (Apache-2.0 files, commit hash), README section, `Progress.md`, update CR-002 state; add the notices file to `Barcoded.nuspec` and check the embedded dictionary ships in the DLL.
9. Later and separate: compressed Digital Link (standard section 8). Not part of this work.

## 9. How to work and report

- Make the smallest change that completes each phase; no abstraction nobody asked for. New logic gets tests in the same phase.
- Report facts with evidence (file and line, command and result). Say what you did not check.
- If a decision in CR-002 conflicts with a fact, stop and ask rather than choose.
- Never edit `Docs/` on the code branch; propose the documentation text and let the user place it.

## 10. Not verified at writing time

- Behaviour of the reference linters against the C# ports; completeness of the ISO tables; location and size of the engine's test vectors.
- Whether the dictionary commit and General Specifications 26.0 are the same release.
- What the human readable line shows for GS1-128, the ITF-14 path, and the exact GTIN check digit of the existing GS1-128 round-trip test.
- The JSON-LD licence consequences (not embedded for that reason). Analysed on 2026-12-24: Apache 2.0, see [[12-References/External-Documentation]].
