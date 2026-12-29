<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5b.3a: Scaling with the Move tool, manual test

**Build:** the newest commit
**Test on:** macOS. The test marked "Also on Windows: Later" is worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 15 min, or 3 min for what's left (see T8)

## What changed

- **The Move tool scales.** Its box has square handles at the corners and edges. Drag one to make the art larger or smaller.
- **Art is drawn again at its new size:** lines stay one character thin, shading keeps its tones, and text keeps its size unless you choose otherwise.
- **Fixed after your testing:** text no longer sticks out of a box that's too narrow for it. It's cut off at the end instead, and comes back when the box gets wider.
- **The group is called Transform.** Rotate, Scale, Skew, Distort and Perspective have buttons there already, but they're disabled.
- **Three fixes that also change the perceptual rotations** from step 5b.2: short lines such as a lone `-` no longer vanish, a background colour stays with the text on it, and a word that touches some shading keeps its letters.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Make a new document of 80 × 40 cells, with **Unicode** characters and **RGB** colors, in the default font (JetBrains Mono).
3. Open **Window → History**.
4. With the Rectangle tool, draw a box about 20 × 8 cells near the middle, and type a word or two in it. Beside it, make a dab with the Brush and a small drawing of your own. The tests call this "the art".

## Known limitations (not bugs)

- **No rotate handle yet.** It comes with step 5b.3b.
- **Small drawings** where each character is a detail of its own, such as a cat's face, come out rough when scaled.
- **Zoomed in with nothing selected,** the handles can be out of view, since they're on the canvas's corners and edges.
- **Placeholders:** how the handles look, the disabled buttons, and everything under "Scaling with the Move tool" in `docs/TEMPORARY-UI.md`.

## Tests

### T1: The Transform group

This checks the group's new name and the buttons for the tools to come.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Look at the Tools toolbar | **Transform** is where Move was |
| 2 | Press **V** | The Move tool, and a small toolbar with **Move**, **Rotate**, **Scale**, **Skew**, **Distort** and **Perspective**. All but Move are greyed out |
| 3 | Click a greyed-out button, and press **2** to **6** | Nothing happens |
| 4 | Open the **Tools** menu | Move is there. The five others aren't |

### T2: Dragging the handles

This checks that the art follows the box and keeps its look.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Select the box you drew, right along its edges (**M**, then **1**), and press **V** | Eight small squares, at the corners and in the middle of the edges |
| 2 | Move the pointer over them | The square under the pointer changes, and the pointer shows which way it resizes |
| 3 | Drag the bottom right corner out and in, slowly | The size changes a whole cell at a time. The box stays closed and along the selection's edges, with lines one character thin. The words keep their size and stay in place inside it, as long as they have room |
| 4 | Drag the middle of an edge | Only that side moves |
| 5 | Do the same with the dab and with your own drawing | The dab keeps its shape and tones. Note anything that comes out badly |
| 6 | Drag from inside the selection, away from the handles | The art moves, as before |
| 7 | Paste the text box from under this table, select it along its edges, and drag its right edge inwards, slowly | The text moves along inside the box. Once it doesn't fit, it loses a character at a time from its end. It never covers the box's sides or goes past them, and the selection stays as large as the box with the handles |
| 8 | Drag the right edge back out to its old place | The whole text is back, exactly as before |
| 9 | Drag the bottom edge up until the box has no rows left inside | The text goes away with the last row, and the box's top and bottom stay whole. It comes back when you drag down again |

The text box for rows 7 to 9:

```
.----------------------------------.
|                                  |
|                                  |
|                                  |
|     text text text text text     |
|                                  |
|                                  |
|                                  |
'----------------------------------'
```

### T3: Shift, Option and flipping

This checks that the keys work as in Illustrator.

**Also on Windows:** Later, because Option is Alt there, which also opens the menu bar

| # | Do this | Expected result |
|---|---|---|
| 1 | Drag a corner with **Shift** held | The proportions stay, give or take a cell |
| 2 | Drag a corner with **Option** held | It scales about its middle, and nothing is copied |
| 3 | Hold both | Both at once |
| 4 | Press and let go of the keys while dragging, without moving the pointer | The art changes at once |
| 5 | Drag the right edge past the left one | The art is mirrored on the other side, with characters such as `/` and `\` swapped |

### T4: Steps, and back to the original

This checks that scaling never wears the art away.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Scale the art several times, much smaller and larger, then back to the exact size it had | Exactly the art you started with |
| 2 | Look at History | One **Scale** step for each drag |
| 3 | Press **Cmd+Z** a few times, then **Shift+Cmd+Z** | One drag at a time |
| 4 | Start a drag, and press **Esc** before letting go | The art goes back to how that drag found it. Earlier drags stay |
| 5 | Make it much smaller, press **B** for the Brush, then **V**, and drag it back to its old size | Exactly the original, though you used another tool in between |
| 6 | Scale it over other art, then make it smaller again | The other art comes back |
| 7 | Scale it, then press **Shift+R** four times | It turns at its new size and ends as it was before the turns |
| 8 | Press **Enter** | The art stays as it is and nothing is selected, so the handles move out to the canvas's edges |

### T5: Text that grows

This checks the option for repeating characters.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Type `hi`, select a few cells around it, press **V**, and look at the Tool Options toolbar | **Scaled Text**, set to **Keep Size** |
| 2 | Drag a corner until the selection is twice as wide and tall | `hi` keeps its size |
| 3 | Undo, choose **Repeat Characters**, and drag to the same size | `hhii` on two rows |
| 4 | Drag back to the old size | `hi` again |

### T6: Nothing selected

This checks scaling the whole layer.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Cmd+D** (Deselect), then **V** | A faint line round the whole canvas, with the handles on it |
| 2 | Drag a corner inwards | Everything on the active layer gets smaller, and is selected |
| 3 | Undo, lock the layer in the Layers window | The handles are gone. They come back when you unlock it |

### T7: Backgrounds, short lines and labels

This checks the three fixes, which count for rotations too.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Type a word with a background colour, and paint a patch of background without characters beside it with the BG Brush. Select both and scale them | The word keeps its background right behind it. The patch grows and shrinks with the selection |
| 2 | Undo, and press **Shift+R** | The same: the word's background stays behind the word |
| 3 | Type `-`, `--` and `---` a few cells apart. Select each on its own and press **Shift+R** | Each is still there, as an upright line |
| 4 | Make a dab with the Brush, and type a word right above it so that only its last letter or two touch the dab. Select both, scale them smaller and larger, then press **Shift+R** | The word is whole each time |

### T8: Tests to revisit

| Step | Test | Where | Why |
|---|---|---|---|
| 5b.3a, this doc | T2 rows 3 and 7 to 9 | macOS | Row 3 failed: text stuck out of a narrow box. Fixed since. Everything else here passed, and so did [step 5b.2b](step-5b.2b-turned-shading-and-any-tool.md) |
