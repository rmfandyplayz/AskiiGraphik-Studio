<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0086: The architecture docs are split by topic

Status: Accepted

## Context

ARCHITECTURE.md had grown to 24 sections in one file. Each step appended what it decided to the end of a paragraph, so the Selection, Lines and Curve parts had become single paragraphs of over 3,000 characters. A step that touches one tool had to open or search all of it. The owner suggested a file per section with a master index, and asked whether DOCKING.md should join them.

## Decision

- **`docs/ARCHITECTURE.md` is the index:** which file has which sections, and when to read it. It keeps its path, because 144 files mention it.
- **One file per topic** in `docs/architecture/`, not one per section: several sections are a few lines long, and a step that needs one usually needs its neighbours.
- **Section numbers stay** and are shared by all the files, since about 170 files cite one. They're never reused, and new sections take the next free number.
- **DOCKING.md is `docs/architecture/docking.md`.** It keeps numbers of its own, so it's cited by name.
- **Long paragraphs became bullets** that say how things work now, with the ADR in brackets. Nothing was meant to change in meaning.
- **When something new doesn't fit the folder's structure,** Claude Code raises it with the owner and proposes a new structure, rather than quietly keeping it as it is or reorganizing it. That's the owner's condition, and it's in CLAUDE.md and the index.

## Alternatives

- **One file per section:** simple to name, but 24 files, half of them a paragraph long.
- **New numbers per file** (Tools §1, …): tidier, but every reference in the code and the ADRs would have to change, and older commits and test docs would point at the wrong thing.
- **Leaving it as one file:** nothing to move, but it grows with every step.

## Consequences

- A step reads the index and one or two files of 3 to 15 KB instead of 63 KB.
- Finding a section takes one more hop, through the index.
- `docs/TEMPORARY-UI.md` is larger still, but M8 empties it, so it stays as it is.
