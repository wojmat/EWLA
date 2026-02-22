# EWLA — Claude/Codex Status

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Completed Tasks 1-4. Preparing handoff to Codex.
> Next action: Task 5 — SmartSearch provider (TDD)

## Current State

**Build:** GREEN (22 tests pass, 0 warnings, 0 errors)
**Progress:** 4 of 16 tasks complete

```
Passed! - Failed: 0, Passed: 22, Skipped: 0, Total: 22
```

### What exists

```
src/Ewla.Core/
  Classification/  — TextKind, TextClassification, IClassifier, ClassifierRule, RuleBasedClassifier
  Ocr/             — IOcrEngine, OcrResult, OcrLine
  Providers/       — IActionProvider, ResponseModel, ActionButton, ActionKind
  Routing/         — IActionRouter

src/Ewla.Providers/
  ErrorWhisperer/  — ErrorExplanation, ErrorDatabase, ErrorWhispererProvider

tests/Ewla.Tests/
  Classification/  — RuleBasedClassifierTests (14 tests)
  Providers/       — ErrorWhispererProviderTests (10 tests)
```

### What doesn't exist yet

- `src/Ewla.Providers/SmartSearch/` — Task 5
- `src/Ewla.Core/Routing/DefaultActionRouter.cs` — Task 6
- `src/Ewla.Core/Config/` — Task 7
- `src/Ewla.Platform.Windows/*.cs` — Tasks 8-10 (csproj exists, no source files)
- `src/Ewla.App/*.cs` and `*.xaml` — Tasks 11-13 (csproj exists, no source files)
- `.github/workflows/ci.yml` — Task 14

## Key Decisions & Deviations

1. **TextClassification** (not `Classification`) — renamed to avoid namespace/type collision (CA1724)
2. **Confidence values adjusted** from original plan:
   - `msvc-error-code`: 0.6 (plan said 0.5)
   - `python-traceback`: 0.6 (plan said 0.5)
   - `stack-frame`: 0.3 per match (plan said 0.15)
   - Added `dotnet-exception` rule at 0.6 (not in original plan)
3. **EnableWindowsTargeting** added to Windows csproj files for Linux restore compatibility

## Blockers

None currently.

## Environment

- .NET SDK 8.0.418 installed at `$HOME/.dotnet`
- Must set PATH before dotnet commands: `export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"`
- WPF projects (Ewla.App, Ewla.Platform.Windows) target `net8.0-windows` — will NOT build on Linux/WSL
- Cross-platform projects (Core, Providers, Tests) build and test fine on Linux

## Verification Commands

```bash
export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"
dotnet build src/Ewla.Core -c Release
dotnet build src/Ewla.Providers -c Release
dotnet build tests/Ewla.Tests -c Release
dotnet test tests/Ewla.Tests -c Release --nologo -v minimal
```
