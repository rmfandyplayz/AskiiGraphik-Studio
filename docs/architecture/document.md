<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Documents, commands and files

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 5. Document model

### 5.1 Hierarchy

```
Document
 ├─ metadata: format version, canvas size, font reference, document settings
 └─ Frames: list<Frame>                   (exactly one in v1; see §18)
      └─ Layers: ordered list<Layer>      (index 0 = bottom)
           └─ Cells: Width × Height grid of Cell
```

Selection is not part of the document; it lives in the editing session (§10).

Every tool, command, renderer and exporter works on **the active frame** and never reads `Frames[0]` directly. That one indirection is the whole animation reservation.

### 5.2 Coordinates

Cell coordinates are `(x, y)`, meaning (column, row), 0-based, with the origin at the top left. Use dedicated `CellPoint` and `CellRect` value types rather than raw tuples, and never mix cell units and pixel units in one signature.

### 5.3 Cell

A cell is a small value type, stored densely, with a target size of 16 bytes or less.

| Field | Behavior in v1 | Reserved for |
|---|---|---|
| `Glyph` (`System.Text.Rune`) | the character | any Unicode scalar value |
| `HasGlyph` (flag) | **live**: whether the cell has a glyph | n/a |
| `Foreground`, `Background` | **live** (M2b): each unset, one of the 16 ANSI colours, or RGB (§5.11). Only a cell with a glyph has a text colour | n/a |
| `Attributes` (flags) | always none | bold, underline and so on, for plugins only (ADR 0036) |
| `Alpha` | always fully opaque | alpha update |

A cell holds a glyph, a background, both or neither; `IsEmpty` means neither. Use `Rune`, never `char`. A `char` is a UTF-16 code unit and can't hold characters outside the Basic Multilingual Plane.

### 5.4 Occupancy: empty vs. space

**Occupancy is structural and live in v1.** Layers can't work without it.

- An **empty** cell holds nothing, so the layer below shows through. Erasing makes a cell empty.
- A cell holding **only a background** has no glyph, so the glyph below shows through, on its colour (§5.6).
- A cell whose glyph is a **space** is a deliberate blank. By default it **hides** the glyphs below, though not their background.
- The space rule is a **policy, not hardcoded behavior**. A per-layer option lets that layer's spaces be treated as empty during compositing (ADR 0033). It's one compositing policy object, not `if (glyph == ' ')` checks scattered through the code. The owner may remove the option one day, so nothing but the glyph plane depends on it (ADR 0036).

### 5.5 Layers

Each layer has a stable `Id` (a GUID; commands reference layers by id, never by index), plus `Name`, `Visible`, `Locked` and the space option. It also has the reserved fields `Opacity` and `BlendMode` (§18). Every layer operation is a command: add, delete, duplicate, reorder, rename, merge down and property changes.

### 5.6 Compositing

Layers are flattened top to bottom, one cell at a time, in two planes (ADR 0036). The glyph and its text colour come from the first visible layer whose cell has a glyph that hides what's below, after applying the space policy. The background comes from the first visible layer whose cell has one. If every layer is empty at that cell, the result is empty. A cell without a glyph exports as a space in text output, and a cell without a background shows the paper colour in image output.

There is one compositing implementation, in Core. The renderer, exporters, clipboard and the magic wand's "sample all layers" option all use it. Cached composite tiles can be added later if profiling shows a need.

### 5.7 Canvas size

The canvas has a fixed size that the user can resize. Resizing is a command with an **anchor**: nine points that set which edge or corner stays put. Shrinking crops the canvas, and the command stores the cropped cells so undo restores them.

- **Soft limit: 500 × 500.** Above this, warn the user (framed around memory and usability), but allow it.
- **Hard limit:** a sane technical maximum to guard against typos (for example 4096 per side). Record the chosen value in an ADR.

### 5.8 Storage

Each layer's cells sit behind an internal storage abstraction. The v1 implementation is one dense array per layer. If memory or undo cost becomes a problem, this can be swapped for lazily allocated fixed-size tiles without changing the public API: empty tiles would cost nothing, and dirty tracking and undo snapshots would work per tile. Don't build tiles now.

### 5.9 Change notification

The document raises change events that carry the **affected region**: the layer id plus the dirty cell rect or rects. The renderer and other views invalidate only those regions. View models never wrap individual cells.

### 5.10 Document metadata

- **Font reference:** the family name the document was authored with, changed with a command. Store this, not a file path. If the font isn't available when the document opens, fall back to the default font and tell the user. The style is always Regular and the size at 100% zoom is the same for every document, so neither is stored yet (ADR 0019).
- **Document-level settings** (the character set, §6, and the colour mode, §5.11) live in the metadata and change only through commands.

### 5.11 Colour

- A document's **colour mode** is monochrome, ANSI or RGB, and the document never holds a colour its mode doesn't allow. New documents are monochrome. Changing the mode is one command that converts every colour, or removes them all for monochrome. The UI warns first with the number of cells that will look different (ADR 0036).
- **ANSI** means the standard 16 colours, shown with the VGA palette. RGB converts to the nearest of them by the "redmean" distance.
- An **unset** colour is the canvas's own ink or paper, and exports with no colour code.
- The base app has **no text attributes**. `CellAttributes` is a hook for plugins.

## 6. Characters and width

- In v1 the grid is **always one column per cell**.
- A `CharWidth` service can compute each glyph's expected display width (1 or 2 columns, following East Asian Width rules). In v1 it's used only to flag wide characters; the owner decides how they're flagged visually when this comes up. It's the hook for real wide-character support later.
- Control characters are never stored. Input filters them out. Neither are characters that only modify or join their neighbours, such as combining accents.
- **Character set** (decided in step 1.5, ADR 0016): each document is either **Unicode** or **ASCII only** (printable ASCII), chosen when it's created and switchable later from document options. Switching to ASCII only warns the user, then removes every other character (undoably). A document never holds a character its set doesn't allow.

## 9. Commands and undo

- Undo uses the command pattern. Each command can apply and revert itself, and it stores **only what it touched**. For cell edits, that's a compact list of (layer id, cell index, before, after).
- **One gesture = one command:** a brush stroke, a fill, a shape.
- **Coalescing:** consecutive typing in text mode merges into one command. The merge ends when the caret jumps, the tool changes, a pause threshold passes, or the user does anything else. Repeated nudges coalesce the same way.
- **Composite commands** group several commands into one undo step (for example, a paste = write cells + select them).
- History has a **memory budget** that's configurable, with a default such as 256 MB. When the budget is exceeded, the oldest entries are dropped. There is no fixed limit on the number of steps.
- The document's **dirty state** comes from the steps between the history position and the last-saved position: it's unsaved when one of them changes the document. Undoing back to the saved state clears "unsaved changes".
- Each command names its step with a key the app turns into text, and the History panel can jump to any step using ordinary undo and redo (ADR 0028). Which layer is active belongs to the editing session, and isn't saved or undone (ADR 0030).
- *Decided in 4.1 (ADR 0055):* selection changes are undo steps, named in History, but a step that changes only the selection doesn't make the document unsaved.

## 13. File format (`.asciiart`, tentative)

There are two file extensions: `.asciiart` for the plain variant and `.asciiartz` for the compressed one (like `.svg` and `.svgz`). They may change to match the final product name, so keep them in constants.

```
plain:       "ASKIIART <format-version>\n" followed by UTF-8 JSON
compressed:  binary magic bytes + format version + Brotli-compressed UTF-8 JSON (the same JSON)
```

- The loader **sniffs** the header, so both variants open the same way, whatever the file is called. The save dialog's file types choose the variant (decided in 1.7).
- **The plain variant should be readable in a text editor.** Store each layer's glyphs as an array of row strings so the art is visible in the file, and store occupancy separately (for example as a run-length-encoded mask). Reserved fields are **left out when they hold default values**.
- **Every file has a format version,** and every version bump comes with a migration so old files keep opening. If a file's version is newer than the app understands, refuse to open it with a clear message rather than guessing.
- **Saves are atomic:** write to a temp file in the same directory, then replace the original. A half-written file is never left behind.
- **Line endings** inside the JSON are always `\n`, on every OS.
- **Colour** (format version 2, ADR 0037): the top level names the colour mode, and a layer with colour has one-line `foreground` and `background` runs. Version 1 files open as monochrome.
- **The active layer** is saved as an optional id, so a document reopens where it was left. It isn't content: choosing a layer doesn't mark the document unsaved, and an id that's no use is ignored (ADR 0031).
- **Round-trip guarantee:** load(save(doc)) == doc for both variants. This is tested (§19).
