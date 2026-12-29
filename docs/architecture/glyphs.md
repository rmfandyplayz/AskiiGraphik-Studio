<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Glyphs, ramps and fonts

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 7. Intensity, ramps and glyph density

One mechanism powers brushes, soft erase and image conversion.

- **Intensity** is a value in [0, 1] that a tool produces for a cell. 0 means nothing, and 1 means the most ink.
- A **ramp** is an ordered, user-editable mapping from intensity bands to glyphs, for example `" .:-=+*#%@"`. Ramps are first-class objects: they're named, stored in user settings, and can be exported and imported as small files so users can share them. Whether intensity 0 maps to an empty cell or to a space is part of each ramp's definition.
- **Glyph density** is how much ink a glyph actually puts on screen in a given font, measured by rasterizing it (Imaging, §11). It's used to auto-generate a ramp from a font, to sort a user's characters by darkness, for soft erase (glyph → intensity → lighter glyph), and for image conversion.
- **Glyph shape** is where in its cell that ink lies, measured in the same drawing. The Brush and the Soft Eraser use it to pick edge glyphs whose ink lies where the tip paints (§8.3, §8.4), lines' Precise style to pick the glyph that follows a line (§8.5), and image conversion can too (§17).

Core defines `Ramp` and the `IGlyphDensityProvider` interface, and Imaging implements the provider. Core tests use a fake provider.

- **Levels** (ADR 0045): a ramp of n glyphs has n + 1 evenly spaced levels, the lowest being its empty cell or space. Measured density sorts a ramp only when asked, never moving its levels. A ramp's name and id live with whatever keeps it.
- **Measuring** (ADR 0045): density is measured as the canvas draws each glyph, fallback fonts and fitted block characters included.
- **Other characters** (ADR 0049): a glyph that isn't in the ramp counts as the level whose measured density is nearest, so the Brush can blend over any text.
- **The user's ramps** (ADR 0052) live in a `RampLibrary` with stable ids and unique names. Built-in ramps are read-only and are copied to be edited. The Ramps window edits a ramp live, sorts it and generates one in the active document's font, and imports and exports `.asciiramp` files of one ramp each.
- **Shapes** (ADR 0068): `IGlyphDensityProvider.GetShape` gives a `GlyphShape`, the cell cut into 4 × 8 equal parts and how much of each the ink covers.
- **Matching shapes** (ADR 0068): `RampShapeMatcher` picks the ramp level whose glyph best shows a target of 32 part intensities: near the target's average in tone, and with its ink's unevenness, scaled down as far as fits, matching the target's, both blurred a little as the eye blurs thin strokes. An even target gets the level nearest its intensity.
- **Matching with neighbours** (ADR 0075): `RampShapeMatcher` can also judge a cell with the eight around it, comparing only where each cell's ink lies across the cell and the half of each neighbour nearest it, and says whether its glyph clearly shows the target's edge.
- **Redrawing art** (ADR 0093): `ArtRedrawer` (`Transforms/Redrawing`) gives the cells that look like some art turned to any angle or scaled. It reads line characters as the lines they draw, and draws those again with the Line tool's matching (§8.5). Text stays upright and whole, but in art that's only scaled its end is cut off where it has no room (ADR 0096), and in turned art its letters can follow the angle instead (`SlantedText`, ADR 0097). Shading (`ShadingFinder`) is redrawn as dark as it was and leaning the same way, with the characters it had (ADR 0094). A background goes with the character on it, or is redrawn as an area where it has none (ADR 0096). It works on placed cells alone, so any transform can use it, always from the original cells.

## 11. Fonts and glyph rasterization (Imaging)

- **Bundled fonts:** JetBrains Mono (the default), Roboto Mono, IBM Plex Mono and Fira Code, Regular weight only, all OFL-1.1. Each one ships with its license file and is listed in THIRD-PARTY-NOTICES.md (ADR 0013).
- **User fonts:** any TTF or OTF file the user picks, or any installed system font. Fonts loaded from a file are remembered by path between runs, in the user font list in settings (§15, ADR 0034).
  - **Cell size comes from font metrics:** the advance width of a reference glyph (`0`) × the line height (ascent + descent + line gap), read from the font file so it's the same on every OS (ADR 0013). It is never hardcoded.
  - **Monospace check:** measure the advance of a sample of printable ASCII glyphs. If they differ, warn the user but still allow the font; the grid uses the reference advance.
  - **Damaged files:** a file that isn't a readable font, or whose name, glyphs or cell size are broken, is rejected with a message and never crashes the app (ADR 0019).
  - **Missing glyphs:** drawn with an installed font that has them, or as a placeholder box if none does; a fallback glyph too big for the cell is shrunk to fit. Either way the cell is flagged as an error (ADR 0013); how the flag looks is still open (§23). It must never crash.
- **Too-wide glyphs:** a glyph from the document's font that reaches well past its cell (like `↔` in some fonts) is squeezed sideways to fit; box-drawing and block characters are instead fitted to fill the cell exactly, with their lines on whole pixels, so they join their neighbours without seams (ADR 0039).
- **Ligatures can't happen,** because each cell is rasterized as a single glyph and never shaped as a run of text.
- **Glyph atlas:** rasterized glyphs are cached per (font, pixel size, render options) and reused. Glyphs are rasterized at the actual device-pixel size for the current zoom and DPI so text stays crisp. A glyph bitmap is never scaled, except for the moment the view glides to a paste (ADR 0076).
- **One rasterizer** (Principle 4): the atlas, PNG export and glyph-density measurement all share the same Skia code path and settings.
