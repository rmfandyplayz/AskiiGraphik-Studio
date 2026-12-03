<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0085: Gradient colours and midpoints

Status: Accepted

## Context

Step 5.8b adds text and background colours and midpoints to the Gradient tool (ADR 0084). The owner asked that a node's swatches take the place of the FG and BG ones in the Color and Swatches windows, and that Ctrl+click on the line work as Illustrator's midpoints do. A document's colours are RGB, the 16 ANSI colours, or none, and each cell holds one text colour and one background.

## Decision

- **What a gradient applies to** (`GradientParts`): the text, its density, text colours and background colours, in any mix. Text colours go to cells that end up with the gradient's characters, or to the art already there when it applies to no text. Backgrounds go to every cell it covers, whatever its density. A monochrome document has neither.
- **RGB colours** are blended in OKLab (`OklabColor`), which is perceptually even, so there's no dark band halfway between two bright colours.
- **ANSI colours** have nothing in between, so each cell takes one node's colour or the other's. With Dither on, an 8 × 8 ordered pattern (`DitherPattern`) picks which. With it off, the colour changes halfway. Text and backgrounds use the same threshold, so a cell takes both from the same node.
- **None** at a node leaves the cells' own colours there. It can't be blended either, so it's always dithered in RGB documents.
- **Midpoints:** one for each pair of nodes, kept with the node before it. With it at `m`, the gradient is `t(1 − m) / (t(1 − m) + (1 − t)m)` of the way at `t` (`MidpointCurve`). Any stretch of that curve is another one like it, so adding a node changes nothing, and removing it brings the old midpoint back. A midpoint stays within 5% and 95% of the way.
- **Colour options:** `ColorToolOption` is a new kind of tool option, shown as a swatch. Choosing it sets `PaintColors.OptionTarget`, and the colour windows then change it in place of the FG or BG colour. `PaintColors.Target` stays as it was, so its swatch still shows as chosen, but darkened. It ends when the tool no longer shows the option, or when FG, BG or the swatch itself is clicked. One drag in the colour picker is one undo step, as one drag of the density slider is.
- **The next gradient's colours** (`LastGradientEnds`) are kept separately for text and backgrounds, and only from gradients that applied to them. The first one's text goes from the FG colour to the BG colour, and its backgrounds the other way, so the two don't start out the same.

## Alternatives

- **Blending in sRGB:** simpler, but it goes dark or grey between many bright colours.
- **The power curve** other editors use for midpoints: a stretch of it isn't another one, so adding a node would change the gradient. It's also slower to work out.
- **Error diffusion** for ANSI colours: smoother, but moving one node could change every cell's pick, so the pattern would crawl during a drag.
- **A colour picker of the node's own** in Tool Options: the owner asked for the existing windows.

## Consequences

- In a 500 × 500 fill, colours add about 1 ms (Release, Core only).
- A node holds one colour. One added where two colours are dithered takes the nearer of them, which does change the mix there. In RGB nothing changes.
- Where the text's and the backgrounds' colours cross, the text can't be read. The user has to pick colours that don't cross.
- Any tool can now have a colour of its own by listing a `ColorToolOption`.
