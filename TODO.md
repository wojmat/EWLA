# EWLA — TODO

> Last updated: 2026-02-23
> By: Claude Code Opus
> What changed: Tasks 1-4 complete. Codex handoff.
> Next action: Task 5 — SmartSearch provider (TDD)

## Next Action

Implement Task 5 (SmartSearch provider) from `docs/plans/2026-02-23-ewla-milestone0-plan.md`.

## Remaining Tasks (in order)

- [ ] **Task 5:** SmartSearch provider — TDD (query rewriting, OCR cleanup, truncation)
- [ ] **Task 6:** Action Router — TDD (route Error→ErrorWhisperer, Search→SmartSearch)
- [ ] **Task 7:** Config system — TDD (AppConfig + ConfigService with JSON persistence)
- [ ] **Task 8:** Platform: global hotkey service (Win32 RegisterHotKey P/Invoke)
- [ ] **Task 9:** Platform: screen capture (Win32 BitBlt → PNG bytes)
- [ ] **Task 10:** Platform: Windows OCR engine (Windows.Media.Ocr adapter)
- [ ] **Task 11:** App: tray host + lifecycle (tray icon, DI wiring, hotkey setup)
- [ ] **Task 12:** App: snip overlay window (transparent topmost, drag-to-select, ESC)
- [ ] **Task 13:** App: result popup (title, body, expand-detail, Copy/Search/Dismiss)
- [ ] **Task 14:** CI: GitHub Actions workflow (windows-latest, restore/format/build/test)
- [ ] **Task 15:** Spine files — final update
- [ ] **Task 16:** Final verify + update spine files

## Completed

- [x] **Task 1:** Repo scaffolding (solution, 5 projects, NuGet, editorconfig)
- [x] **Task 2:** Core interfaces and models (10 files, 0 warnings)
- [x] **Task 3:** Classifier — TDD (14 tests, 7 rules including MSVC/generic/stack-trace)
- [x] **Task 4:** ErrorWhisperer — TDD (10 tests, 5 MSVC codes + generic fallback)

## Notes for Codex

- Tasks 5-7 are TDD — write tests first, then implement, verify all pass
- Tasks 8-10 are Windows-only platform code — won't build on Linux, write the .cs files
- Tasks 11-13 are WPF UI code — won't build on Linux, write .xaml + .xaml.cs files
- Full task details with complete code are in `docs/plans/2026-02-23-ewla-milestone0-plan.md`
- The record is `TextClassification` (NOT `Classification`) — namespace collision fix
