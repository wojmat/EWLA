# EWLA — Milestone 0 Plan

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Tasks 1-4 complete (scaffolding, core interfaces, classifier, ErrorWhisperer). Preparing Codex handoff.
> Next action: Task 5 — SmartSearch provider (TDD)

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
| 5 | SmartSearch provider — TDD | TODO |
| 6 | Action Router — TDD | TODO |
| 7 | Config system — TDD | TODO |
| 8 | Platform: global hotkey service | TODO |
| 9 | Platform: screen capture | TODO |
| 10 | Platform: Windows OCR engine | TODO |
| 11 | App: tray host + lifecycle | TODO |
| 12 | App: snip overlay window | TODO |
| 13 | App: result popup | TODO |
| 14 | CI: GitHub Actions workflow | TODO |
| 15 | Spine files (final update) | TODO |
| 16 | Final verify + evidence | TODO |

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
export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"
dotnet format --verify-no-changes
dotnet build -c Release       # Core + Providers + Tests on Linux; full on Windows
dotnet test -c Release
```

### Manual Smoke Tests (Windows only)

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
- WPF projects (App, Platform.Windows) target net8.0-windows and won't build on Linux/WSL — this is expected; CI runs on `windows-latest`

### Key Deviation from Plan

- `Classification` record renamed to `TextClassification` to avoid namespace/type collision (CA1724)
- Classifier confidence values adjusted from plan: msvc-error-code 0.6 (was 0.5), python-traceback 0.6 (was 0.5), stack-frame 0.3 (was 0.15), added dotnet-exception rule at 0.6
