# EWLA — Milestone 0 Design

> Last updated: 2026-02-23
> By: Claude Code Opus
> Status: Approved

## Overview

EWLA is a Windows desktop utility providing a screen-level intelligence layer:
**Global hotkey → draw rectangle → screenshot → OCR → classify text → route to action → popup near cursor.**

Milestone 0 delivers the "aha loop": snip → OCR → classify (Error/Search) → popup.

## Decisions Made

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Project name | EWLA | User preference |
| Default hotkey | Ctrl+Shift+X | Uncommon, avoids conflicts |
| Overlay scope (M0) | Primary monitor only | De-risks WPF overlay; extend multi-monitor later |
| Implementation approach | Vertical slice | Full pipeline end-to-end, simplest versions first |
| Stack | C# 12 / .NET 8 / WPF | Best Windows integration |
| OCR | Windows.Media.Ocr | Local, fast, no bundling |
| Testing | xUnit + FluentAssertions | Standard .NET |
| Logging | Serilog (structured JSON) | Rolling file in %APPDATA%/EWLA/logs/ |

## Solution Structure

```
EWLA/
├── EWLA.sln
├── global.json
├── .editorconfig
├── .github/workflows/ci.yml
├── docs/plan/PLAN.md
├── TODO.md, CLAUDE.md, AGENTS.md
├── src/
│   ├── Ewla.App/           # WPF exe: tray host, popup, overlay
│   ├── Ewla.Core/          # Class library: OCR interfaces, classifier, router, providers, config
│   ├── Ewla.Platform.Windows/  # Windows-specific: hotkey, screen capture, Windows OCR
│   └── Ewla.Providers/     # ErrorWhisperer + SmartSearch implementations
└── tests/
    └── Ewla.Tests/          # xUnit tests for classifier + providers
```

**Separation principle**: Ewla.Core has zero Windows UI dependencies. Testable headlessly.

## Data Flow

```
[Hotkey] → SnipOrchestrator.StartSnipAsync()
  → Show SnipOverlay (primary monitor, topmost, transparent)
  → User drags rectangle → mouse-up
  → ScreenCapture.CaptureRegionAsync(rect) → Bitmap → PNG bytes
  → IOcrEngine.RecognizeAsync(pngBytes) → OcrResult
  → IClassifier.Classify(text) → Classification
  → IActionRouter.Route(classification) → IActionProvider
  → provider.GenerateResponseAsync(classification, ocrResult) → ResponseModel
  → Show ResultPopup near cursor
```

## Key Interfaces (Ewla.Core)

```csharp
// OCR
public interface IOcrEngine {
    Task<OcrResult> RecognizeAsync(byte[] pngBytes);
}
public record OcrResult(string Text, IReadOnlyList<OcrLine> Lines, float Confidence, string Engine);
public record OcrLine(string Text, int LineNumber);

// Classification
public enum TextKind { Error, Search }
public record Classification(TextKind Kind, float Confidence, IReadOnlyList<string> Signals, Dictionary<string, string> Metadata);
public interface IClassifier {
    Classification Classify(string text);
}

// Routing & Providers
public interface IActionRouter {
    IActionProvider Route(Classification classification);
}
public interface IActionProvider {
    Task<ResponseModel> GenerateResponseAsync(Classification classification, OcrResult ocrResult);
}
public record ResponseModel(string Title, string Body, IReadOnlyList<ActionButton> Actions);
public record ActionButton(string Label, ActionKind Kind, string? Payload);
public enum ActionKind { Copy, OpenUrl, ExpandDetail }
```

## Classifier Rules (Milestone 0)

Ordered pattern matching. Cumulative confidence >= 0.6 → Error; otherwise → Search.

| Pattern | Signal | Confidence Boost |
|---------|--------|-----------------|
| `error C\d{4}:` | msvc-error-code | +0.5 |
| `fatal error C\d{4}:` | msvc-fatal | +0.6 |
| `warning C\d{4}:` | msvc-warning | +0.3 |
| `LINK : fatal error LNK\d{4}:` | msvc-linker | +0.6 |
| `at .+\(\d+\)` or `at .+:\d+` | stack-frame | +0.15 each (max 3) |
| `Exception:` or `Error:` at line start | generic-error | +0.3 |
| `Traceback \(most recent call last\)` | python-traceback | +0.5 |

## ErrorWhisperer Provider (Milestone 0)

Top 5 MSVC error codes with canned explanations:
- **C2065**: undeclared identifier — scope, typos, missing #include
- **C2061**: syntax error — missing semicolon, bad template
- **C1083**: cannot open include file — include paths, missing headers
- **LNK2019**: unresolved external symbol — missing lib, declaration vs definition
- **LNK1120**: unresolved externals count — links to LNK2019

Unrecognized codes: generic "compiler/linker error" + Copy + Search.

## SmartSearch Provider

- Collapse whitespace/newlines to single space
- Remove OCR artifacts (stray `|`, `~`, leading `>`)
- Truncate to ~200 chars
- Prepend context hint if signals present (e.g., "MSVC")

## UI Design

### Snip Overlay
- Transparent, topmost WPF Window covering primary monitor
- Crosshair cursor, blue semi-transparent drag rectangle
- Mouse-up captures region, closes overlay
- ESC cancels

### Result Popup (~350px wide, near cursor)
```
┌─────────────────────────────────────┐
│ ⚠ MSVC Error C2065                  │
├─────────────────────────────────────┤
│ 'foo': undeclared identifier        │
│                                     │
│ This usually means the variable     │
│ 'foo' hasn't been declared...       │
│                                     │
│ ▸ Why this happened                 │
├─────────────────────────────────────┤
│  [Copy]  [Search]  [Dismiss]        │
└─────────────────────────────────────┘
```

### Tray Icon
- Right-click: "Snip (Ctrl+Shift+X)" | "Settings..." (stub) | "Exit"
- Double-click: trigger snip

## Config (`%APPDATA%/EWLA/config.json`)

```json
{
  "hotkey": "Ctrl+Shift+X",
  "ocrEngine": "WindowsOcr",
  "enableHistory": false,
  "enableAiProvider": false
}
```

## Error Handling

| Category | Example | Action |
|----------|---------|--------|
| PROGRAMMER_BUG | Null ref in pipeline | Log ERROR, generic popup |
| RECOVERABLE_CLIENT_ERROR | Hotkey conflict | Tray notification with guidance |
| RECOVERABLE_SYSTEM_ERROR | OCR unavailable | Error popup with suggestion |
| FATAL_ERROR | Tray host can't start | Log CRITICAL, MessageBox, exit |

## Logging

- Serilog → rolling JSON file in `%APPDATA%/EWLA/logs/`
- Never log raw OCR text at INFO+; only at DEBUG behind flag
- Log pipeline timing: OCR duration, classify duration, total snip-to-popup

## CI

```yaml
on: [push, pull_request]
runs-on: windows-latest
steps: restore → format verify → build Release → test Release
```

## Testing (Milestone 0)

- Classifier: parameterized xUnit tests with known MSVC error strings
- ErrorWhisperer: known codes → assert expected explanation
- SmartSearch: query rewriting edge cases
- No UI automation in M0

## Privacy Defaults

- Local-only; no network calls by default
- Optional AI provider OFF by default, explicit opt-in
- No history by default
- OCR text treated as sensitive; not logged above DEBUG
