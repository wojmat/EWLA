# EWLA — Claude/Codex Status

> Last updated: 2026-02-22
> By: Codex (GPT-5)
> What changed: Tasks 5-16 implemented (SmartSearch, router, config, platform code, app UI, CI, docs).
> Next action: Windows runtime validation + CI confirmation.

## Current State

**Build (Linux cross-platform projects):** GREEN  
**Progress:** 16 of 16 tasks complete  
**Latest test result:**

```text
Passed!  - Failed:     0, Passed:    35, Skipped:     0, Total:    35
```

## Implemented Since Handoff

- `src/Ewla.Providers/SmartSearch/SmartSearchProvider.cs`
- `src/Ewla.Core/Routing/DefaultActionRouter.cs`
- `src/Ewla.Core/Config/AppConfig.cs`
- `src/Ewla.Core/Config/ConfigService.cs`
- `src/Ewla.Platform.Windows/HotkeyService.cs`
- `src/Ewla.Platform.Windows/ScreenCapture.cs`
- `src/Ewla.Platform.Windows/WindowsOcrEngine.cs`
- `src/Ewla.App/App.xaml`
- `src/Ewla.App/App.xaml.cs`
- `src/Ewla.App/Services/SnipOrchestrator.cs`
- `src/Ewla.App/Views/SnipOverlay.xaml`
- `src/Ewla.App/Views/SnipOverlay.xaml.cs`
- `src/Ewla.App/Views/ResultPopup.xaml`
- `src/Ewla.App/Views/ResultPopup.xaml.cs`
- `.github/workflows/ci.yml`
- TDD coverage additions in `tests/Ewla.Tests/Providers/SmartSearchProviderTests.cs`, `tests/Ewla.Tests/Routing/DefaultActionRouterTests.cs`, `tests/Ewla.Tests/Config/ConfigServiceTests.cs`

## Verification Performed

```bash
export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"
dotnet build src/Ewla.Core -c Release
dotnet build src/Ewla.Providers -c Release
dotnet build tests/Ewla.Tests -c Release
dotnet test tests/Ewla.Tests -c Release --nologo -v minimal
```

All commands succeeded.

## Environment Notes

- .NET SDK 8.0.418 at `$HOME/.dotnet`
- `dotnet test` in this environment requires running outside sandbox due local IPC socket restrictions
- WPF projects (`Ewla.App`, `Ewla.Platform.Windows`) are authored but not Linux-build-verified (expected)

## Key Deviations & Invariants

- `TextClassification` name is preserved everywhere (no `Classification` type reintroduced)
- `Ewla.Core` remains `net8.0` with no Windows/UI dependencies
- OCR interface remains `RecognizeAsync(byte[] pngBytes)`
- Classifier error threshold remains `0.6f`
- No raw OCR text is logged at INFO+ in new pipeline logging
