<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Import and export

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 16. Import and export

Importers and exporters implement the `IImporter` and `IExporter` interfaces, which are defined in Core; implementations live in Core or Imaging as needed. They register through DI, the same way tools do.

| Format | Direction | Milestone |
|---|---|---|
| `.asciiart` | both | M1 |
| Clipboard (plain text, flattened) | both | copy in M1, paste in 4.6 |
| Clipboard (the app's own cells, ADR 0067) | both | 4.6 |
| `.txt` | both | export in M1, import later |
| PNG (rendered with the document font; scale, padding and color options) | export | M7 |
| HTML (`<pre>`) | export | M7 |
| Image → ASCII | import | M6 |
| ANSI (`.ans`, clipboard) | both | export in M2b, import in M7 |

Text export always flattens the visible layers and writes `\n` line endings by default (Copy as Text and Copy as ANSI copy only the selection's bounding rectangle while anything is selected), with an option for `\r\n` and an option to trim trailing spaces.

Ramps are imported and exported from the Ramps window as `.asciiramp` files, versioned JSON holding one ramp each (ADR 0052). Character sets are imported and exported from the Characters window as `.asciicharset` files, holding one set each in the same way (ADR 0053).

## 17. Image → ASCII (advanced)

Here quality matters more than speed. This gets its own milestone, and the details are designed with the owner then. The expected shape:

- Resample the image to the canvas grid using the **current font's cell aspect ratio**, since cells aren't square.
- Preprocess: grayscale, levels and contrast, optional edge enhancement, invert.
- **Structural matching:** for each cell-sized tile, pick the glyph from the allowed set (a ramp or a charset) whose rasterized shape best matches the tile. Compare against glyph bitmaps from the atlas, using an SSIM-like metric or gradient and edge-orientation features, rather than only average brightness. Brightness-only ramp mapping is kept as a fast mode. *Decided in 4.7 (ADR 0068):* the Brush already matches cells to a ramp's glyph shapes with `GlyphShape` and `RampShapeMatcher` (§7), which conversion can reuse with targets taken from the image, or replace with a finer metric. *Learned in 5b.2 (ADR 0093):* matching ink cell by cell breaks thin lines up, so a drawing's lines need to be found and drawn as lines, which `LineArtDrawer` can do.
- Optional dithering for the tone-mapped mode.
- A live preview with adjustable parameters. Conversion runs off the UI thread, and the result is applied as one command (on a new layer by default).
- Snapshot tests against a small set of fixed reference images.
