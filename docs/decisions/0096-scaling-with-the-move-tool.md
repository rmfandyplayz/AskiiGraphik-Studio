<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0096: Scaling with the Move tool

Status: Accepted

## Context

Step 5b.3 was planned as one Free Transform tool. The owner decided otherwise (2026-12-27): Move's group becomes **Transform**, with Move, Rotate, Scale, Skew, Distort and Perspective. Move itself also scales, by handles at the corners and edges, and rotates, by a long handle at the top. The other tools come later, for more control, such as a pivot point. Until then their buttons are there, but disabled.

## Decision

- **The group** keeps its id, `askiiart.group.move`, so remembered settings still fit. Tools to come are listed in `ToolGroup.PlannedTools`: data for the sub-toolbar's disabled buttons only, not in the `ToolRegistry`, the Tools menu or on the number keys.
- **The box** is round the selection, or the whole canvas when nothing is selected. `FloatingMove.ShapeToMove` is the one place that decides this, for a setting to come.
- **A drag of a handle** (`ScaleDrag`) works as in Illustrator, in whole cells: Shift keeps the proportions, Alt scales about the middle, and going past the opposite side flips the art. Each drag is a Scale step of the floating move (ADR 0070), and Esc cancels only the one under way.
- **Always from the original.** A move keeps a `FloatingPose` (orientation and box size) and works its cells out from the ones it began with. Back at the old size, the art is exactly the original. Scaling takes up the last ended move again, as flips and turns do (ADR 0095).
- **`ArtRedrawer` draws the scaled art** (ADR 0093). Lines stay one character thin, and `BoxScaling` keeps what runs along the box's edges on them. Shading and areas of background are scaled as areas.
- **Text keeps its size** and goes along. The **Scaled Text** option can repeat each character instead, so `hi` at twice the size is `hhii` on two rows. It counts from the next drag that changes the size.
- **Text never sticks out of the box,** nor through the lines that were around it, such as the sides of a box it's in (`TextWalls`, `TextPlacer`). Where it has no room, its end is cut off: characters from each row, and the last rows. In a box with no room left inside, it's gone. The original still has it, so it comes back as the box grows.
- **A background behind characters goes with its characters,** and one without them is an area of its own, in perceptual rotations too.

## Alternatives

- **A Free Transform tool of its own, or a mode on Cmd+T:** one more thing to enter and leave, for what Move's box can show at once.
- **One step for the whole transform:** Undo would take back several drags at once.
- **Registering the planned tools with a flag:** every list of tools would have to leave them out.
- **Repeating whole words:** it reads as several words rather than a larger one.
- **Text that keeps all its characters whatever the box's size:** it stuck out of the box, over its sides, and the selection got wider than the handles (the owner's testing).
- **Leaving out characters evenly,** as happens to letters written below each other, which are redrawn one by one: `text text` becomes `tx et`, which can't be read.
- **A box in fractions of cells:** art can only land on whole ones, so the box and the art would disagree.

## Consequences

- Scaling costs about as much as a perceptual rotation, and grows with the size of the result.
- With nothing selected, zooming in can take the handles out of view.
- Small drawings where each character is a detail of its own come out rough, as in ADR 0093.
- Rotating to any angle adds a tilt to `FloatingPose` (ADR 0097), and skew (5b.3c) will add a slant.

Updated 2026-12-28: text is cut off where it has no room, from the owner's testing. It kept all its characters before.

Updated 2026-12-28: the box can be tilted (ADR 0097). Its handles then scale along its own sides, and text may stick out of it, since cutting it off is for upright boxes only.
