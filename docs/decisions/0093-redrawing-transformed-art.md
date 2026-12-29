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
  - **Shading** is redrawn by how dark it is and where its ink lies, with the characters it had (`ShadingRedrawer`, ADR 0094).
  - **Everything else** goes spot by spot (`SpotRedrawer`). What was one cell thick stays so.
- **Line characters among shading are shading,** as the `-` and `+` of a gradient are, unless they form a line of their own, as the sides of a filled box do (ADR 0094).
- **Colours** come from the nearest old character. Backgrounds and spaces go spot by spot.
- **Rotate 90° Right and Left Perceptually** (Shift+R and L) redraw, in a box of the size that looks like the old one turned, about the same middle. **Rotate 90° Right and Left Mathematically** still move the cells.
- **Always from the original,** as in ADR 0092. Art that stands upright or upside down again is the original with its twins swapped, so four turns still give it back exactly. A flip keeps the kind of turn made last.

## Alternatives

- **Matching ink cell by cell** (draw the art, transform the picture, pick the nearest character for each cell): the usual way, and needed for photos in M6. Compared on sheets with 14 drawings, it broke lines into dots, dashes and stray letters at every angle and size, because a turned line seldom runs through the middles of cells.
- **Matching shading by its ink, with any character:** it puts letters into gradients that had none.
- **Turning words with the art:** no character looks like a letter on its side.

## Consequences

- Boxes, tables, diagrams, tones and simple outlines come out clean. Small drawings where each character is a detail of its own, such as a cat's face, come out rough, and need touching up.
- Text wider than what it's in after the turn covers its lines.
- Redrawing isn't exact, so transforms should always start from the original cells, never from the last result. Free Transform has to keep them too.
- M6 can reuse the line drawing, but needs its own way to find lines in a picture.

Updated 2026-12-27: shading is redrawn by its tone (ADR 0094), and the two kinds of turn have the owner's names, Perceptually and Mathematically, as in the brushes' Proportions.

Updated 2026-12-27: with scaling in the Move tool (ADR 0096), which is what became of Free Transform, a background behind a character goes where the character goes, and one without characters is redrawn as an area of its own, rather than both going spot by spot. A line shorter than a cell, such as a lone `-`, keeps its character instead of vanishing. A word that touches shading above or below with fewer than half of its letters is still text.

Updated 2026-12-28: a line between two words of a text is in its way too, so the text no longer moves aside just to have it there. In art that's scaled, text without room is cut off (ADR 0096). In a turn it still stays whole.

Updated 2026-12-28: art can be turned to any angle, and an option lets words follow it, letter by letter (ADR 0097). Art turned upside down by perceptual turns is still the original with its twins swapped, except that its words stay upright and readable.
