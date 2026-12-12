<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0088: Fill and the Eyedropper

Status: Accepted

## Context

Step 5.6 adds Fill, which reuses the Magic Wand's matching (ADR 0063), and an Eyedropper, with what its modifiers copy agreed in M5's planning. Until now colours were picked up only with Alt+click in the brushes (ADRs 0043, 0049, 0053), and each brush had its own copy of that code. The owner agreed to the behaviour below on 2026-12-11.

## Decision

- **What Fill puts down** (`FillParts`): the Character Brush's character, the FG colour and the BG colour, each on or off, in any mix. Whatever is off stays as it was in the cell. Character and FG colour start on.
- **Which cells** (`CellMatchOptions`): the Wand's Area, Sample, Match and Tolerance, shared code with values of Fill's own. The matching moved from the Wand to `Tools/Matching` (`CellMatch`, `CellMatchSample`, `MatchClick`).
- **Same Cell** is a new match for both tools: the same character and both colours, exactly. It's Fill's default, so a click fills an area that looks the same, as in a paint program. Blank cells match by their background only, since nothing else of them shows. The Wand's default stays Same Glyph.
- **Press, drag, let go:** the press fills at once through `LiveShape`, dragging sideways changes the tolerance, letting go makes one undo step, and Esc cancels. A drag changes nothing where the match has no tolerance (Same Cell, Same Glyph), and Fill hides Tolerance there.
- **The selection:** Fill stays inside it, and a contiguous fill doesn't spread through cells outside it. A click outside it, or off the canvas, fills nothing.
- **Eyedropper:** a click picks the character, Alt everything, Ctrl (Cmd) the background colour and Shift the text colour. It picks from what the canvas shows, goes on while dragged, and stays the active tool.
- **One picker** (`CellPicker`) does the picking for the Eyedropper, the brushes and Fill's Alt+click.
- **The picked character** goes to `CharacterBrushOptions`, so the Character Brush, the Line and shape tools and Fill all use it.
- **Keys:** Fill is first in the group on G, and the Gradient second. The Eyedropper has a group of its own on I.

## Alternatives

- **A dropdown of what to fill with** (Character, Colours, Both): fewer buttons, but not every mix.
- **Same Glyph as Fill's default, as in the Wand:** filling an empty area would also take in cells that have only a background, and text of another colour.
- **Going back to the last tool after a pick,** as some editors do: the owner chose that it stays. Alt+click already picks without leaving a brush.
- **Filling on a background thread,** as ARCHITECTURE §20 had planned for big canvases: not needed so far. Filling all of 500 × 500 cells takes about 18 ms in a Release build and 40 ms in a Debug one, within §21's 100 ms, and the fill has to follow a drag anyway.

## Consequences

- Any tool that needs matching cells or picking reuses `Tools/Matching` and `CellPicker`.
- A fill of a 4096 × 4096 canvas would take over a second and block the app meanwhile. M10's speed work looks at canvases that big.
- The Wand still shows Tolerance with Same Cell and Same Glyph, as the owner tested it, though it does nothing there.
