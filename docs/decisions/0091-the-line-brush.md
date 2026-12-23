<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0091: The Line Brush

Status: Accepted

## Context

Step 5.9 adds the brush the owner asked for after trying the Line tool: freehand lines in the line characters, with no size, intensity or softness, and a Pixel perfect option as Aseprite has. A line drawn by hand isn't a `LinePath` known from the start. It grows, it wobbles, and it can cross itself.

## Decision

- **Where it lives:** last in the Brush group, on 5. It shares the Line tool's Style and Include joins, with the same values, and the Character Brush's character. The box styles stay the Rectangle's and the Table's (ADR 0082).
- **`FreehandLine`** is the line's cells in order, each touching the last, with where the pointer was in each.
- **Characters** come from the way the line runs over two cells before and two after, measured between the pointer's own positions rather than from cell to cell. So a line drawn across that strays into the next row for a moment stays `-`. The last few characters can change as the line goes on. They're picked by `LineGlyphPicker`, as every line's are.
- **Corners:** without Pixel perfect, a cell where the line turns from one side to the next is a corner (`+`) when the turn is 70° to 150° on screen. A slope's own steps turn less. The characters beside a corner don't look past it.
- **Pixel perfect** (on by default): when a new cell touches the one before the last only at a corner, the last one is taken out, and its cell gets back what it held. Only the stroke's own cells count, so earlier strokes are never changed.
- **`LineBrushStroke`** remembers what each of its cells held before the stroke, and works out a changed cell afresh from that, joins included. Each change is a small command that coalesces into one step named "Paint". If something else changes the history or the layer, the stroke ends where it is.

## Alternatives

- **Drawing the whole line again at each move,** as the shape tools do (`LiveShape`): simpler, but each move would take longer the longer the stroke is.
- **Characters from cell to cell only:** a hand that isn't quite steady would give a mix of `-`, `\` and `/`.
- **Smoothing the pointer's path itself:** the line would trail behind the pointer and cut corners. Only the characters are steadied here.

## Consequences

- With Standard by step and Pixel perfect together, every step of a slope is a slash.
- How far the characters look (two cells) and what counts as a corner (70°) are constants in `FreehandLine`, tuned by eye on wobbly curves.
