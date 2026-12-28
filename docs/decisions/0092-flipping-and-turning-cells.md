<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0092: Flipping and turning cells

Status: Accepted

## Context

Step 5b.1 flips the selected cells left to right and upside down, and turns them by 90°. A cell holds one whole character, so moving the cells isn't enough: a mirrored `/` has to become `\`. The owner agreed the rules below, and wants room for choosing later what gets swapped.

## Decision

- **What changes:** the active layer's selected cells, or the whole layer when nothing is selected, as with the Move tool. A flip of the whole canvas leaves nothing selected. A turned canvas that no longer fits is selected, as a move's cells are.
- **They float,** as a move's cells do (ADR 0066), in the Move tool and the selection tools. Each flip or turn is a step of its own. In any other tool the cells land at once (`CellFlips`, `ITool.Reorient`), and the next flip or turn takes the move up again (ADR 0095).
- **Always from the original.** A `FloatingMove` keeps the cells as they were when it began, with a `CellOrientation` (one of the eight ways a block can stand). Every flip or turn is worked out from those, so four turns give the art back exactly, whatever had no twin or went off the canvas on the way.
- **A turn is about the middle** of the selection's box. Where half a cell is left over, it goes the same way for every odd turn, so turning back returns to the same place.
- **`GlyphTwins`** has the characters in lists by how they behave: pointing to a side, to a corner, along an axis, along a diagonal, opening sideways, low and high. Each list has a `TwinKinds`, so kinds can be left out: that's the room for user control. Box-drawing characters are worked out from their arms, and braille from its dots.
- **Never swapped:** letters and digits, though `b` and `d` look alike flipped. A `v` pairs with `^` only when the run of letters and digits it's in is all `v`s.
- **`.` with `'`, and `,` with `` ` ``,** trade places only upside down. After a quarter turn, `.` and `'` go by which side their line is on, so a rounded box stays one.
- **`_` upside down** becomes `‾` in Unicode. ASCII has no such character, but the bottom of the cell above is the same place on screen, so there a run of `_` moves up a row, if there's room for all of it. Otherwise it stays in its row. A rectangular selection grows by that row. This was the owner's idea.
- **A twin the document can't hold** isn't used: the character stays as it is.

## Alternatives

- **Working out each flip from what the last one left:** simpler, but a turn there and back would lose what has no twin (`_` turned is `|`, and `|` turned back is `-`).
- **`` ` `` with `'` left to right:** they look mirrored on their own, but as the corners of the app's rounded boxes `'` is on both sides.
- **Moving `_` up in Unicode too:** the line would be in exactly the right place, but the cells would no longer be a plain mirror image, and `‾` is there.
- **Shortcuts as `ActionShortcut`s:** macOS's menu bar takes those first, so Shift+H would flip while typing a capital H.

## Consequences

- A turn makes art wider or narrower on screen, since cells are taller than they're wide. The turn that keeps the look is ADR 0093's.
- Flipping again once the art or the selection has changed starts from the art as it is then. An underscore that couldn't go up stays a row low.
- `MoveCellsCommand` takes the cells it lifts and the cells it lands apart, since they're no longer the same characters.

Updated 2026-12-24: Shift+R and L now make the turn that keeps the look (ADR 0093). The turn described here is Rotate 90° Right and Left Mathematically in the Edit menu, without keys.
Updated 2026-12-27: a flip or a turn takes up the last move again in any tool (ADR 0095), and the turns have new names.
Updated 2026-12-27: how the cells stand is now part of `FloatingPose`, along with the size of their box (ADR 0096).
