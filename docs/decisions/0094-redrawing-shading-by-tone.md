<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0094: Redrawing shading by tone

Status: Accepted

## Context

ADR 0093 turned shading spot by spot, with the characters it had. The owner turned a dab of the Brush and it no longer looked round. A dab's edge is made of characters whose ink lies towards its middle, such as `,` and `_` along the top and `` ` `` and `"` along the bottom. After a turn those sit at the sides and lean the wrong way. Many of them are line characters too, so parts of dabs were read as lines, and `^` ended up alone above and below.

## Decision

- **`ShadingFinder` tells shading from lines by the patch a character is in.** A patch is made of characters side by side and above each other. It's shading if at least a quarter of it can't be lines, as dots, `#` and evenly filled areas can't. Longer runs that end as lines do, the sides of filled shapes, and corners stay lines, so a filled box keeps its outline.
- **`ShadingRedrawer` gives each new cell the character that is about as dark and leans the same way** as the old shading there. How dark is half the darkness of the old characters, half that of their ink once it's blurred. The lean is how far that ink lies from the cell's middle.
- **Only characters that were in the shading are used,** so a gradient of dots and dashes never gets letters. What was there already wins between characters that are nearly alike.
- **An area of one character keeps it,** up to its edges.
- **A new cell is shaded** when the old shading covers at least 43% of it.
- **Marks** outside shading, such as a lone `=`, still go spot by spot.

## Alternatives

- **Spot by spot with twins swapped in** (`_` for `|`): a shading's edge doesn't have twins for most characters, and a `|` is much darker than a `_`.
- **Matching the ink in every part of a cell,** as the PATS brush does: it follows the strokes of the old characters rather than the shading they make, so turned gradients came out blotchy.
- **Any character of the document's set:** closer in tone, but it puts letters into art that had none (ADR 0093).

## Consequences

- Measured on 144 painted dabs and strokes in each of the five built-in ramps, turned by 90°: the result is 10% to 35% closer to the turned picture than spot by spot was, and closer than painting the dab again turned. Fewer than 1 in 2,000 characters are sorted wrongly.
- The tones of a turned dab can be a little uneven, since the characters it has don't lean every way.
- It costs more than moving characters: a full 500 × 500 canvas takes about 2 s to turn in a Debug build, and one of 80 × 40 about 30 ms. Noted for M10.
