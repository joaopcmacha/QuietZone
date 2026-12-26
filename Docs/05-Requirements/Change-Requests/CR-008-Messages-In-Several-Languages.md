---
id: CR-008
title: Error messages in several languages
type: change-request
status: approved
request_origin: "Requested by the user"
request_note: "The user asked that the error messages can be translated to several languages."
approval_status: "Approved by the user"
approval_date: 2026-12-26
implementation_state: "Implemented on 2026-12-26"
report_date: 2026-12-25
tags:
  - change-request
  - messages
---

# CR-008: Error messages in several languages

## Origin and approval

Requested or decided by the user (2026-12-25):

- The error messages can be translated.
- The first translation is Portuguese. Others must be possible later.
- No extra DLL for each language: one DLL, or the translated texts inside it.

The rest is proposed by the assistant.

Approval status: approved by the user on 2026-12-26, with the recommendations of the assistant.

## Description (mandatory)

The texts of the messages move from the code to resource files (`.resx`), one for each language, all inside the DLL of the package:

| File | Content |
|---|---|
| `Messages.resx` | English, complete |
| `Messages.pt.resx` | Portuguese (Portugal) |

- The language is the one of the program, `CultureInfo.CurrentUICulture`. There is no new setting.
- `pt-PT` and `pt-BR` use `pt`. A language without a file, or a text without translation, uses English.
- To add a language: add one file, `Messages.<language>.resx`. No code changes.

Each package has its own files, because `QuietZone.BarcodeCore` is also used without `QuietZone`.

## Reason and evidence (mandatory)

- There are about 130 messages in the two packages, all in English and written in the code (search of the code, 2026-12-25). Programs show many of them to the person who typed the value.
- Normally .NET puts each translation in its own DLL. With `WithCulture="false"` they stay in the main one, but then .NET does not choose the language, so a small class does it.
- Tried in a prototype outside the project (2026-12-25), built for the three targets and run with .NET Framework 4.8 and .NET 8: no extra DLL; `pt-PT` and `pt-BR` gave Portuguese; `fr-FR`, and a text without translation, gave English.

## Rules

- **Complete sentences.** Some messages are made of parts, such as `"too " + "short"`. Each one becomes a complete sentence, because the order of the words changes between languages.
- **Not translated:** names of AIs, symbologies, properties and methods, and the names of the rules of the GS1 dictionary.
- **The type of the exceptions does not change.**
- The XML comments, the documentation and the text of the encoders (`Description`) stay in English.

## Codes for the errors

A program must not compare the text of a message, and after this change it cannot: the text depends on the language.

- `Gs1Error` already has `Code` (`Gs1ErrorCode`), but it is lost when `ThrowIfInvalid` throws, and the other errors have only text.
- Proposal: `Exception.Data["QuietZone.Error"]` has the name of the message in the resource file, such as `TargetWidthTooSmall`. It is the same in every language and is also useful in a log. No new exception classes.

## Tests

- Each translation has only names that exist in English, and the same parameters (`{0}`, `{1}`), so that a wrong translation cannot cause another error.
- The Portuguese file is complete. A new message without translation fails the test.
- One message of each package in English, in Portuguese and in a language without a file, for the three frameworks.
- The existing tests run in English, whatever the language of the computer.

## Impact

- Visible change: on a computer in Portuguese, the messages stop being in English.
- About 130 places in the code. The conditions that cause the errors do not change.
- The DLLs grow by the size of the texts. No new dependencies.

## Implementation

- 180 texts: 156 in `QuietZone.BarcodeCore` and 24 in `QuietZone`. There are more than the 130 of the estimate because the messages made of parts became complete sentences.
- `Message.cs` is in `QuietZone.BarcodeCore` and is also compiled into `QuietZone`. It chooses the language and creates the exceptions with the name in `Data`.
- When a message has the reason inside it, such as `Invalid GS1 data. ...`, the name is the one of the reason. With several errors, it is the one of the first; `Validate()` gives them all. The exception is `DataWithoutGs1Equivalent`, which keeps its own name.
- The names of the fields of the North American coupons (AI 8110 and 8112) stay in English.
- .NET adds the name of the parameter to some messages, such as `(Parameter 'text')`. That part is in the language of .NET.
- One more test than planned: the code only uses names that exist, with the right number of values.

## Not included

- A public way for a program to give its own translations. It can be added later without breaking anything.
- The demo application.

## Decisions of the user

1. The code in `Exception.Data`: decided by the user on 2026-12-26, yes, as described. The alternative was an exception class of the library, which is easier to find but changes the public API more.
2. When: decided by the user on 2026-12-26, before the packages are published, so that the first version already has the codes.
