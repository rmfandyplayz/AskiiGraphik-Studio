<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5b.1: Flip and turn, manual test

**Build:** the latest commit on `master`, which has step 5b.2 too
**Test on:** macOS. The tests marked "Also on Windows: Later" are worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 15 min

## What changed

You can flip and turn the selected cells, and characters with a mirrored or turned twin are swapped for it: `/` for `\`, `(` for `)`, `-` for `|`.

| Command (Edit menu) | Key |
|---|---|
| Flip Left to Right | Shift+H |
| Flip Upside Down | Shift+V |
| Rotate 90° Right Mathematically | none |
| Rotate 90° Left Mathematically | none |

Shift+R and Shift+L are the turns that keep the art's look, from step 5b.2, which has [its own test](step-5b.2-turn-that-keeps-the-look.md).

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Make a new document of 40 × 20 cells with **ASCII only** characters.
3. Press **T**, click about 5 cells in from the left and 5 down, and paste this with **Cmd+V**:

```
  .------.
  | hi v |\
  |  ^_^ | \
  '------'  >
 (__[==]__) v
```

4. Open **Window → History**.

## Known limitations (not bugs)

- **A turn makes art wider or narrower,** because cells are about twice as tall as they're wide. Step 5b.2's turn keeps the look.
- **Brackets, letters, digits and marks such as `=` stay as they are in a turn,** since no character looks like them on its side.
- **Cells turned past the edge of the canvas** come back while they still float, but are lost once the move ends, as with the Move tool.
- **Placeholders:** the names, the keys, and everything under "Flip and turn" in `docs/TEMPORARY-UI.md`.

## Tests

### T1: Flipping left to right

This checks that characters are mirrored, not only moved.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **M**, then **1**, and drag a selection round the whole drawing | It's selected |
| 2 | Press **Shift+H** | The drawing is mirrored: the slashes lean the other way and are on the left, `>` is `<`, and the round brackets still close round the box |
| 3 | Look at the text | `ih` and `v` are in mirrored order, but still the same letters |
| 4 | Press **Shift+H** again | Exactly the drawing you started with |
| 5 | Look at the History window | Two steps, both named **Flip Left to Right** |

### T2: Flipping upside down

This checks the corners, the `v` and the underscores.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | With the same selection, press **Shift+V** | The box still has `.` at its top corners and `'` at its bottom ones |
| 2 | Look at the lone `v` under the `>` in the original | It's now a `^`. So is the `v` in the box, and the `^`s in the face are `v`s |
| 3 | Look at the underscores | Each run of `_` is one row higher than the rest of its row, where there was room, so it looks like the line it was. The selection is one row taller |
| 4 | Press **Shift+V** again | Exactly the drawing you started with, and the selection as it was |

### T3: Turning

This checks that turning back always gives the art back.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Choose **Edit → Rotate 90° Right Mathematically** | The drawing and its selection turn clockwise about their middle. `-` and `\|` have traded places, and the box still has all four corners right |
| 2 | Choose it three more times | After the last one, exactly the drawing you started with |
| 3 | Choose **Rotate 90° Left Mathematically**, then **Rotate 90° Right Mathematically** | The same |
| 4 | Choose **Rotate 90° Right Mathematically**, then drag the turned cells across the canvas with the Move tool (**V**) | They move as usual, and what they pass over isn't harmed |
| 5 | Press **Cmd+Z** a few times | Each drag, flip and turn is undone on its own |

### T4: Nothing selected

This checks that the whole layer is used when nothing is selected.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Cmd+D** to deselect, then **Shift+H** | The drawing jumps to the other side of the canvas, mirrored. Still nothing is selected |
| 2 | Choose **Edit → Rotate 90° Right Mathematically** | The whole canvas turns. It no longer fits, so it's selected, and its top and bottom are off the canvas |
| 3 | Choose **Rotate 90° Left Mathematically** | Everything is back |

### T5: Keys and the menu

This checks when the keys work.

**Also on Windows:** Later, because the menu is in the window there

| # | Do this | Expected result |
|---|---|---|
| 1 | Open the **Edit** menu | The two flips are near the bottom, with the perceptual and the mathematical rotations, right and left, below them |
| 2 | Press **T**, click on the canvas and type a capital H, V, R and L | They're typed. Nothing flips |
| 3 | Choose **Edit → Flip Left to Right** while the caret still shows | It flips |
| 4 | Press **B** to get a brush, select nothing or something, and press **Shift+H** | It flips, and you're still on the brush |
| 5 | Lock the layer in the Layers window and open the **Edit** menu | The flips and turns are greyed out, and the keys do nothing |

### T6: Unicode characters

This checks the swaps beyond ASCII.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document with **Unicode** characters. With the Rectangle tool (**U**, then **3**), draw a few boxes in **Box**, **Heavy box** and **Double box**, one with **Rounded corners** | Boxes |
| 2 | Select them all, press **Shift+H** and **Shift+V**, then choose **Rotate 90° Right Mathematically** and **Left** | They're still whole boxes after each, corners included |
| 3 | Press **T**, click on the canvas and paste `▌▀▘◀↑`. Select it, then flip it and turn its cells | Half blocks, corners and arrows turn along |
| 4 | Do the same with `\_/`, and flip it upside down | `/‾\`, in the same row |

## Worth poking at (optional)

### P1: Color

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | In an **RGB** document, paint text and backgrounds in a few colors, then flip and turn | Colors stay with their characters |

### P2: Odd selections

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Select a shape with the Lasso and turn it | The outline turns with the cells, and what was outside it doesn't change |
| 2 | Press **Shift+H** in the middle of a drag with the Move tool | Nothing, until you let go |
