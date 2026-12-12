<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Testing and performance

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 19. Testing strategy

**Automated tests** (Claude Code writes and runs these):

- **Core unit tests** cover the document model, compositing, resizing, commands and undo, selection, ramps, tool logic and the file format. This is where coverage is highest and tests are fastest.
- **Property-based tests** check invariants. The two most important: applying any random sequence of commands and then undoing all of them restores the original document exactly, and save → load round-trips random documents unchanged.
- **Snapshot tests** with Verify cover tool output on a small canvas (shapes, fills), flattened text, image→ASCII output and PNG export. Approved snapshots are committed. A changed snapshot is a reviewed change and is never accepted automatically.
- **Imaging tests** cover font metrics, monospace detection, glyph-density ordering and atlas correctness.
- **Headless UI tests** (Avalonia.Headless) cover only things that survive a UI redesign: canvas input producing document changes, action wiring and shortcuts, and dirty-state and save prompts. They make no pixel or layout assertions about placeholder UI. If a headless test turns out to be flaky, delete it and cover the case in the manual test doc instead.
- **CI** runs every test on Windows, macOS and Linux. Linux gets no manual testing, so CI is its only safety net.

**Manual tests** (the owner runs these): every roadmap step produces `docs/testing/step-<id>-<slug>.md`, based on `docs/testing/TEMPLATE.md`. When a milestone is done, its test docs move to `docs/testing/old/milestone_<id>/` (after releases begin, `old/version_<name>/`).

## 21. Performance targets

| Scenario | Target |
|---|---|
| Canvas up to 500 × 500 with 10 layers | Zoom, pan and brush strokes feel instant (aim for 60 fps on mid-range hardware) |
| Typing | No perceptible latency |
| Global fill or magic wand on 500 × 500 | Under 100 ms, or run in the background with feedback |
| Opening or saving a typical document | Under 1 s |
| Canvas larger than 500 × 500 | Allowed with a warning; must stay usable but may be slower |

Hot paths (cell storage, compositing, rendering, flood fill and image conversion) avoid per-cell allocations. Measure them before and after optimizing, using BenchmarkDotNet where useful. All other code optimizes for clarity.
