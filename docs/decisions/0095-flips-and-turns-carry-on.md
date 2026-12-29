<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0095: Flips and turns carry on from the last move

Status: Accepted

## Context

A flip or a turn is worked out from the cells as they were when the floating move began (ADR 0092). Only the Move tool and the selection tools had such a move. In any other tool each turn landed at once and the next began from its result. Redrawing isn't exact, so turning on and on with the Brush in hand wore the art away. The box was rounded up each time, so the selection grew, and it took in the art around it and turned that too. Switching between tools did one more round of the same.

## Decision

- **The editing session remembers the last move that ended** (`EditingSession.LastMove`). A flip or a turn takes it up again if its cells and its selection are still as it left them, on the active layer. It then goes on from the original cells and puts back what they passed over, whichever tool made the move and whichever is in use.
- **Anything else in between starts afresh:** drawing, another selection, another layer, or undoing the whole move.
- **Only flips and turns do this.** A drag after switching tools is still a new move, as ADR 0066 has it.
- **The box of a perceptual rotation** gets another row or column only for more than a third of a cell, rather than for any part of one. Turned afresh again and again, a selection now grows by a cell or two at most.

## Alternatives

- **Keeping cells floating in every tool:** the Brush would then draw on, or under, cells that haven't landed, which ADR 0066 rules out.
- **Remembering the original cells on the layer:** they would have to be saved and kept in step with every edit.
- **Rounding the box to the nearest whole size:** it never grows, but a box of 3 × 1 cells turned to one row or column too few, and lost part of its art.

## Consequences

- Turning in the Brush, the Hand or any other tool gives the same result as in the Move tool, and four turns give the art back exactly, also with tool switches in between.
- After an edit, or a drag that follows a tool switch, a turn starts from what's on the canvas, so an already turned drawing is redrawn from its redrawn self. Free Transform should keep its original while it's open for the same reason.

Updated 2026-12-27: scaling takes up the last move again too (ADR 0096), so not only flips and turns do. Free Transform became part of the Move tool, whose floating move keeps the original.

Updated 2026-12-28: rotating by the Move tool's knob takes up the last move again as well (ADR 0097), and its box is as tilted as that move left it.
