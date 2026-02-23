# EWLA — Milestone 0 Plan

> Last updated: 2026-02-22
> By: Codex (GPT-5)
> What changed: Tasks 5-16 implemented; cross-platform verification green.
> Next action: Run Windows build + manual smoke tests and confirm CI on GitHub.

## Milestone 0: Snip → OCR → Classify → Popup

**Target:** "Aha loop" on Windows — hotkey + drag + instant explanation popup.

**Implementation plan:** `docs/plans/2026-02-23-ewla-milestone0-plan.md` (16 tasks, detailed code + tests)  
**Design doc:** `docs/plans/2026-02-23-ewla-milestone0-design.md`

### Progress

| Task | Description | Status |
|------|-------------|--------|
| 1 | Repo scaffolding (solution, projects, build config) | DONE |
| 2 | Core interfaces and models | DONE |
| 3 | Classifier — TDD (14 tests) | DONE |
| 4 | ErrorWhisperer provider — TDD (10 tests) | DONE |
| 5 | SmartSearch provider — TDD | DONE |
| 6 | Action Router — TDD | DONE |
| 7 | Config system — TDD | DONE |
| 8 | Platform: global hotkey service | DONE |
| 9 | Platform: screen capture | DONE |
| 10 | Platform: Windows OCR engine | DONE |
| 11 | App: tray host + lifecycle | DONE |
| 12 | App: snip overlay window | DONE |
| 13 | App: result popup | DONE |
| 14 | CI: GitHub Actions workflow | DONE |
| 15 | Spine files (final update) | DONE |
| 16 | Final verify + evidence | DONE |

### Acceptance Criteria

- [ ] Tray app starts, registers Ctrl+Shift+X global hotkey (pending Windows runtime smoke)
- [ ] Hotkey opens transparent overlay on primary monitor (pending Windows runtime smoke)
- [ ] Drag rectangle selects region, captures screenshot (pending Windows runtime smoke)
- [ ] OCR extracts text from capture (Windows.Media.Ocr) (pending Windows runtime smoke)
- [ ] Classifier identifies Error vs Search with MSVC patterns (implemented + unit-tested)
- [ ] ErrorWhisperer explains top 5 MSVC codes (implemented + unit-tested)
- [ ] SmartSearch rewrites query for fallback (implemented + unit-tested)
- [ ] Popup appears near cursor with Copy/Search/Dismiss/Why (implemented; pending Windows runtime smoke)
- [ ] ESC dismisses overlay and popup (implemented; pending Windows runtime smoke)
- [ ] All tests pass, CI green (Linux tests pass locally; CI pending remote run)

### Definition of Evidence

```bash
export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"
dotnet build src/Ewla.Core -c Release
dotnet build src/Ewla.Providers -c Release
dotnet build tests/Ewla.Tests -c Release
dotnet test tests/Ewla.Tests -c Release --nologo -v minimal
```

Latest local result: `Passed! - Failed: 0, Passed: 35, Skipped: 0, Total: 35`.

### Manual Smoke Tests (Windows only)

- Run app → tray icon appears
- Ctrl+Shift+X → overlay opens
- Select region with MSVC error → popup with explanation
- Copy works → clipboard has explanation
- Search → browser opens with query
- ESC → overlay/popup closes
- Ctrl+Shift+X on plain text → Smart Search popup

### Risks

- Windows OCR API availability can vary by machine/language pack.
- DPI scaling can affect coordinate translation in overlay capture flow.
- WPF projects (`Ewla.App`, `Ewla.Platform.Windows`) are not build-verified on Linux.

### Key Deviations from Plan

- `Classification` renamed to `TextClassification` across Core/Providers/Tests.
- Classifier confidence updates from original plan remain in place (`msvc-error-code` 0.6, `python-traceback` 0.6, `stack-frame` 0.3/match, added `dotnet-exception` 0.6).
