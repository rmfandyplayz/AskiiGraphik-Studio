<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0093: Redrawing transformed art

Status: Accepted

## Context

Turning cells by 90° (ADR 0092) makes art about twice as tall or half as wide on screen, since cells are taller than they're wide. The owner wants a turn that keeps the look to be the default ("more art-first"), and Free Transform (5b.3) needs the same for any angle or size. Both have to choose new characters.

## Decision

- **`ArtRedrawer`** (Core, `Transforms/Redrawing`) takes placed cells and an `ArtTransform`, and gives the cells that look like the art transformed. It knows nothing of layers, selections or tools. It sorts the characters (`ArtParts`) and redraws each kind its own way:
  - **Lines are read, not copied.** Each line character stands for the strokes it draws (`LineStrokes`). Strokes that meet in neighbouring cells become lines (`LineArtReader`), and the transformed lines are drawn with the Line tool's own matching (`LineArtDrawer`, ADRs 0078 and 0081). Flat and upright lines are moved to the middles of their cells first, so boxes stay clean. Junctions and arrowheads are put back as marks.
  - **Text stays upright and whole,** with its middle where it goes. It steps aside for a line, by up to half its width. Rows of text that touch are one text.
  - **Shading and everything else** goes spot by spot (`SpotRedrawer`), with the characters it had. What was one cell thick stays so.
- **Line characters among shading are shading,** as the `-` and `+` of a gradient are, unless they run along a line of three or more, as the sides of a filled box do.
- **Colours** come from the nearest old character. Backgrounds and spaces go spot by spot.
- **Turn 90° Right and Left** (Shift+R and L) redraw, in a box of the size that looks like the old one turned, about the same middle. **Turn Cells 90° Right and Left** still move the cells.
- **Always from the original,** as in ADR 0092. Art that stands upright or upside down again is the original with its twins swapped, so four turns still give it back exactly. A flip keeps the kind of turn made last.

## Alternatives

- **Matching ink cell by cell** (draw the art, transform the picture, pick the nearest character for each cell): the usual way, and needed for photos in M6. Compared on sheets with 14 drawings, it broke lines into dots, dashes and stray letters at every angle and size, because a turned line seldom runs through the middles of cells.
- **Matching shading by its ink:** it puts letters into gradients that had none. The old characters already have the right tones.
- **Turning words with the art:** no character looks like a letter on its side.

## Consequences

- Boxes, tables, diagrams, tones and simple outlines come out clean. Small drawings where each character is a detail of its own, such as a cat's face, come out rough, and need touching up.
- Text wider than what it's in after the turn covers its lines.
- Redrawing isn't exact, so transforms should always start from the original cells, never from the last result. Free Transform has to keep them too.
- M6 can reuse the line drawing, but needs its own way to find lines in a picture.
