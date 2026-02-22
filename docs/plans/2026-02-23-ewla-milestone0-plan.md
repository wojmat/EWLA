# EWLA Milestone 0 Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Build the "aha loop" — hotkey → snip → OCR → classify (Error/Search) → popup near cursor — as a Windows tray app.

**Architecture:** Vertical slice through 4 projects: Ewla.Core (interfaces, classifier, router, models), Ewla.Providers (ErrorWhisperer + SmartSearch), Ewla.Platform.Windows (hotkey, capture, OCR), Ewla.App (WPF tray host, overlay, popup). Core has no Windows deps; testable headlessly.

**Tech Stack:** C# 12, .NET 8 LTS, WPF, Windows.Media.Ocr, xUnit + FluentAssertions, Serilog, dotnet CLI

**Design Doc:** `docs/plans/2026-02-23-ewla-milestone0-design.md`

**Note:** This project targets Windows. WPF/platform projects compile only on Windows (require `Microsoft.NET.Sdk.WindowsDesktop`). Core + Providers + Tests can build/run cross-platform. On Linux/WSL, `dotnet build` and `dotnet test` will work for non-WPF projects only; full build requires Windows or CI.

---

## Task 1: Repo Scaffolding — Solution, Projects, Build Config

**Files:**
- Create: `global.json`
- Create: `.editorconfig`
- Create: `.gitignore`
- Create: `EWLA.sln`
- Create: `src/Ewla.Core/Ewla.Core.csproj`
- Create: `src/Ewla.Providers/Ewla.Providers.csproj`
- Create: `src/Ewla.Platform.Windows/Ewla.Platform.Windows.csproj`
- Create: `src/Ewla.App/Ewla.App.csproj`
- Create: `tests/Ewla.Tests/Ewla.Tests.csproj`

**Step 1: Create global.json to pin .NET 8 SDK**

```json
{
  "sdk": {
    "version": "8.0.100",
    "rollForward": "latestFeature"
  }
}
```

**Step 2: Create .editorconfig**

Standard C# editorconfig: 4-space indent, LF line endings, `file_scoped` namespaces, nullable enabled.

**Step 3: Create .gitignore**

Standard .NET gitignore (bin/, obj/, .vs/, *.user, etc.)

**Step 4: Create solution and projects via dotnet CLI**

```bash
dotnet new sln -n EWLA
dotnet new classlib -n Ewla.Core -o src/Ewla.Core --framework net8.0
dotnet new classlib -n Ewla.Providers -o src/Ewla.Providers --framework net8.0
dotnet new classlib -n Ewla.Platform.Windows -o src/Ewla.Platform.Windows --framework net8.0-windows
dotnet new wpf -n Ewla.App -o src/Ewla.App --framework net8.0-windows
dotnet new xunit -n Ewla.Tests -o tests/Ewla.Tests --framework net8.0
```

**Step 5: Wire project references**

- Ewla.Providers → references Ewla.Core
- Ewla.Platform.Windows → references Ewla.Core
- Ewla.App → references Ewla.Core, Ewla.Providers, Ewla.Platform.Windows
- Ewla.Tests → references Ewla.Core, Ewla.Providers

```bash
dotnet sln add src/Ewla.Core src/Ewla.Providers src/Ewla.Platform.Windows src/Ewla.App tests/Ewla.Tests
dotnet add src/Ewla.Providers reference src/Ewla.Core
dotnet add src/Ewla.Platform.Windows reference src/Ewla.Core
dotnet add src/Ewla.App reference src/Ewla.Core src/Ewla.Providers src/Ewla.Platform.Windows
dotnet add tests/Ewla.Tests reference src/Ewla.Core src/Ewla.Providers
```

**Step 6: Add NuGet packages**

```bash
dotnet add tests/Ewla.Tests package FluentAssertions
dotnet add src/Ewla.App package Serilog
dotnet add src/Ewla.App package Serilog.Sinks.File
dotnet add src/Ewla.App package Microsoft.Extensions.DependencyInjection
```

**Step 7: Enable nullable + implicit usings in all csproj files**

Ensure all `.csproj` files have:
```xml
<Nullable>enable</Nullable>
<ImplicitUsings>enable</ImplicitUsings>
```

**Step 8: Delete auto-generated placeholder files**

Remove `Class1.cs` from Core, Providers, Platform.Windows. Remove `UnitTest1.cs` from Tests.

**Step 9: Verify build**

```bash
dotnet build EWLA.sln -c Release
```

Expected: Build succeeds (on Windows). On Linux/WSL, WPF projects will fail — this is expected. Core + Providers + Tests should build.

**Step 10: Commit**

```bash
git add -A
git commit -m "scaffold: solution structure with 4 projects + test project"
```

---

## Task 2: Core Interfaces and Models

**Files:**
- Create: `src/Ewla.Core/Ocr/IOcrEngine.cs`
- Create: `src/Ewla.Core/Ocr/OcrResult.cs`
- Create: `src/Ewla.Core/Classification/TextKind.cs`
- Create: `src/Ewla.Core/Classification/Classification.cs`
- Create: `src/Ewla.Core/Classification/IClassifier.cs`
- Create: `src/Ewla.Core/Routing/IActionRouter.cs`
- Create: `src/Ewla.Core/Providers/IActionProvider.cs`
- Create: `src/Ewla.Core/Providers/ResponseModel.cs`
- Create: `src/Ewla.Core/Providers/ActionButton.cs`
- Create: `src/Ewla.Core/Providers/ActionKind.cs`

**Step 1: Create OCR interfaces and models**

`src/Ewla.Core/Ocr/IOcrEngine.cs`:
```csharp
namespace Ewla.Core.Ocr;

public interface IOcrEngine
{
    Task<OcrResult> RecognizeAsync(byte[] pngBytes);
}
```

`src/Ewla.Core/Ocr/OcrResult.cs`:
```csharp
namespace Ewla.Core.Ocr;

public record OcrResult(string Text, IReadOnlyList<OcrLine> Lines, float Confidence, string Engine);
public record OcrLine(string Text, int LineNumber);
```

**Step 2: Create Classification types**

`src/Ewla.Core/Classification/TextKind.cs`:
```csharp
namespace Ewla.Core.Classification;

public enum TextKind { Error, Search }
```

`src/Ewla.Core/Classification/Classification.cs`:
```csharp
namespace Ewla.Core.Classification;

public record Classification(
    TextKind Kind,
    float Confidence,
    IReadOnlyList<string> Signals,
    Dictionary<string, string> Metadata);
```

`src/Ewla.Core/Classification/IClassifier.cs`:
```csharp
namespace Ewla.Core.Classification;

public interface IClassifier
{
    Classification Classify(string text);
}
```

**Step 3: Create Routing and Provider interfaces**

`src/Ewla.Core/Routing/IActionRouter.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Providers;

namespace Ewla.Core.Routing;

public interface IActionRouter
{
    IActionProvider Route(Classification classification);
}
```

`src/Ewla.Core/Providers/IActionProvider.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Ocr;

namespace Ewla.Core.Providers;

public interface IActionProvider
{
    Task<ResponseModel> GenerateResponseAsync(Classification classification, OcrResult ocrResult);
}
```

`src/Ewla.Core/Providers/ActionKind.cs`:
```csharp
namespace Ewla.Core.Providers;

public enum ActionKind { Copy, OpenUrl, ExpandDetail }
```

`src/Ewla.Core/Providers/ActionButton.cs`:
```csharp
namespace Ewla.Core.Providers;

public record ActionButton(string Label, ActionKind Kind, string? Payload);
```

`src/Ewla.Core/Providers/ResponseModel.cs`:
```csharp
namespace Ewla.Core.Providers;

public record ResponseModel(string Title, string Body, IReadOnlyList<ActionButton> Actions);
```

**Step 4: Verify build**

```bash
dotnet build src/Ewla.Core -c Release
```

Expected: Success.

**Step 5: Commit**

```bash
git add src/Ewla.Core/
git commit -m "feat(core): add interfaces and models for OCR, classification, routing, and providers"
```

---

## Task 3: Classifier — TDD

**Files:**
- Create: `src/Ewla.Core/Classification/ClassifierRule.cs`
- Create: `src/Ewla.Core/Classification/RuleBasedClassifier.cs`
- Create: `tests/Ewla.Tests/Classification/RuleBasedClassifierTests.cs`

**Step 1: Write failing tests for the classifier**

`tests/Ewla.Tests/Classification/RuleBasedClassifierTests.cs`:
```csharp
using Ewla.Core.Classification;
using FluentAssertions;

namespace Ewla.Tests.Classification;

public class RuleBasedClassifierTests
{
    private readonly RuleBasedClassifier _sut = new();

    [Theory]
    [InlineData("error C2065: 'foo': undeclared identifier", TextKind.Error, "msvc-error-code")]
    [InlineData("fatal error C1083: Cannot open include file: 'missing.h'", TextKind.Error, "msvc-fatal")]
    [InlineData("LINK : fatal error LNK2019: unresolved external symbol", TextKind.Error, "msvc-linker")]
    [InlineData("warning C4244: conversion from 'int' to 'float'", TextKind.Error, "msvc-warning")]
    public void Classify_MsvcPatterns_ReturnsError(string text, TextKind expectedKind, string expectedSignal)
    {
        var result = _sut.Classify(text);

        result.Kind.Should().Be(expectedKind);
        result.Confidence.Should().BeGreaterOrEqualTo(0.3f);
        result.Signals.Should().Contain(expectedSignal);
    }

    [Theory]
    [InlineData("Traceback (most recent call last):\n  File \"test.py\", line 1")]
    [InlineData("NullReferenceException: Object reference not set to an instance of an object")]
    public void Classify_GenericErrorPatterns_ReturnsError(string text)
    {
        var result = _sut.Classify(text);

        result.Kind.Should().Be(TextKind.Error);
        result.Confidence.Should().BeGreaterOrEqualTo(0.3f);
    }

    [Theory]
    [InlineData("   at MyApp.Program.Main(String[] args) in C:\\src\\Program.cs:line 42\n   at MyApp.Startup.Run() in C:\\src\\Startup.cs:line 10")]
    public void Classify_StackTraceFrames_ReturnsError(string text)
    {
        var result = _sut.Classify(text);

        result.Kind.Should().Be(TextKind.Error);
        result.Signals.Should().Contain("stack-frame");
    }

    [Theory]
    [InlineData("how to center a div in css")]
    [InlineData("Hello world")]
    [InlineData("The quick brown fox jumps over the lazy dog")]
    public void Classify_PlainText_ReturnsSearch(string text)
    {
        var result = _sut.Classify(text);

        result.Kind.Should().Be(TextKind.Search);
    }

    [Fact]
    public void Classify_MsvcError_ExtractsErrorCodeInMetadata()
    {
        var result = _sut.Classify("error C2065: 'foo': undeclared identifier");

        result.Metadata.Should().ContainKey("errorCode");
        result.Metadata["errorCode"].Should().Be("C2065");
    }

    [Fact]
    public void Classify_LinkerError_ExtractsErrorCodeInMetadata()
    {
        var result = _sut.Classify("LINK : fatal error LNK2019: unresolved external symbol _main");

        result.Metadata.Should().ContainKey("errorCode");
        result.Metadata["errorCode"].Should().Be("LNK2019");
    }

    [Fact]
    public void Classify_EmptyString_ReturnsSearch()
    {
        var result = _sut.Classify("");

        result.Kind.Should().Be(TextKind.Search);
        result.Confidence.Should().Be(0f);
    }

    [Fact]
    public void Classify_MsvcWarningAlone_ReturnsSearch()
    {
        // A single warning with 0.3 confidence is below 0.6 threshold → Search
        var result = _sut.Classify("warning C4244: conversion");

        result.Kind.Should().Be(TextKind.Search);
        result.Signals.Should().Contain("msvc-warning");
    }

    [Fact]
    public void Classify_MultipleSignals_CumulatesConfidence()
    {
        // warning (0.3) + generic-error (0.3) = 0.6 → Error
        var text = "warning C4244: conversion\nError: something went wrong";
        var result = _sut.Classify(text);

        result.Kind.Should().Be(TextKind.Error);
        result.Confidence.Should().BeGreaterOrEqualTo(0.6f);
    }
}
```

**Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Ewla.Tests -c Release -v minimal
```

Expected: FAIL — `RuleBasedClassifier` does not exist yet.

**Step 3: Implement ClassifierRule model**

`src/Ewla.Core/Classification/ClassifierRule.cs`:
```csharp
using System.Text.RegularExpressions;

namespace Ewla.Core.Classification;

public record ClassifierRule(
    Regex Pattern,
    string Signal,
    float ConfidenceBoost,
    int MaxMatches = 1,
    string? MetadataKey = null,
    string? MetadataGroupName = null);
```

**Step 4: Implement RuleBasedClassifier**

`src/Ewla.Core/Classification/RuleBasedClassifier.cs`:
```csharp
using System.Text.RegularExpressions;

namespace Ewla.Core.Classification;

public class RuleBasedClassifier : IClassifier
{
    private const float ErrorThreshold = 0.6f;

    private static readonly List<ClassifierRule> Rules =
    [
        new(new Regex(@"fatal error (C\d{4}):", RegexOptions.Compiled),
            "msvc-fatal", 0.6f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"(?<!fatal )error (C\d{4}):", RegexOptions.Compiled),
            "msvc-error-code", 0.5f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"warning (C\d{4}):", RegexOptions.Compiled),
            "msvc-warning", 0.3f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"LINK\s*:\s*fatal error (LNK\d{4}):", RegexOptions.Compiled),
            "msvc-linker", 0.6f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"Traceback \(most recent call last\)", RegexOptions.Compiled),
            "python-traceback", 0.5f),

        new(new Regex(@"(?:^|\n)\s*(?:Exception|Error):", RegexOptions.Compiled),
            "generic-error", 0.3f),

        new(new Regex(@"at .+(?:\(\d+\)|:\d+|:line \d+)", RegexOptions.Compiled),
            "stack-frame", 0.15f, MaxMatches: 3),
    ];

    public Classification Classify(string text)
    {
        if (string.IsNullOrEmpty(text))
            return new Classification(TextKind.Search, 0f, [], new Dictionary<string, string>());

        float confidence = 0f;
        var signals = new List<string>();
        var metadata = new Dictionary<string, string>();

        foreach (var rule in Rules)
        {
            var matches = rule.Pattern.Matches(text);
            if (matches.Count == 0) continue;

            int count = Math.Min(matches.Count, rule.MaxMatches);
            confidence += rule.ConfidenceBoost * count;
            signals.Add(rule.Signal);

            if (rule.MetadataKey is not null && rule.MetadataGroupName is not null
                && !metadata.ContainsKey(rule.MetadataKey))
            {
                var group = matches[0].Groups[rule.MetadataGroupName];
                if (group.Success)
                    metadata[rule.MetadataKey] = group.Value;
            }
        }

        var kind = confidence >= ErrorThreshold ? TextKind.Error : TextKind.Search;
        return new Classification(kind, confidence, signals.AsReadOnly(), metadata);
    }
}
```

**Step 5: Run tests to verify they pass**

```bash
dotnet test tests/Ewla.Tests -c Release -v minimal
```

Expected: All tests PASS.

**Step 6: Commit**

```bash
git add src/Ewla.Core/Classification/ tests/Ewla.Tests/Classification/
git commit -m "feat(core): rule-based classifier with MSVC + generic error patterns (TDD)"
```

---

## Task 4: ErrorWhisperer Provider — TDD

**Files:**
- Create: `src/Ewla.Providers/ErrorWhisperer/ErrorExplanation.cs`
- Create: `src/Ewla.Providers/ErrorWhisperer/ErrorWhispererProvider.cs`
- Create: `tests/Ewla.Tests/Providers/ErrorWhispererProviderTests.cs`

**Step 1: Write failing tests**

`tests/Ewla.Tests/Providers/ErrorWhispererProviderTests.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Providers.ErrorWhisperer;
using FluentAssertions;

namespace Ewla.Tests.Providers;

public class ErrorWhispererProviderTests
{
    private readonly ErrorWhispererProvider _sut = new();

    private static OcrResult MakeOcrResult(string text) =>
        new(text, [new OcrLine(text, 1)], 0.95f, "Test");

    private static Classification MakeClassification(string errorCode, params string[] signals) =>
        new(TextKind.Error, 0.6f, signals,
            new Dictionary<string, string> { ["errorCode"] = errorCode });

    [Theory]
    [InlineData("C2065", "undeclared identifier")]
    [InlineData("C2061", "syntax error")]
    [InlineData("C1083", "include file")]
    [InlineData("LNK2019", "unresolved external")]
    [InlineData("LNK1120", "unresolved external")]
    public async Task GenerateResponse_KnownErrorCode_ContainsRelevantExplanation(
        string errorCode, string expectedBodyFragment)
    {
        var classification = MakeClassification(errorCode, "msvc-error-code");
        var ocrResult = MakeOcrResult($"error {errorCode}: some details");

        var result = await _sut.GenerateResponseAsync(classification, ocrResult);

        result.Title.Should().Contain(errorCode);
        result.Body.Should().ContainEquivalentOf(expectedBodyFragment);
    }

    [Fact]
    public async Task GenerateResponse_KnownCode_HasCopyAndSearchActions()
    {
        var classification = MakeClassification("C2065", "msvc-error-code");
        var ocrResult = MakeOcrResult("error C2065: 'x': undeclared identifier");

        var result = await _sut.GenerateResponseAsync(classification, ocrResult);

        result.Actions.Should().Contain(a => a.Kind == ActionKind.Copy);
        result.Actions.Should().Contain(a => a.Kind == ActionKind.OpenUrl);
    }

    [Fact]
    public async Task GenerateResponse_KnownCode_HasExpandDetailAction()
    {
        var classification = MakeClassification("C2065", "msvc-error-code");
        var ocrResult = MakeOcrResult("error C2065: 'x': undeclared identifier");

        var result = await _sut.GenerateResponseAsync(classification, ocrResult);

        result.Actions.Should().Contain(a => a.Kind == ActionKind.ExpandDetail);
    }

    [Fact]
    public async Task GenerateResponse_UnknownCode_ReturnsGenericExplanation()
    {
        var classification = MakeClassification("C9999", "msvc-error-code");
        var ocrResult = MakeOcrResult("error C9999: something unusual");

        var result = await _sut.GenerateResponseAsync(classification, ocrResult);

        result.Title.Should().Contain("C9999");
        result.Body.Should().NotBeNullOrWhiteSpace();
        result.Actions.Should().Contain(a => a.Kind == ActionKind.Copy);
        result.Actions.Should().Contain(a => a.Kind == ActionKind.OpenUrl);
    }
}
```

**Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "ErrorWhisperer" -v minimal
```

Expected: FAIL — classes don't exist yet.

**Step 3: Implement ErrorExplanation data**

`src/Ewla.Providers/ErrorWhisperer/ErrorExplanation.cs`:
```csharp
namespace Ewla.Providers.ErrorWhisperer;

public record ErrorExplanation(string Title, string Summary, string Detail);

public static class ErrorDatabase
{
    public static readonly Dictionary<string, ErrorExplanation> KnownErrors = new()
    {
        ["C2065"] = new(
            "Undeclared Identifier",
            "This usually means the variable or type hasn't been declared in the current scope, or you're missing a #include directive.",
            "Common causes:\n- Typo in the identifier name\n- Missing #include for the header that declares it\n- The declaration is in a different namespace (missing 'using namespace' or qualified name)\n- The variable is declared in a different scope (e.g., inside an if block)"),

        ["C2061"] = new(
            "Syntax Error",
            "The compiler encountered an unexpected token. This is usually caused by a missing semicolon, mismatched braces, or a bad template declaration.",
            "Common causes:\n- Missing semicolon at the end of a class definition or statement\n- Mismatched parentheses or braces\n- Incorrect template syntax\n- Using a keyword as an identifier"),

        ["C1083"] = new(
            "Cannot Open Include File",
            "The compiler cannot find the specified include file. Check that the file exists and the include path is configured correctly.",
            "Common causes:\n- The header file doesn't exist or has a different name\n- The include directory isn't in the project's include paths\n- Case sensitivity mismatch (especially when cross-compiling)\n- Relative path is wrong from the including file's location"),

        ["LNK2019"] = new(
            "Unresolved External Symbol",
            "The linker found a declaration but no definition for a symbol. This means something was declared (e.g., in a header) but never implemented or its library wasn't linked.",
            "Common causes:\n- Function declared in a header but never defined in any .cpp file\n- Missing library in the linker inputs (e.g., forgot to link a .lib)\n- Name mangling mismatch (missing extern \"C\" for C functions called from C++)\n- The .cpp file containing the definition isn't part of the build"),

        ["LNK1120"] = new(
            "Unresolved Externals",
            "This is a summary error indicating one or more unresolved external symbols. Look for accompanying LNK2019 errors above — they identify the specific missing symbols.",
            "This error always accompanies LNK2019 errors. Fix the LNK2019 errors and this one will resolve.\n\nSee the LNK2019 explanations for specific guidance on each unresolved symbol."),
    };
}
```

**Step 4: Implement ErrorWhispererProvider**

`src/Ewla.Providers/ErrorWhisperer/ErrorWhispererProvider.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;

namespace Ewla.Providers.ErrorWhisperer;

public class ErrorWhispererProvider : IActionProvider
{
    public Task<ResponseModel> GenerateResponseAsync(Classification classification, OcrResult ocrResult)
    {
        var errorCode = classification.Metadata.GetValueOrDefault("errorCode", "Unknown");

        if (ErrorDatabase.KnownErrors.TryGetValue(errorCode, out var explanation))
        {
            var response = new ResponseModel(
                $"MSVC Error {errorCode}: {explanation.Title}",
                explanation.Summary,
                [
                    new ActionButton("Copy", ActionKind.Copy, explanation.Summary),
                    new ActionButton("Search", ActionKind.OpenUrl,
                        $"https://www.google.com/search?q=MSVC+error+{errorCode}"),
                    new ActionButton("Why this happened", ActionKind.ExpandDetail, explanation.Detail),
                ]);
            return Task.FromResult(response);
        }

        var generic = new ResponseModel(
            $"Error {errorCode}",
            $"This appears to be a compiler or linker error ({errorCode}). Use the Search button to find more information.",
            [
                new ActionButton("Copy", ActionKind.Copy, ocrResult.Text),
                new ActionButton("Search", ActionKind.OpenUrl,
                    $"https://www.google.com/search?q=MSVC+error+{errorCode}"),
            ]);
        return Task.FromResult(generic);
    }
}
```

**Step 5: Run tests to verify they pass**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "ErrorWhisperer" -v minimal
```

Expected: All PASS.

**Step 6: Commit**

```bash
git add src/Ewla.Providers/ErrorWhisperer/ tests/Ewla.Tests/Providers/
git commit -m "feat(providers): ErrorWhisperer with 5 MSVC error explanations (TDD)"
```

---

## Task 5: SmartSearch Provider — TDD

**Files:**
- Create: `src/Ewla.Providers/SmartSearch/SmartSearchProvider.cs`
- Create: `tests/Ewla.Tests/Providers/SmartSearchProviderTests.cs`

**Step 1: Write failing tests**

`tests/Ewla.Tests/Providers/SmartSearchProviderTests.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Providers.SmartSearch;
using FluentAssertions;

namespace Ewla.Tests.Providers;

public class SmartSearchProviderTests
{
    private readonly SmartSearchProvider _sut = new();

    private static OcrResult MakeOcrResult(string text) =>
        new(text, [new OcrLine(text, 1)], 0.95f, "Test");

    private static Classification MakeSearch(params string[] signals) =>
        new(TextKind.Search, 0f, signals, new Dictionary<string, string>());

    [Fact]
    public async Task GenerateResponse_CollapsesWhitespace()
    {
        var ocrResult = MakeOcrResult("how  to   center\n\na   div");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Body.Should().NotContain("  ");
        result.Body.Should().NotContain("\n");
    }

    [Fact]
    public async Task GenerateResponse_RemovesOcrArtifacts()
    {
        var ocrResult = MakeOcrResult("> | how to fix ~ error");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Body.Should().NotStartWith(">");
        result.Body.Should().NotContain("|");
        result.Body.Should().NotContain("~");
    }

    [Fact]
    public async Task GenerateResponse_TruncatesLongText()
    {
        var longText = new string('a', 500);
        var ocrResult = MakeOcrResult(longText);
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Body.Length.Should().BeLessOrEqualTo(210); // 200 + small buffer for "..."
    }

    [Fact]
    public async Task GenerateResponse_PrependsContextHint_WhenMsvcSignals()
    {
        var classification = MakeSearch("msvc-warning");
        var ocrResult = MakeOcrResult("some warning text");
        var result = await _sut.GenerateResponseAsync(classification, ocrResult);

        result.Body.Should().StartWith("MSVC");
    }

    [Fact]
    public async Task GenerateResponse_HasSearchAction()
    {
        var ocrResult = MakeOcrResult("how to fix error");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Actions.Should().Contain(a => a.Kind == ActionKind.OpenUrl);
        result.Actions.First(a => a.Kind == ActionKind.OpenUrl).Payload
            .Should().StartWith("https://");
    }

    [Fact]
    public async Task GenerateResponse_HasCopyAction()
    {
        var ocrResult = MakeOcrResult("query text");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Actions.Should().Contain(a => a.Kind == ActionKind.Copy);
    }

    [Fact]
    public async Task GenerateResponse_Title_IndicatesSearch()
    {
        var ocrResult = MakeOcrResult("some text");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Title.Should().ContainEquivalentOf("search");
    }
}
```

**Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "SmartSearch" -v minimal
```

Expected: FAIL.

**Step 3: Implement SmartSearchProvider**

`src/Ewla.Providers/SmartSearch/SmartSearchProvider.cs`:
```csharp
using System.Text.RegularExpressions;
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;

namespace Ewla.Providers.SmartSearch;

public partial class SmartSearchProvider : IActionProvider
{
    private const int MaxQueryLength = 200;

    [GeneratedRegex(@"[|~]")]
    private static partial Regex OcrArtifacts();

    [GeneratedRegex(@"^\s*>\s*", RegexOptions.Multiline)]
    private static partial Regex LeadingChevrons();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    public Task<ResponseModel> GenerateResponseAsync(Classification classification, OcrResult ocrResult)
    {
        var query = RewriteQuery(ocrResult.Text, classification);

        var searchUrl = $"https://www.google.com/search?q={Uri.EscapeDataString(query)}";

        var response = new ResponseModel(
            "Smart Search",
            query,
            [
                new ActionButton("Copy", ActionKind.Copy, query),
                new ActionButton("Search", ActionKind.OpenUrl, searchUrl),
            ]);

        return Task.FromResult(response);
    }

    private static string RewriteQuery(string text, Classification classification)
    {
        var query = text;

        // Remove OCR artifacts
        query = OcrArtifacts().Replace(query, "");
        query = LeadingChevrons().Replace(query, "");

        // Collapse whitespace
        query = Whitespace().Replace(query, " ").Trim();

        // Prepend context hint if MSVC-related signals present
        var hasMsvcSignal = classification.Signals.Any(s => s.StartsWith("msvc", StringComparison.OrdinalIgnoreCase));
        if (hasMsvcSignal)
            query = $"MSVC {query}";

        // Truncate
        if (query.Length > MaxQueryLength)
            query = query[..MaxQueryLength] + "...";

        return query;
    }
}
```

**Step 4: Run tests to verify they pass**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "SmartSearch" -v minimal
```

Expected: All PASS.

**Step 5: Commit**

```bash
git add src/Ewla.Providers/SmartSearch/ tests/Ewla.Tests/Providers/
git commit -m "feat(providers): SmartSearch query rewriting with OCR cleanup (TDD)"
```

---

## Task 6: Action Router — TDD

**Files:**
- Create: `src/Ewla.Core/Routing/DefaultActionRouter.cs`
- Create: `tests/Ewla.Tests/Routing/DefaultActionRouterTests.cs`

**Step 1: Write failing tests**

`tests/Ewla.Tests/Routing/DefaultActionRouterTests.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Providers;
using Ewla.Core.Routing;
using FluentAssertions;

namespace Ewla.Tests.Routing;

public class DefaultActionRouterTests
{
    [Fact]
    public void Route_ErrorKind_ReturnsErrorProvider()
    {
        var errorProvider = new StubProvider("error");
        var searchProvider = new StubProvider("search");
        var router = new DefaultActionRouter(errorProvider, searchProvider);

        var classification = new Classification(TextKind.Error, 0.8f, ["msvc-error-code"], new());

        var result = router.Route(classification);

        result.Should().BeSameAs(errorProvider);
    }

    [Fact]
    public void Route_SearchKind_ReturnsSearchProvider()
    {
        var errorProvider = new StubProvider("error");
        var searchProvider = new StubProvider("search");
        var router = new DefaultActionRouter(errorProvider, searchProvider);

        var classification = new Classification(TextKind.Search, 0f, [], new());

        var result = router.Route(classification);

        result.Should().BeSameAs(searchProvider);
    }

    private class StubProvider(string name) : IActionProvider
    {
        public string Name => name;

        public Task<ResponseModel> GenerateResponseAsync(Classification classification, Ocr.OcrResult ocrResult)
            => Task.FromResult(new ResponseModel(name, "", []));
    }
}
```

**Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "DefaultActionRouter" -v minimal
```

Expected: FAIL.

**Step 3: Implement DefaultActionRouter**

`src/Ewla.Core/Routing/DefaultActionRouter.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Providers;

namespace Ewla.Core.Routing;

public class DefaultActionRouter : IActionRouter
{
    private readonly IActionProvider _errorProvider;
    private readonly IActionProvider _searchProvider;

    public DefaultActionRouter(IActionProvider errorProvider, IActionProvider searchProvider)
    {
        _errorProvider = errorProvider;
        _searchProvider = searchProvider;
    }

    public IActionProvider Route(Classification classification)
    {
        return classification.Kind switch
        {
            TextKind.Error => _errorProvider,
            _ => _searchProvider,
        };
    }
}
```

**Step 4: Run tests to verify they pass**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "DefaultActionRouter" -v minimal
```

Expected: All PASS.

**Step 5: Commit**

```bash
git add src/Ewla.Core/Routing/ tests/Ewla.Tests/Routing/
git commit -m "feat(core): action router maps classification kind to provider (TDD)"
```

---

## Task 7: Config System

**Files:**
- Create: `src/Ewla.Core/Config/AppConfig.cs`
- Create: `src/Ewla.Core/Config/ConfigService.cs`
- Create: `tests/Ewla.Tests/Config/ConfigServiceTests.cs`

**Step 1: Write failing tests**

`tests/Ewla.Tests/Config/ConfigServiceTests.cs`:
```csharp
using Ewla.Core.Config;
using FluentAssertions;

namespace Ewla.Tests.Config;

public class ConfigServiceTests
{
    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var service = new ConfigService(tempDir);
            var config = service.Load();

            config.Hotkey.Should().Be("Ctrl+Shift+X");
            config.OcrEngine.Should().Be("WindowsOcr");
            config.EnableHistory.Should().BeFalse();
            config.EnableAiProvider.Should().BeFalse();
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_ValidFile_ReadsValues()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var configPath = Path.Combine(tempDir, "config.json");
            File.WriteAllText(configPath, """
                {
                    "hotkey": "Ctrl+Alt+Z",
                    "ocrEngine": "Tesseract",
                    "enableHistory": true,
                    "enableAiProvider": false
                }
                """);

            var service = new ConfigService(tempDir);
            var config = service.Load();

            config.Hotkey.Should().Be("Ctrl+Alt+Z");
            config.OcrEngine.Should().Be("Tesseract");
            config.EnableHistory.Should().BeTrue();
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_InvalidJson_ReturnsDefaults()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            File.WriteAllText(Path.Combine(tempDir, "config.json"), "not json{{{");

            var service = new ConfigService(tempDir);
            var config = service.Load();

            config.Hotkey.Should().Be("Ctrl+Shift+X");
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Save_CreatesFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var service = new ConfigService(tempDir);
            var config = new AppConfig { Hotkey = "Ctrl+Alt+Z" };
            service.Save(config);

            File.Exists(Path.Combine(tempDir, "config.json")).Should().BeTrue();

            var loaded = service.Load();
            loaded.Hotkey.Should().Be("Ctrl+Alt+Z");
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }
}
```

**Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "ConfigService" -v minimal
```

Expected: FAIL.

**Step 3: Implement AppConfig and ConfigService**

`src/Ewla.Core/Config/AppConfig.cs`:
```csharp
namespace Ewla.Core.Config;

public class AppConfig
{
    public string Hotkey { get; set; } = "Ctrl+Shift+X";
    public string OcrEngine { get; set; } = "WindowsOcr";
    public bool EnableHistory { get; set; } = false;
    public bool EnableAiProvider { get; set; } = false;
}
```

`src/Ewla.Core/Config/ConfigService.cs`:
```csharp
using System.Text.Json;

namespace Ewla.Core.Config;

public class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly string _configPath;

    public ConfigService(string configDirectory)
    {
        _configPath = Path.Combine(configDirectory, "config.json");
    }

    public AppConfig Load()
    {
        if (!File.Exists(_configPath))
            return new AppConfig();

        try
        {
            var json = File.ReadAllText(_configPath);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch
        {
            return new AppConfig();
        }
    }

    public void Save(AppConfig config)
    {
        var directory = Path.GetDirectoryName(_configPath);
        if (directory is not null && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(_configPath, json);
    }
}
```

**Step 4: Run tests to verify they pass**

```bash
dotnet test tests/Ewla.Tests -c Release --filter "ConfigService" -v minimal
```

Expected: All PASS.

**Step 5: Commit**

```bash
git add src/Ewla.Core/Config/ tests/Ewla.Tests/Config/
git commit -m "feat(core): config service with JSON persistence and safe defaults (TDD)"
```

---

## Task 8: Platform.Windows — Global Hotkey Service

**Files:**
- Create: `src/Ewla.Platform.Windows/HotkeyService.cs`

> Note: This uses Win32 P/Invoke. Not unit-testable without a Windows message loop. Manual smoke test only.

**Step 1: Implement HotkeyService**

`src/Ewla.Platform.Windows/HotkeyService.cs`:
```csharp
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Ewla.Platform.Windows;

public class HotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID = 9000;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // Modifier flags
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_NOREPEAT = 0x4000;

    private IntPtr _windowHandle;
    private HwndSource? _source;

    public event EventHandler? HotkeyPressed;

    public bool Register(IntPtr windowHandle, string hotkeyString)
    {
        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle);
        _source?.AddHook(HwndHook);

        var (modifiers, key) = ParseHotkey(hotkeyString);
        return RegisterHotKey(_windowHandle, HOTKEY_ID, modifiers | MOD_NOREPEAT, key);
    }

    public void Unregister()
    {
        _source?.RemoveHook(HwndHook);
        UnregisterHotKey(_windowHandle, HOTKEY_ID);
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        return IntPtr.Zero;
    }

    private static (uint modifiers, uint vk) ParseHotkey(string hotkeyString)
    {
        uint modifiers = 0;
        uint vk = 0;

        var parts = hotkeyString.Split('+', StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= MOD_CONTROL;
                    break;
                case "SHIFT":
                    modifiers |= MOD_SHIFT;
                    break;
                case "ALT":
                    modifiers |= MOD_ALT;
                    break;
                default:
                    // Single character key or named key
                    if (part.Length == 1)
                        vk = (uint)char.ToUpperInvariant(part[0]);
                    else if (Enum.TryParse<ConsoleKey>(part, true, out var consoleKey))
                        vk = (uint)consoleKey;
                    break;
            }
        }
        return (modifiers, vk);
    }

    public void Dispose()
    {
        Unregister();
        _source?.Dispose();
    }
}
```

**Step 2: Verify build (Windows only)**

```bash
dotnet build src/Ewla.Platform.Windows -c Release
```

**Step 3: Commit**

```bash
git add src/Ewla.Platform.Windows/
git commit -m "feat(platform): global hotkey service with Win32 RegisterHotKey"
```

---

## Task 9: Platform.Windows — Screen Capture

**Files:**
- Create: `src/Ewla.Platform.Windows/ScreenCapture.cs`

**Step 1: Implement ScreenCapture**

`src/Ewla.Platform.Windows/ScreenCapture.cs`:
```csharp
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace Ewla.Platform.Windows;

public static class ScreenCapture
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
        IntPtr hdcSrc, int xSrc, int ySrc, uint rop);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    private const uint SRCCOPY = 0x00CC0020;

    /// <summary>
    /// Captures a screen region and returns PNG bytes.
    /// Coordinates are in device (physical) pixels.
    /// </summary>
    public static byte[] CaptureRegion(int x, int y, int width, int height)
    {
        var screenDc = GetDC(IntPtr.Zero);
        var memDc = CreateCompatibleDC(screenDc);
        var hBitmap = CreateCompatibleBitmap(screenDc, width, height);
        var oldBitmap = SelectObject(memDc, hBitmap);

        BitBlt(memDc, 0, 0, width, height, screenDc, x, y, SRCCOPY);

        SelectObject(memDc, oldBitmap);

        using var bitmap = Image.FromHbitmap(hBitmap);
        DeleteObject(hBitmap);
        DeleteDC(memDc);
        ReleaseDC(IntPtr.Zero, screenDc);

        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
```

**Step 2: Verify build (Windows only)**

```bash
dotnet build src/Ewla.Platform.Windows -c Release
```

Note: May need `<UseWindowsForms>true</UseWindowsForms>` in the csproj for `System.Drawing` access, or use `System.Drawing.Common` NuGet package. Adjust at build time.

**Step 3: Commit**

```bash
git add src/Ewla.Platform.Windows/
git commit -m "feat(platform): screen capture via Win32 BitBlt returning PNG bytes"
```

---

## Task 10: Platform.Windows — Windows OCR Engine

**Files:**
- Create: `src/Ewla.Platform.Windows/WindowsOcrEngine.cs`

**Step 1: Implement WindowsOcrEngine**

`src/Ewla.Platform.Windows/WindowsOcrEngine.cs`:
```csharp
using Ewla.Core.Ocr;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace Ewla.Platform.Windows;

public class WindowsOcrEngine : IOcrEngine
{
    public async Task<OcrResult> RecognizeAsync(byte[] pngBytes)
    {
        var ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (ocrEngine is null)
            throw new InvalidOperationException("Windows OCR engine is not available. No supported language found.");

        using var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(pngBytes);
            await writer.StoreAsync();
        }

        var decoder = await BitmapDecoder.CreateAsync(stream);
        var softwareBitmap = await decoder.GetSoftwareBitmapAsync();

        var result = await ocrEngine.RecognizeAsync(softwareBitmap);

        var lines = result.Lines
            .Select((line, i) => new OcrLine(line.Text, i + 1))
            .ToList();

        var text = string.Join("\n", result.Lines.Select(l => l.Text));
        var confidence = result.Text.Length > 0 ? 0.9f : 0f; // Windows OCR doesn't expose per-line confidence

        return new OcrResult(text, lines, confidence, "WindowsOcr");
    }
}
```

Note: This requires the `Microsoft.Windows.SDK.NET.Ref` package or Windows 10 SDK targeting. The csproj needs `<TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>` or similar. Adjust at build time.

**Step 2: Verify build (Windows only)**

```bash
dotnet build src/Ewla.Platform.Windows -c Release
```

**Step 3: Commit**

```bash
git add src/Ewla.Platform.Windows/
git commit -m "feat(platform): Windows OCR engine adapter using Windows.Media.Ocr"
```

---

## Task 11: App — Tray Host + Lifecycle

**Files:**
- Modify: `src/Ewla.App/App.xaml`
- Modify: `src/Ewla.App/App.xaml.cs`
- Create: `src/Ewla.App/Services/SnipOrchestrator.cs`
- Create: `src/Ewla.App/Resources/tray-icon.ico` (placeholder)

**Step 1: Configure App.xaml for tray-only startup (no main window)**

`src/Ewla.App/App.xaml` — remove `StartupUri`, add `Startup` event:
```xml
<Application x:Class="Ewla.App.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Startup="Application_Startup"
             ShutdownMode="OnExplicitShutdown">
    <Application.Resources />
</Application>
```

**Step 2: Implement App.xaml.cs with tray icon + DI**

`src/Ewla.App/App.xaml.cs`:
```csharp
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using Ewla.App.Services;
using Ewla.Core.Classification;
using Ewla.Core.Config;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Core.Routing;
using Ewla.Platform.Windows;
using Ewla.Providers.ErrorWhisperer;
using Ewla.Providers.SmartSearch;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Ewla.App;

public partial class App : System.Windows.Application
{
    private NotifyIcon? _trayIcon;
    private ServiceProvider? _services;
    private HotkeyService? _hotkeyService;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        ConfigureLogging();
        var services = ConfigureServices();
        _services = services.BuildServiceProvider();

        SetupTrayIcon();
        SetupHotkey();

        Log.Information("EWLA started");
    }

    private static void ConfigureLogging()
    {
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EWLA", "logs");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDir, "ewla-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();
    }

    private static ServiceCollection ConfigureServices()
    {
        var configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EWLA");

        var services = new ServiceCollection();
        services.AddSingleton(new ConfigService(configDir));
        services.AddSingleton<IClassifier, RuleBasedClassifier>();
        services.AddSingleton<IOcrEngine, WindowsOcrEngine>();
        services.AddSingleton<ErrorWhispererProvider>();
        services.AddSingleton<SmartSearchProvider>();
        services.AddSingleton<IActionRouter>(sp =>
            new DefaultActionRouter(
                sp.GetRequiredService<ErrorWhispererProvider>(),
                sp.GetRequiredService<SmartSearchProvider>()));
        services.AddSingleton<SnipOrchestrator>();
        return services;
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application, // Placeholder; replace with custom icon
            Visible = true,
            Text = "EWLA",
            ContextMenuStrip = new ContextMenuStrip()
        };

        _trayIcon.ContextMenuStrip.Items.Add("Snip (Ctrl+Shift+X)", null, (_, _) => TriggerSnip());
        _trayIcon.ContextMenuStrip.Items.Add("Exit", null, (_, _) => ExitApp());
        _trayIcon.DoubleClick += (_, _) => TriggerSnip();
    }

    private void SetupHotkey()
    {
        var configService = _services!.GetRequiredService<ConfigService>();
        var config = configService.Load();

        // Create a hidden window for hotkey message processing
        var helper = new System.Windows.Window { Width = 0, Height = 0, WindowStyle = WindowStyle.None, ShowInTaskbar = false };
        helper.Show();
        helper.Hide();

        var handle = new System.Windows.Interop.WindowInteropHelper(helper).Handle;
        _hotkeyService = new HotkeyService();

        if (!_hotkeyService.Register(handle, config.Hotkey))
        {
            Log.Warning("Failed to register hotkey {Hotkey}. It may be in use by another application.", config.Hotkey);
            _trayIcon?.ShowBalloonTip(3000, "EWLA",
                $"Could not register hotkey {config.Hotkey}. It may be in use by another application.",
                ToolTipIcon.Warning);
        }

        _hotkeyService.HotkeyPressed += (_, _) => TriggerSnip();
    }

    private void TriggerSnip()
    {
        var orchestrator = _services?.GetRequiredService<SnipOrchestrator>();
        orchestrator?.StartSnipAsync();
    }

    private void ExitApp()
    {
        _hotkeyService?.Dispose();
        _trayIcon?.Dispose();
        _services?.Dispose();
        Log.CloseAndFlush();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _trayIcon?.Dispose();
        _services?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
```

**Step 3: Create SnipOrchestrator stub**

`src/Ewla.App/Services/SnipOrchestrator.cs`:
```csharp
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Routing;
using Serilog;

namespace Ewla.App.Services;

public class SnipOrchestrator
{
    private readonly IOcrEngine _ocrEngine;
    private readonly IClassifier _classifier;
    private readonly IActionRouter _router;

    public SnipOrchestrator(IOcrEngine ocrEngine, IClassifier classifier, IActionRouter router)
    {
        _ocrEngine = ocrEngine;
        _classifier = classifier;
        _router = router;
    }

    public async void StartSnipAsync()
    {
        try
        {
            Log.Information("Snip mode started");
            // Task 12 will implement overlay + capture
            // Task 13 will implement popup display
            // For now, this is a stub
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during snip pipeline");
        }
    }
}
```

**Step 4: Add WinForms reference for NotifyIcon**

In `src/Ewla.App/Ewla.App.csproj`, add `<UseWindowsForms>true</UseWindowsForms>`.

**Step 5: Verify build (Windows only)**

```bash
dotnet build src/Ewla.App -c Release
```

**Step 6: Commit**

```bash
git add src/Ewla.App/
git commit -m "feat(app): tray host with hotkey registration, logging, and DI wiring"
```

---

## Task 12: App — Snip Overlay Window

**Files:**
- Create: `src/Ewla.App/Views/SnipOverlay.xaml`
- Create: `src/Ewla.App/Views/SnipOverlay.xaml.cs`
- Modify: `src/Ewla.App/Services/SnipOrchestrator.cs`

**Step 1: Create SnipOverlay XAML**

`src/Ewla.App/Views/SnipOverlay.xaml`:
```xml
<Window x:Class="Ewla.App.Views.SnipOverlay"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        Cursor="Cross"
        KeyDown="Window_KeyDown"
        MouseDown="Window_MouseDown"
        MouseMove="Window_MouseMove"
        MouseUp="Window_MouseUp">
    <Canvas x:Name="OverlayCanvas">
        <!-- Semi-transparent background to indicate snip mode -->
        <Canvas.Background>
            <SolidColorBrush Color="Black" Opacity="0.15"/>
        </Canvas.Background>
        <Rectangle x:Name="SelectionRect"
                   Stroke="#2196F3"
                   StrokeThickness="2"
                   Fill="#222196F3"
                   Visibility="Collapsed"/>
    </Canvas>
</Window>
```

**Step 2: Implement SnipOverlay code-behind**

`src/Ewla.App/Views/SnipOverlay.xaml.cs`:
```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ewla.App.Views;

public partial class SnipOverlay : Window
{
    private Point _startPoint;
    private bool _isDragging;

    public Rect SelectedRegion { get; private set; }
    public bool WasCancelled { get; private set; } = true;

    public SnipOverlay()
    {
        InitializeComponent();

        // Cover primary monitor
        var screen = SystemParameters.WorkArea;
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            WasCancelled = true;
            Close();
        }
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        _isDragging = true;
        _startPoint = e.GetPosition(OverlayCanvas);
        SelectionRect.Visibility = Visibility.Visible;
        Canvas.SetLeft(SelectionRect, _startPoint.X);
        Canvas.SetTop(SelectionRect, _startPoint.Y);
        SelectionRect.Width = 0;
        SelectionRect.Height = 0;
        Mouse.Capture(OverlayCanvas);
    }

    private void Window_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;

        var currentPoint = e.GetPosition(OverlayCanvas);
        var x = Math.Min(_startPoint.X, currentPoint.X);
        var y = Math.Min(_startPoint.Y, currentPoint.Y);
        var width = Math.Abs(currentPoint.X - _startPoint.X);
        var height = Math.Abs(currentPoint.Y - _startPoint.Y);

        Canvas.SetLeft(SelectionRect, x);
        Canvas.SetTop(SelectionRect, y);
        SelectionRect.Width = width;
        SelectionRect.Height = height;
    }

    private void Window_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;

        _isDragging = false;
        Mouse.Capture(null);

        var currentPoint = e.GetPosition(OverlayCanvas);
        var x = Math.Min(_startPoint.X, currentPoint.X);
        var y = Math.Min(_startPoint.Y, currentPoint.Y);
        var width = Math.Abs(currentPoint.X - _startPoint.X);
        var height = Math.Abs(currentPoint.Y - _startPoint.Y);

        if (width > 5 && height > 5) // Minimum selection size
        {
            SelectedRegion = new Rect(x, y, width, height);
            WasCancelled = false;
        }

        Close();
    }
}
```

**Step 3: Wire overlay into SnipOrchestrator**

Update `src/Ewla.App/Services/SnipOrchestrator.cs` — replace the stub body of `StartSnipAsync`:

```csharp
public async void StartSnipAsync()
{
    try
    {
        Log.Information("Snip mode started");
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // 1. Show overlay and get selection
        var overlay = new Views.SnipOverlay();
        overlay.ShowDialog();

        if (overlay.WasCancelled || overlay.SelectedRegion.Width < 5)
        {
            Log.Information("Snip cancelled");
            return;
        }

        var region = overlay.SelectedRegion;
        Log.Debug("Region selected: {Region}", region);

        // 2. Capture screen region
        // Convert WPF DIPs to physical pixels for screen capture
        var source = PresentationSource.FromVisual(System.Windows.Application.Current.MainWindow
            ?? new System.Windows.Window());
        var dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        var dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

        var pngBytes = ScreenCapture.CaptureRegion(
            (int)(region.X * dpiX),
            (int)(region.Y * dpiY),
            (int)(region.Width * dpiX),
            (int)(region.Height * dpiY));

        // 3. OCR
        var ocrStart = sw.Elapsed;
        var ocrResult = await _ocrEngine.RecognizeAsync(pngBytes);
        Log.Information("OCR completed in {Duration}ms, confidence={Confidence}",
            (sw.Elapsed - ocrStart).TotalMilliseconds, ocrResult.Confidence);

        if (string.IsNullOrWhiteSpace(ocrResult.Text))
        {
            Log.Information("OCR produced empty text");
            return;
        }

        // 4. Classify
        var classifyStart = sw.Elapsed;
        var classification = _classifier.Classify(ocrResult.Text);
        Log.Information("Classified as {Kind} with confidence={Confidence} in {Duration}ms",
            classification.Kind, classification.Confidence,
            (sw.Elapsed - classifyStart).TotalMilliseconds);

        // 5. Route + generate response
        var provider = _router.Route(classification);
        var response = await provider.GenerateResponseAsync(classification, ocrResult);

        Log.Information("Total pipeline: {Duration}ms", sw.ElapsedMilliseconds);

        // 6. Show popup (Task 13)
        var cursorPos = System.Windows.Forms.Cursor.Position;
        var popup = new Views.ResultPopup(response, ocrResult.Text);
        popup.ShowNearCursor(cursorPos.X, cursorPos.Y);
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Error during snip pipeline");
    }
}
```

Add the necessary using at top:
```csharp
using System.Windows.Media;
using Ewla.Platform.Windows;
using Ewla.App.Views;
```

**Step 4: Verify build (Windows only)**

```bash
dotnet build src/Ewla.App -c Release
```

**Step 5: Commit**

```bash
git add src/Ewla.App/
git commit -m "feat(app): snip overlay with drag-to-select, ESC cancel, wired into orchestrator"
```

---

## Task 13: App — Result Popup

**Files:**
- Create: `src/Ewla.App/Views/ResultPopup.xaml`
- Create: `src/Ewla.App/Views/ResultPopup.xaml.cs`

**Step 1: Create ResultPopup XAML**

`src/Ewla.App/Views/ResultPopup.xaml`:
```xml
<Window x:Class="Ewla.App.Views.ResultPopup"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        SizeToContent="Height"
        Width="380"
        KeyDown="Window_KeyDown"
        Deactivated="Window_Deactivated">
    <Border CornerRadius="8"
            Background="#FF2D2D30"
            BorderBrush="#FF3E3E42"
            BorderThickness="1"
            Padding="0"
            Margin="8"
            Effect="{StaticResource PopupShadow}">
        <StackPanel>
            <!-- Title -->
            <Border Background="#FF3E3E42" CornerRadius="8,8,0,0" Padding="12,8">
                <TextBlock x:Name="TitleText"
                           Foreground="#FFDCDCDC"
                           FontWeight="SemiBold"
                           FontSize="13"
                           TextWrapping="Wrap"/>
            </Border>

            <!-- Body -->
            <TextBlock x:Name="BodyText"
                       Foreground="#FFB0B0B0"
                       FontSize="12.5"
                       Padding="12,10"
                       TextWrapping="Wrap"
                       LineHeight="18"/>

            <!-- Expandable detail -->
            <Expander x:Name="DetailExpander"
                      Header="Why this happened"
                      Foreground="#FF9CDCFE"
                      FontSize="12"
                      Padding="12,0,12,8"
                      Visibility="Collapsed"
                      IsExpanded="False">
                <TextBlock x:Name="DetailText"
                           Foreground="#FF808080"
                           FontSize="12"
                           Padding="0,6,0,0"
                           TextWrapping="Wrap"
                           LineHeight="16"/>
            </Expander>

            <!-- Action buttons -->
            <Border BorderBrush="#FF3E3E42" BorderThickness="0,1,0,0" Padding="8,6">
                <StackPanel x:Name="ButtonPanel" Orientation="Horizontal" HorizontalAlignment="Right">
                    <!-- Buttons added in code-behind -->
                </StackPanel>
            </Border>
        </StackPanel>
    </Border>
    <Window.Resources>
        <DropShadowEffect x:Key="PopupShadow" BlurRadius="12" ShadowDepth="3" Opacity="0.5" Color="Black"/>
        <Style x:Key="ActionBtn" TargetType="Button">
            <Setter Property="Background" Value="#FF3E3E42"/>
            <Setter Property="Foreground" Value="#FFDCDCDC"/>
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="Padding" Value="12,5"/>
            <Setter Property="Margin" Value="3,0"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="FontSize" Value="12"/>
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border Background="{TemplateBinding Background}"
                                CornerRadius="4"
                                Padding="{TemplateBinding Padding}">
                            <ContentPresenter HorizontalAlignment="Center"/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True">
                                <Setter Property="Background" Value="#FF505054"/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Window.Resources>
</Window>
```

**Step 2: Implement ResultPopup code-behind**

`src/Ewla.App/Views/ResultPopup.xaml.cs`:
```csharp
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ewla.Core.Providers;

namespace Ewla.App.Views;

public partial class ResultPopup : Window
{
    private readonly ResponseModel _response;
    private readonly string _originalText;

    public ResultPopup(ResponseModel response, string originalText)
    {
        InitializeComponent();
        _response = response;
        _originalText = originalText;

        TitleText.Text = response.Title;
        BodyText.Text = response.Body;

        foreach (var action in response.Actions)
        {
            switch (action.Kind)
            {
                case ActionKind.ExpandDetail:
                    DetailExpander.Visibility = Visibility.Visible;
                    DetailText.Text = action.Payload;
                    break;

                case ActionKind.Copy:
                    var copyBtn = new Button
                    {
                        Content = action.Label,
                        Style = (Style)FindResource("ActionBtn"),
                        Tag = action.Payload ?? response.Body,
                    };
                    copyBtn.Click += CopyButton_Click;
                    ButtonPanel.Children.Add(copyBtn);
                    break;

                case ActionKind.OpenUrl:
                    var searchBtn = new Button
                    {
                        Content = action.Label,
                        Style = (Style)FindResource("ActionBtn"),
                        Tag = action.Payload,
                    };
                    searchBtn.Click += SearchButton_Click;
                    ButtonPanel.Children.Add(searchBtn);
                    break;
            }
        }

        // Always add Dismiss button
        var dismissBtn = new Button
        {
            Content = "Dismiss",
            Style = (Style)FindResource("ActionBtn"),
        };
        dismissBtn.Click += (_, _) => Close();
        ButtonPanel.Children.Add(dismissBtn);
    }

    public void ShowNearCursor(double screenX, double screenY)
    {
        // Position near cursor, flip if near screen edge
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        Left = screenX + Width + 20 > screenWidth
            ? screenX - Width - 10
            : screenX + 10;

        Top = screenY + 300 > screenHeight // Estimate popup height
            ? screenY - 300
            : screenY + 10;

        Show();
        Activate();
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string text)
            Clipboard.SetText(text);
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            Close();
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        // Optional: close on focus loss. Uncomment if desired:
        // Close();
    }
}
```

**Step 3: Verify build (Windows only)**

```bash
dotnet build src/Ewla.App -c Release
```

**Step 4: Commit**

```bash
git add src/Ewla.App/Views/
git commit -m "feat(app): result popup with copy, search, expand-detail, and dismiss"
```

---

## Task 14: CI — GitHub Actions Workflow

**Files:**
- Create: `.github/workflows/ci.yml`

**Step 1: Create CI workflow**

`.github/workflows/ci.yml`:
```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  build:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET 8
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Restore
        run: dotnet restore EWLA.sln

      - name: Check formatting
        run: dotnet format EWLA.sln --verify-no-changes

      - name: Build
        run: dotnet build EWLA.sln -c Release --no-restore

      - name: Test
        run: dotnet test EWLA.sln -c Release --no-build --verbosity normal
```

**Step 2: Commit**

```bash
git add .github/
git commit -m "ci: GitHub Actions workflow for build, format, and test on Windows"
```

---

## Task 15: Spine Files — PLAN.md, TODO.md, CLAUDE.md, AGENTS.md

**Files:**
- Create: `docs/plan/PLAN.md`
- Create: `TODO.md`
- Create: `CLAUDE.md`
- Create: `AGENTS.md`

**Step 1: Create all four spine files with stamp headers**

`docs/plan/PLAN.md`:
```markdown
# EWLA — Milestone 0 Plan

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Initial creation
> Next action: Complete Milestone 0 implementation

## Milestone 0: Snip → OCR → Classify → Popup

**Target:** "Aha loop" on Windows — hotkey + drag + instant explanation popup.

### Acceptance Criteria
- [ ] Tray app starts, registers Ctrl+Shift+X global hotkey
- [ ] Hotkey opens transparent overlay on primary monitor
- [ ] Drag rectangle selects region, captures screenshot
- [ ] OCR extracts text from capture (Windows.Media.Ocr)
- [ ] Classifier identifies Error vs Search with MSVC patterns
- [ ] ErrorWhisperer explains top 5 MSVC codes
- [ ] SmartSearch rewrites query for fallback
- [ ] Popup appears near cursor with Copy/Search/Dismiss/Why
- [ ] ESC dismisses overlay and popup
- [ ] All tests pass, CI green

### Definition of Evidence

```bash
dotnet format --verify-no-changes
dotnet build -c Release
dotnet test -c Release
```

### Manual Smoke Tests
- Run app → tray icon appears
- Ctrl+Shift+X → overlay opens
- Select region with MSVC error → popup with explanation
- Copy works → clipboard has explanation
- Search → browser opens with query
- ESC → overlay/popup closes
- Ctrl+Shift+X on plain text → Smart Search popup

### Risks
- Windows OCR API may not be available on all Windows versions (mitigate: check at startup, show clear error)
- DPI scaling on overlay coordinates (mitigate: primary-monitor-only for M0)
```

`TODO.md`:
```markdown
# EWLA — TODO

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Initial creation
> Next action: Scaffold solution and projects

## Next Action
- Scaffold solution structure (Task 1 of implementation plan)

## Milestone 0
- [ ] Repo scaffolding (solution, projects, build)
- [ ] Core interfaces and models
- [ ] Classifier (TDD)
- [ ] ErrorWhisperer provider (TDD)
- [ ] SmartSearch provider (TDD)
- [ ] Action router (TDD)
- [ ] Config system (TDD)
- [ ] Platform: global hotkey
- [ ] Platform: screen capture
- [ ] Platform: Windows OCR
- [ ] App: tray host + lifecycle
- [ ] App: snip overlay
- [ ] App: result popup
- [ ] CI workflow
- [ ] Smoke test + evidence
```

`CLAUDE.md`:
```markdown
# EWLA — Claude Status

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Initial creation — design approved, implementation plan written
> Next action: Begin Task 1 — repo scaffolding

## Current State
- Design document approved: `docs/plans/2026-02-23-ewla-milestone0-design.md`
- Implementation plan written: `docs/plans/2026-02-23-ewla-milestone0-plan.md`
- Repo initialized with git, no code yet

## Decisions
- Project name: EWLA
- Hotkey: Ctrl+Shift+X
- Overlay: primary monitor only for M0
- Approach: vertical slice (full pipeline, simplest versions first)

## Blockers
- None currently

## Key Commands
```bash
dotnet build EWLA.sln -c Release
dotnet test EWLA.sln -c Release
dotnet format EWLA.sln --verify-no-changes
```
```

`AGENTS.md`:
```markdown
# EWLA — Agent Handoff

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Initial creation
> Next action: Begin Task 1 of implementation plan

## Resume Steps
1. Read `CLAUDE.md` for current state and blockers
2. Read `docs/plan/PLAN.md` for milestone acceptance criteria
3. Read `TODO.md` for next action
4. Read `docs/plans/2026-02-23-ewla-milestone0-plan.md` for implementation details

## Invariants
- Ewla.Core has ZERO Windows/UI dependencies
- OCR interface accepts byte[] PNG, not WPF types
- All classifier + provider logic is TDD with xUnit + FluentAssertions
- Config defaults are safe: local-only, no history, no AI
- Never log raw OCR text at INFO or above

## Key Commands
```bash
dotnet build EWLA.sln -c Release
dotnet test EWLA.sln -c Release
dotnet format EWLA.sln --verify-no-changes
```

## Handoff Checklist
- [ ] All four spine files updated with stamps
- [ ] Build is green (or failures documented in PLAN.md + CLAUDE.md)
- [ ] Files touched and remaining work recorded
```

**Step 2: Commit**

```bash
mkdir -p docs/plan
git add docs/plan/PLAN.md TODO.md CLAUDE.md AGENTS.md
git commit -m "docs: add spine files (PLAN, TODO, CLAUDE, AGENTS)"
```

---

## Task 16: Final — Run All Tests, Verify Green, Update Spine Files

**Step 1: Run full verification**

```bash
dotnet format EWLA.sln --verify-no-changes
dotnet build EWLA.sln -c Release
dotnet test EWLA.sln -c Release
```

Expected: All pass (on Windows). On Linux: Core + Providers + Tests pass; WPF projects skip/fail as expected.

**Step 2: Update all spine files with final stamps**

Update `Last updated`, `What changed`, `Next action` in all four files.

**Step 3: Final commit**

```bash
git add -A
git commit -m "milestone 0: all tests green, spine files updated"
```

---

## Summary

| Task | Component | Approach | Estimated Steps |
|------|-----------|----------|----------------|
| 1 | Scaffolding | dotnet CLI | 10 |
| 2 | Core interfaces | Create files | 5 |
| 3 | Classifier | TDD | 6 |
| 4 | ErrorWhisperer | TDD | 6 |
| 5 | SmartSearch | TDD | 5 |
| 6 | Action Router | TDD | 5 |
| 7 | Config | TDD | 5 |
| 8 | Hotkey | Implement | 3 |
| 9 | Screen Capture | Implement | 3 |
| 10 | Windows OCR | Implement | 3 |
| 11 | Tray Host | Implement | 6 |
| 12 | Snip Overlay | Implement | 5 |
| 13 | Result Popup | Implement | 4 |
| 14 | CI | Create | 2 |
| 15 | Spine Files | Create | 2 |
| 16 | Final verify | Run + update | 3 |
