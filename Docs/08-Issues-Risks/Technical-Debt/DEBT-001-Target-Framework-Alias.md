---
id: DEBT-001
title: Non-canonical target framework alias netframework4.6.2
type: technical-debt
status: accepted (left as is by the user)
request_origin: "Requested by the user"
request_note: "The user asked on 2026-11-16 for it to be corrected after it was pointed out."
approval_status: "Rejected by the user (2026-11-16: asked whether to change it to net462, the user answered to leave it)"
implementation_state: "Not implemented"
updated: 2026-11-16
tags:
  - technical-debt
---

# DEBT-001: non-canonical target framework alias `netframework4.6.2`

- Evidence: [QuietZone.csproj](../../../QuietZone/QuietZone.csproj) declares `<TargetFrameworks>netframework4.6.2;netstandard2.0;net8.0</TargetFrameworks>`. The usual short name for .NET Framework 4.6.2 is `net462`; the audit report [[07-Audits/Audit-Records/AUD-2026-001]] also calls the target `net462`.
- Observed (execution of a copy, 2026-11-16, .NET SDK 10.0.404, empty project): `netframework4.6.2` is accepted without warnings and resolves to `.NETFramework`, `v4.6.2`, the same as `net462`. So it is not an invalid value on that SDK. Behaviour on older SDKs, in Visual Studio, in NuGet packing or in other tools was not checked.
- Impact: none observed; risk is only the non-standard spelling.
- User decision (2026-11-16): it has to be corrected. The user's statement came from a first suggestion that the value looked invalid; that suggestion was not verified at the time and the observation above shows it is an alias.
- Proposed resolution: change the value to `net462` in `QuietZone.csproj`. Not done.
- Later decision (2026-11-16): after the observation above, the user was asked whether to change it and answered "no, leave it". It stays as it is; this record is kept as history and can be reopened. The earlier statement that it "has to be corrected" is superseded by this decision.
- Related: none of the 18 findings covers it.
