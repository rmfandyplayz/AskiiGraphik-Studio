<!-- Written by Claude (Anthropic). Maintained by Claude Code. Each change comes with an ADR in docs/decisions/ and is listed in its step's summary (CLAUDE.md). -->

# AskiiArt: Architecture

This is the index. The architecture itself is in `docs/architecture/`, one file per topic, so that a step only has to read what it touches. Together they're the **source of truth** for how the app is built and what's been agreed. `docs/decisions/` holds the ADRs, which say why.

> **Name:** "AskiiArt" is the code name, used for the namespaces and the solution. The product's display name is currently **AskiiGraphiks Studio** (tentative); it lives only in `Strings.resx` (`AppDisplayName`). Keep the display name and file extension in single constants so renaming is cheap.

## Which file has what

Section numbers are shared by all the files and never reused, so "ARCHITECTURE §10" in the code, an ADR or the roadmap is found here. docking.md is the exception: it has numbers of its own, so it's always cited by name.

| File | Sections | Read it for |
|---|---|---|
| [overview.md](architecture/overview.md) | §1 What we're building, §2 Principles, §3 Tech stack, §4 Solution layout, §22 Licensing, §24 Glossary | Anything new: the principles, the packages that are agreed, where things go, what words mean |
| [document.md](architecture/document.md) | §5 Document model, §6 Characters and width, §9 Commands and undo, §13 File format | Cells, layers, colours, compositing, undo steps, `.asciiart` files |
| [glyphs.md](architecture/glyphs.md) | §7 Intensity, ramps and glyph density, §11 Fonts and glyph rasterization | Ramps, picking a character by its ink, fonts, the glyph atlas |
| [tools.md](architecture/tools.md) | §8 Tools | Any tool: how tools work, their groups, keys and options, and what each one does |
| [selection.md](architecture/selection.md) | §10 Selection | Selection tools, moving cells, cut, copy and paste |
| [app.md](architecture/app.md) | §12 Rendering, §14 App shell and UI decoupling, §15 Settings and user data, §20 Threading, errors and logging, §25 Platform differences | The canvas, zoom, actions, shortcuts, menus, theming, settings, logs, anything that differs between Windows, macOS and Linux |
| [docking.md](architecture/docking.md) | Its own §1–§11 | How windows and toolbars behave: the docking spec |
| [import-export.md](architecture/import-export.md) | §16 Import and export, §17 Image → ASCII | File formats other than our own, the clipboard, image conversion |
| [quality.md](architecture/quality.md) | §19 Testing strategy, §21 Performance targets | What to test and how, the hot paths |
| [reserved-and-open.md](architecture/reserved-and-open.md) | §18 Reserved features, §23 Open questions | What mustn't be built yet, and what has to be asked first |

## Keeping the folder in shape

- **A new section** takes the next free number (§26) and goes in the file whose topic it belongs to. Add it to the table above.
- **Write short bullets,** with the ADR in brackets, and say how things work now. A change replaces the old text rather than being added after it.
- **Small changes** are yours to make: a new section, a new sub-heading, a section moved to a better file.
- **When something new doesn't fit** (a topic with no file, a file that has outgrown its topic, a grouping that no longer makes sense), tell the owner and propose a new structure. Don't quietly keep the folder as it is, and don't quietly reorganize it.
