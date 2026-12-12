<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Overview

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 1. What we're building

A modern, cross-platform (Windows, macOS, Linux) editor for text art. It's inspired by the old Windows freeware *ASCII Art Studio*, but it should feel like a modern image editor: layers, selections, customizable brushes, real undo history, dockable panels.

- **Primary use:** density-based ASCII art, in plain monochrome or with ANSI-style color.
- **Colour** (milestone M2b, ADR 0036): a document is monochrome, ANSI (the standard 16 colours) or RGB. **Planned:** plugins (M9, ADRs 0032 and 0046).
- **Must stay cheap to add later:** Unicode beyond ASCII, per-cell alpha, layer blend modes, animation frames. These are **reserved**. The model has room for them, but nothing designs, builds or exposes them (§18).
- **Roles:** the owner designs all UI/UX (layout, icons, wording) and tests by hand. Claude Code owns implementation. Placeholder UI is allowed and expected (§14.6).
- **Pace:** long-term, with quality first. Work proceeds in small steps, each covered by automated tests and then tested by the owner by hand.
- **License:** GPL-3.0-or-later. The repo is public, but the project isn't looking for contributors.

## 2. Principles

1. **The core knows nothing about UI.** `AskiiArt.Core` references neither Avalonia nor SkiaSharp. Everything that matters (the document, tools, commands, selection, ramps and the file format) is testable headlessly.
2. **Reserve, don't build.** For a reserved feature, add the minimal structural hook (a field, a list of one, an interface) and stop there. No speculative logic and no UI.
3. **Every document change is a command.** If it changes the document, it goes through the command system and can be undone. There are no exceptions.
4. **One glyph rasterizer.** Screen rendering, PNG export and glyph-density analysis all use the same rasterization path, so what you see is what you export.
5. **UI is replaceable.** Views stay thin, and behavior lives in view models, actions and the core. Bringing in the owner's final design should change views and styles, not logic.
6. **Correctness before speed, except on documented hot paths** (§21). On those, allocation and complexity are designed in from the start.
7. **Decisions are written down and kept current.** Anything the architecture docs don't cover gets asked, then recorded as an ADR. When a decision changes, its ADR is superseded and the architecture docs are updated in the same step. The docs must always describe how the code works now (see "Keeping decisions current" in CLAUDE.md).

## 3. Tech stack

| Area | Choice | Notes |
|---|---|---|
| Runtime | .NET 10 (LTS, supported to Nov 2028), built with the .NET 11 SDK | C# 14, the newest that .NET 10 supports, nullable enabled (ADR 0051) |
| UI | Avalonia 12.x, latest stable, with Avalonia.Controls.ColorPicker for the RGB picker | Avalonia has no LTS label; 12.x is the current stable line. The picker may give way to our own (ADR 0042) |
| MVVM | CommunityToolkit.Mvvm | Source-generated and minimal |
| DI | Microsoft.Extensions.DependencyInjection | Holds the registries for tools, importers, exporters and actions |
| Graphics | SkiaSharp | **Use the exact version Avalonia depends on.** Never pin a different one. |
| Tests | xUnit v3, Verify (snapshot tests), CsCheck (property-based tests), Avalonia.Headless | Run on Microsoft.Testing.Platform. xUnit v3 stays on 3.x and Verify on 32.x until Avalonia.Headless.XUnit supports xUnit 4 (ADR 0002) |
| Logging | Microsoft.Extensions.Logging, writing to a rolling file through Serilog (Serilog.Extensions.Logging, Serilog.Sinks.File) | The owner attaches the log to bug reports (ADR 0006) |
| CI | GitHub Actions, matrix of Windows, macOS and Ubuntu | Build and run all tests on every push and pull request, and check formatting (ADR 0005) |

All package versions are pinned in `Directory.Packages.props` (Central Package Management). Before adding a package that isn't listed here, ask first (see CLAUDE.md), and check that its license is compatible with GPL-3.0.

## 4. Solution layout

```
AskiiArt.slnx                XML solution format (ADR 0003)
global.json                  pinned .NET SDK and test runner (ADR 0002)
Directory.Build.props        shared settings: TFM, nullable, warnings-as-errors, analyzers
Directory.Packages.props     pinned package versions
.editorconfig  .gitattributes  .gitignore  LICENSE  README.md  THIRD-PARTY-NOTICES.md  CLAUDE.md
.github/workflows/ci.yml     build and test on Windows, macOS and Ubuntu (ADR 0005)
docs/
  ARCHITECTURE.md            the index of the architecture docs
  architecture/              the architecture docs, one per topic, and docking.md, the spec for windows and toolbars
  ROADMAP.md  TEMPORARY-UI.md
  decisions/                 ADRs, named NNNN-short-title.md
  testing/                   TEMPLATE.md plus the current milestone's manual test docs, one per step
    old/                     earlier test docs, a folder per milestone (milestone_2b) or release (version_<name>)
src/
  AskiiArt.Core/             model, commands, selection, ramps, tool logic, file format. BCL only.
  AskiiArt.Imaging/          fonts, glyph rasterization and atlas, glyph density, PNG export, image→ASCII. Core + SkiaSharp.
  AskiiArt.Docking/          where windows and toolbars go: layout data, solver, edits. BCL only (ADR 0035).
  AskiiArt.App/              Avalonia app: shell, views, view models, canvas control, actions, settings.
tests/
  Directory.Build.props      settings shared by the test projects
  AskiiArt.Core.Tests/
  AskiiArt.Imaging.Tests/
  AskiiArt.Docking.Tests/
  AskiiArt.App.Tests/        Avalonia.Headless interaction tests (few and focused, see §19)
```

Dependencies point strictly in the order `App → Imaging → Core`, and `App → Docking`. Core never references the others, Imaging never references Avalonia, and Docking references nothing. Inside each project, folders are organized by feature (`Documents/`, `Commands/`, `Selection/`, `Tools/`, `Ramps/`, `Formats/`, …), not by kind (`Interfaces/`, `Models/`).

## 22. Licensing and third-party code

- The project is licensed GPL-3.0-or-later, and every source file carries the SPDX identifier in its header (see CLAUDE.md).
- Every dependency and bundled asset must be GPL-3.0-compatible. MIT, BSD and Apache-2.0 are fine, and so is OFL for fonts. Each one is recorded in THIRD-PARTY-NOTICES.md with its license.
- Bundled fonts ship with their license texts.
- Nothing from the original ASCII Art Studio is used: no code, icons, text, name or file format.

## 24. Glossary

- **ADR (Architecture Decision Record):** a short file in `docs/decisions/` that records one decision, why it was made, and the alternatives considered.
- **Action:** an operation the user can invoke, bound to menus, toolbars and shortcuts (§14.2).
- **Command:** an undoable change to the document (§9).
- **Compositing / flattening:** combining the visible layers into one grid (§5.6).
- **Dock:** opaque windows that touch the edge of the app window and each other, with tabs (§14.4, [docking.md](docking.md)). Not the macOS Dock, or the library this project used to use.
- **Glyph atlas:** a cache of pre-rendered character images (§11).
- **Intensity:** a 0–1 value for how much ink a cell should have (§7).
- **Occupancy:** whether a cell has a glyph (§5.4). A cell without one can still hold a background; a cell holding neither is **empty**.
- **Ramp:** a mapping from intensity to glyphs, for example `" .:-=+*#%@"` (§7).
- **Round-trip:** saving and then loading a document; the result must equal the original.
- **Safe area:** what windows and toolbars leave free for centring the canvas (§14.4).
- **Snapshot test (golden file):** a test that compares output against a saved, human-approved expected result.
- **Widget:** a translucent window in a stack, with gaps around it (§14.4, [docking.md](docking.md)).
- **Window:** a content panel such as Layers or History, as the user sees it (§14.4). The whole program is the *app window*.
