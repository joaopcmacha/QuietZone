---
id: CR-003-plan
title: Implementation plan for CR-003
type: implementation-brief
status: approved
request_origin: "Requested by the user"
approval_status: "Approved by the user"
approval_date: 2026-12-24
implementation_state: "Implemented"
report_date: 2026-12-24
tags:
  - change-request
  - gs1
  - packaging
---

# CR-003 implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** move the GS1 code to the project `Barcoded.Gs1` without changing what it does.

**Architecture:** `Barcoded` references `Barcoded.Gs1`, never the opposite. The files are moved with their namespace (`Barcoded`) and the dictionary keeps its resource name, so only project files, two access modifiers and two comments change.

**Tech stack:** C#, SDK-style projects, xUnit.

**Spec:** [[05-Requirements/Change-Requests/CR-003-GS1-Package-Split|CR-003]]

## Global constraints

- Targets of both projects: `netframework4.6.2;netstandard2.0;net8.0`, written as in `Barcoded.csproj`.
- `Barcoded.Gs1` has no package or project references.
- No change to behaviour or to the expected results of existing tests.
- CRLF in every text file. Keep the UTF-8 BOM of the files that have one: the six `Gs1*.cs`, `Barcoded.csproj` and `Barcoded.sln`.
- The user makes the commits. Each task ends with the files ready and a suggested message.
- Branch: `feature/cr-003-gs1-package`.

## Review focus

- A program that references only `Barcoded.Gs1` must find the embedded dictionary at run time: task 1, step 6.
- SkiaSharp must not come back as a dependency of `Barcoded.Gs1` later: task 1, step 1 (permanent test).
- The demo application (.NET Framework 4.8) must receive `Barcoded.Gs1.dll` in its output folder: task 1, step 5.
- `Barcoded/Barcoded.sln` must still build: task 1, step 5. During the work the new project was added to it too.
- The two packages must carry the notices and the right dependencies: task 1, step 7.

## Task 1: Split the project

**Files**

- Create: `Barcoded.Gs1/Barcoded.Gs1.csproj`, `Barcoded.Tests/Gs1PackageTests.cs`
- Move to `Barcoded.Gs1/`: `Gs1DigitalLink.cs`, `Gs1ElementString.cs`, `Gs1Linters.cs`, `Gs1SyntaxDictionary.cs`, `Gs1Validation.cs`, `Gs1Validator.cs`, `gs1-syntax-dictionary.txt`
- Modify: `Barcoded/Barcoded.csproj`, `Barcoded.sln`, `THIRD-PARTY-NOTICES.txt`

**Interfaces**

- Produces: `public const char Gs1ElementString.Gs` and `public static string Gs1ElementString.ToValidData(string text, Gs1Validation rules)`. Both exist today as `internal`.

- [x] **Step 1: write the failing test** `Barcoded.Tests/Gs1PackageTests.cs`

```csharp
namespace Barcoded.Tests;

public class Gs1PackageTests
{
    [Fact]
    public void Gs1_code_is_in_its_own_assembly_without_SkiaSharp()
    {
        var assembly = typeof(Gs1ElementString).Assembly;

        Assert.Equal("Barcoded.Gs1", assembly.GetName().Name);
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name is "SkiaSharp" or "Barcoded");
    }
}
```

- [x] **Step 2: run it and see it fail**

Run: `dotnet test Barcoded.Tests --filter Gs1PackageTests`
Expected: FAIL, the actual name is `Barcoded`.

- [x] **Step 3: move the code**

1. `git mv` the seven files.
2. Create the project file:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>netframework4.6.2;netstandard2.0;net8.0</TargetFrameworks>
    <OutputType>Library</OutputType>
    <RootNamespace>Barcoded</RootNamespace>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' ">
    <DebugType>none</DebugType>
    <DebugSymbols>false</DebugSymbols>
    <IncludeSymbols>false</IncludeSymbols>
  </PropertyGroup>
  <ItemGroup>
    <None Include="..\THIRD-PARTY-NOTICES.txt" Pack="true" PackagePath="\" Visible="false" />
  </ItemGroup>
  <ItemGroup>
    <EmbeddedResource Include="gs1-syntax-dictionary.txt" LogicalName="Barcoded.gs1-syntax-dictionary.txt" />
    <InternalsVisibleTo Include="Barcoded.Tests" />
  </ItemGroup>
</Project>
```

3. In `Barcoded.csproj`: remove the `EmbeddedResource` line and add `<ProjectReference Include="..\Barcoded.Gs1\Barcoded.Gs1.csproj" />`. Keep its `InternalsVisibleTo`.
4. `dotnet sln Barcoded.sln add Barcoded.Gs1/Barcoded.Gs1.csproj`
5. In `Gs1ElementString.cs`: make `Gs` and `ToValidData` public. The documentation of `ToValidData` also gets `<exception cref="ArgumentException">` for text that cannot be split or is not valid.
6. In the summaries of `Gs1ElementString` and `Gs1DigitalLink`: write the two `<see cref="QrCodeBarcode...">` as `<c>QrCodeBarcode.FromElementString</c>` and `<c>QrCodeBarcode.FromDigitalLink</c>`.

- [x] **Step 4: update `THIRD-PARTY-NOTICES.txt`**

- The introduction says that the file goes in the packages `Barcoded` and `Barcoded.Gs1`, both under GPL-3.0, and that each entry names its package.
- Entry 1: the paths become `Barcoded.Gs1/gs1-syntax-dictionary.txt` (embedded in `Barcoded.Gs1.dll`) and `Barcoded.Gs1/Gs1Linters.cs`; package `Barcoded.Gs1`.
- Entries 2 and 3: only used by the tests, in no package.
- Entry 4 (`QrEncoder.cs`) and the SkiaSharp line: package `Barcoded`.
- The licence texts do not change.

- [x] **Step 5: build and test**

Run: `dotnet build Barcoded.sln -c Release`, `dotnet build Barcoded/Barcoded.sln -c Release`, `dotnet test Barcoded.Tests -c Release`
Expected: no errors or warnings; 235 passed, 0 failed, 1 skipped (one more than before). `Barcoded.TestApp/bin/Release/net48/` has `Barcoded.Gs1.dll`.

- [x] **Step 6: try it as a user, outside the repository**

A console program (net8.0) that references only `Barcoded.Gs1.csproj` and runs:

```csharp
var data = Gs1ElementString.Parse("(01)09506000134352(10)ABC123(17)261231");
Console.WriteLine(data.Validate().IsValid);
Console.WriteLine(data.ToDigitalLink());
Console.WriteLine(Gs1ElementString.ToValidData("(01)09506000134352(10)ABC123", Gs1Validation.All));
```

Expected: `True`, `https://id.gs1.org/01/09506000134352/10/ABC123?17=261231`, `010950600013435210ABC123`. The output folder has no SkiaSharp file and no `Barcoded.dll`.

- [x] **Step 7: check the packages, outside the repository**

Run: `dotnet pack` on each project, with `-o` to a temporary folder.
Expected: `Barcoded.Gs1` has no dependencies; `Barcoded` depends on `Barcoded.Gs1` and SkiaSharp; both contain `THIRD-PARTY-NOTICES.txt` and a DLL for each target. Nothing is published.

- [x] **Step 8: check the files**

Run: `git ls-files --eol | grep -E 'w/(lf|mixed)'` and `git diff HEAD -M --stat`
Expected: only the two `SVGs/*.svg`, which were already LF; the seven files appear as renames. The BOMs are kept.

Suggested message: `Move the GS1 engine to its own project, Barcoded.Gs1 (CR-003)`

## Task 2: Documentation

**Files**

- `README.md`: section Install, with which project to reference for each need (the table of CR-003). SkiaSharp is a package of `Barcoded` only.
- `Docs/02-Architecture/GS1-Engine.md`: links to the six `.cs` files and the path of the dictionary; a line on the project they are in, and that `Gs` and `ToValidData` are public.
- `Docs/02-Architecture/GS1-Rules.md`: links to the dictionary and to `Gs1Linters.cs`.
- `Docs/02-Architecture/System-Overview.md`: the two projects and the direction of the reference.
- `Docs/04-Applications/Barcoded.md`, `Docs/04-Applications/GS1-Guide.md`, `Docs/00-Project/Overview.md`, `Docs/10-Development/Dependencies.md`: the new project, its targets and that it has no dependencies.
- `Docs/05-Requirements/Change-Requests/CR-003-GS1-Package-Split.md`: `implementation_state: "Implemented"` and an implementation log with what was run.
- `Docs/README.md`, `Docs/00-Project/Progress.md`: CR-003 implemented; next is CR-005 (then called CR-004).

CR-001, CR-002, its brief and the audit are records of their date and keep the old paths.

- [x] **Step 1: make the changes above**
- [x] **Step 2: check that no current document has an old path**

Run: `grep -rnE 'Barcoded/(Gs1[A-Z]|gs1-syntax)' README.md THIRD-PARTY-NOTICES.txt Docs --include=*.md --include=*.txt`
Expected: only lines of CR-002, its brief and this plan.

- [x] **Step 3: check that the relative links of the changed documents point to files that exist, and the line endings (as in task 1, step 8)**

Suggested message: `Document the Barcoded.Gs1 project (CR-003)`
