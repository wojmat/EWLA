# EWLA — Agent Handoff

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Tasks 1-4 complete. Handoff to Codex.
> Next action: Task 5 — SmartSearch provider (TDD)

## Resume Steps (do these in order)

1. Read this file (you're doing it)
2. Read `CLAUDE.md` for current state, environment setup, and blockers
3. Read `docs/plan/PLAN.md` for milestone progress and acceptance criteria
4. Read `TODO.md` for the next action
5. Read `docs/plans/2026-02-23-ewla-milestone0-plan.md` for **full task details with complete code**
6. Set up .NET: `export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"`
7. Verify green: `dotnet test tests/Ewla.Tests -c Release --nologo -v minimal` (expect 22 pass)
8. Continue with Task 5

## Implementation Plan Location

**`docs/plans/2026-02-23-ewla-milestone0-plan.md`** — contains all 16 tasks with:
- Exact file paths to create
- Complete code for each file
- Exact test commands with expected output
- Commit messages

**Follow the plan task-by-task.** Each task is self-contained.

## Invariants (never violate these)

- `Ewla.Core` has ZERO Windows/UI dependencies (net8.0, not net8.0-windows)
- OCR interface accepts `byte[] pngBytes`, not WPF types
- Classification record is named `TextClassification` (NOT `Classification`)
- All classifier + provider logic uses TDD: write tests first, verify fail, implement, verify pass
- Config defaults are safe: local-only, no history, no AI
- Never log raw OCR text at INFO or above
- ErrorThreshold for classifier = 0.6f

## Project Structure

```
EWLA.sln
├── src/Ewla.Core/          (net8.0)        — interfaces, models, classifier, router, config
├── src/Ewla.Providers/     (net8.0)        — ErrorWhisperer, SmartSearch
├── src/Ewla.Platform.Windows/ (net8.0-windows) — hotkey, capture, OCR
├── src/Ewla.App/           (net8.0-windows) — WPF tray host, overlay, popup
└── tests/Ewla.Tests/       (net8.0)        — xUnit + FluentAssertions
```

## Key Commands

```bash
# Set PATH (required before every dotnet command in a new shell)
export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"

# Build cross-platform projects (works on Linux)
dotnet build src/Ewla.Core -c Release
dotnet build src/Ewla.Providers -c Release
dotnet build tests/Ewla.Tests -c Release

# Run tests
dotnet test tests/Ewla.Tests -c Release --nologo -v minimal

# Full build (Windows only — or CI)
dotnet build EWLA.sln -c Release
```

## Task Dependency Notes

- Tasks 5-7 (SmartSearch, Router, Config) depend on Core interfaces (Task 2) — DONE
- Tasks 8-10 (Hotkey, Capture, OCR) depend on Core interfaces — DONE
- Tasks 11-13 (Tray, Overlay, Popup) depend on everything above
- Task 14 (CI) is independent
- Task 6 (Router) references both ErrorWhisperer and SmartSearch providers — do Task 5 before Task 6

## Handoff Checklist

- [x] All four spine files updated with stamps
- [x] Build is green (22 tests, 0 failures)
- [x] Files touched and remaining work documented
- [x] Key deviations from plan documented (TextClassification rename, confidence adjustments)
- [x] Environment setup documented (.NET SDK path)
