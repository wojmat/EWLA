# EWLA — TODO

> Last updated: 2026-02-22
> By: Codex (GPT-5)
> What changed: Tasks 5-16 completed and committed.
> Next action: Validate Windows runtime behavior and confirm CI run on GitHub.

## Next Action

Run Windows-specific verification:
- Build `EWLA.sln` on Windows
- Execute manual smoke tests for hotkey/overlay/OCR/popup
- Confirm `.github/workflows/ci.yml` passes on `windows-latest`

## Remaining Work

- [ ] Manual Windows smoke tests
- [ ] CI run confirmation (GitHub Actions)

## Completed

- [x] Task 1: Repo scaffolding (solution, 5 projects, NuGet, editorconfig)
- [x] Task 2: Core interfaces and models
- [x] Task 3: Classifier — TDD
- [x] Task 4: ErrorWhisperer — TDD
- [x] Task 5: SmartSearch provider — TDD
- [x] Task 6: Action Router — TDD
- [x] Task 7: Config system — TDD
- [x] Task 8: Platform: global hotkey service
- [x] Task 9: Platform: screen capture
- [x] Task 10: Platform: Windows OCR engine
- [x] Task 11: App: tray host + lifecycle
- [x] Task 12: App: snip overlay window
- [x] Task 13: App: result popup
- [x] Task 14: CI workflow
- [x] Task 15: Spine files update
- [x] Task 16: Final Linux verification

## Verification Snapshot

```text
Builds: Ewla.Core / Ewla.Providers / Ewla.Tests -> succeeded (0 warnings, 0 errors)
Tests: Ewla.Tests -> Passed: 35, Failed: 0
```
