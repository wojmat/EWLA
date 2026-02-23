# EWLA — Agent Handoff

> Last updated: 2026-02-22
> By: Codex (GPT-5)
> What changed: Tasks 5-16 completed; all cross-platform verification commands green.
> Next action: Windows runtime smoke validation and CI confirmation.

## Resume Steps (do these in order)

1. Read this file
2. Read `CLAUDE.md` for current state and known caveats
3. Read `docs/plan/PLAN.md` for milestone criteria/status
4. Read `TODO.md` for remaining non-code validation steps
5. Set .NET path: `export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"`
6. Verify Linux-safe baseline:
   - `dotnet build src/Ewla.Core -c Release`
   - `dotnet build src/Ewla.Providers -c Release`
   - `dotnet build tests/Ewla.Tests -c Release`
   - `dotnet test tests/Ewla.Tests -c Release --nologo -v minimal`
7. On Windows machine/runner, run:
   - `dotnet build EWLA.sln -c Release`
   - manual smoke tests from `docs/plan/PLAN.md`

## Invariants (never violate these)

- `Ewla.Core` has ZERO Windows/UI dependencies (`net8.0`)
- OCR interface accepts `byte[] pngBytes`, not WPF types
- Classification record is `TextClassification` (not `Classification`)
- Classifier/provider behavior changes use TDD (tests fail first, then pass)
- Config defaults remain safe: local-only, no history, no AI
- Never log raw OCR text at INFO or above
- ErrorThreshold for classifier = `0.6f`

## What Is Implemented

- Core: routing (`DefaultActionRouter`) + config (`AppConfig`, `ConfigService`)
- Providers: SmartSearch + existing ErrorWhisperer
- Platform.Windows: hotkey, capture, OCR adapters
- App: tray host, snip overlay, result popup, orchestrator pipeline
- CI: `.github/workflows/ci.yml`

## Verification Snapshot

```text
dotnet build src/Ewla.Core -c Release      -> success
dotnet build src/Ewla.Providers -c Release -> success
dotnet build tests/Ewla.Tests -c Release   -> success
dotnet test tests/Ewla.Tests -c Release    -> Passed 35/35
```

## Remaining Checklist

- [x] Implementation tasks 1-16 complete
- [x] Cross-platform build/test verification complete
- [ ] Windows runtime smoke tests completed
- [ ] CI run observed green on GitHub
