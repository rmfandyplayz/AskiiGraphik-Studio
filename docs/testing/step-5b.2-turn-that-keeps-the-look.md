<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5b.2: The turn that keeps the look, manual test

**Build:** the commit that adds this file
**Test on:** macOS. The tests marked "Also on Windows: Later" are worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 15 min

## What changed

**Rotate 90° Right Perceptually** (Shift+R) and **Rotate 90° Left Perceptually** (Shift+L) draw the art again with other characters, so that it has the same shape on its side. Before this, turning made it much taller or wider, since cells are about twice as tall as they're wide. That older turn is still in the Edit menu, as **Rotate 90° Right Mathematically** and **Left**.

Free Transform (step 5b.3) will use the same code for any angle and size.

**Tested on 2026-12-27:** T1, T2, T5 and T7 passed. T3 and T4 failed and were fixed in step 5b.2b, whose [test](step-5b.2b-turned-shading-and-any-tool.md) has them again, with T6.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Make a new document of 80 × 40 cells with **ASCII only** characters, in the default font (JetBrains Mono).
3. Open **Window → History**.

To put in a drawing below, press **T**, click near the middle of the canvas and press **Cmd+V**. To select it, press **M**, then **1**, and drag round it closely.

## Known limitations (not bugs)

- **Small drawings come out rough** when each character is a detail of its own, such as a cat's face. They need touching up by hand.
- **Text stays upright,** since no character looks like a letter on its side. Where it's wider than the box it's in after the turn, it covers the box's sides.
- **Brackets and marks such as `=`** stay as they are.
- **Cells turned past the edge of the canvas** come back while they still float, but are lost once the move ends.
- **Placeholders:** the names, the keys, and everything under "Flip and turn" in `docs/TEMPORARY-UI.md`.

## Tests

### T1: A diagram

This checks that boxes, arrows and words stay clean.

**Also on Windows:** No

```
.----------.      .-------.
|  Start   |----->|  End  |
'----------'      '-------'
```

| # | Do this | Expected result |
|---|---|---|
| 1 | Paste the diagram, select it and press **Shift+R** | The boxes are one above the other, with the arrow pointing down with a `v`. Their corners are whole |
| 2 | Look at the words | "Start" and "End" are upright. "Start" covers the sides of its box, since it's as wide as the box now |
| 3 | Look at the size | Each box looks about as long and as wide as it was, only on its side |
| 4 | Press **Shift+R** three more times | After the last one, exactly the diagram you started with |
| 5 | Look at the History window | Four steps named **Rotate Right Perceptually** |

### T2: A drawing with slopes

This checks lines that change direction.

**Also on Windows:** No

```
     /\
    /  \
   /    \
  /______\
  |  __  |
  | |  | |
  |_|__|_|
```

| # | Do this | Expected result |
|---|---|---|
| 1 | Paste the house on an empty part of the canvas, select it and press **Shift+R** | The house lies on its side with its roof pointing right. The roof's slopes are made of characters such as `` ` `` `"` `-` and `_`, without gaps |
| 2 | Press **Shift+R** again | The house is upside down |
| 3 | Press **Shift+L** twice | Exactly the house you started with |
| 4 | Choose **Edit → Rotate 90° Right Mathematically** | The older turn: much taller and thinner |
| 5 | Press **Shift+R** three times | Exactly the house you started with |

### T3: Shading

This checks that tones keep their characters.

**Also on Windows:** No

```
    .:-==-:.
  .-+*####*+-.
 .=*#%@@@@%#*=.
 :+#%@@@@@@%#+:
 .=*#%@@@@%#*=.
  .-+*####*+-.
    .:-==-:.
```

| # | Do this | Expected result |
|---|---|---|
| 1 | Paste the ball, select it and press **Shift+R** | Still a ball, about as wide and tall as before, dark in the middle and light at the edge, with only the characters it had |
| 2 | Draw something with the Brush (**B**), select it and press **Shift+R** | The same shape on its side, with the same tones |

### T4: Going on from a turn

This checks that a turn works with moves, flips and undo.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Select the ball or the house, press **V** and **Shift+R**, then drag it over other art | It moves as usual, and what it passes over isn't harmed |
| 2 | Press **Shift+H** | The turned drawing is mirrored, and keeps its size |
| 3 | Press **Cmd+Z** three times | The flip, the drag and the turn are undone one by one |
| 4 | Press **B**, then **Shift+R** | It turns with the brush still in hand |

### T5: Unicode boxes and color

This checks box-drawing characters and colors.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new **RGB** document with **Unicode** characters. With the Rectangle tool (**U**, then **3**), draw boxes in **Box**, **Heavy box** and **Double box**, each in another color | Boxes |
| 2 | Select them all and press **Shift+R** | Whole boxes in the same styles and colors, on their sides |
| 3 | Draw a table with the Table tool, select it and press **Shift+R** | Still a whole table, with rows for columns |

### T6: Your own art

This is the one that matters most: how good does it look?

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Turn a few drawings of your own, big and small | Note which come out well and which don't. The ones that don't are worth sending, since they can be added to the comparison sheets |

### T7: The menu

This checks where the commands are.

**Also on Windows:** Later, because the menu is in the window there

| # | Do this | Expected result |
|---|---|---|
| 1 | Open the **Edit** menu | At the bottom: the two flips, **Rotate 90° Right Perceptually** and **Left**, then **Rotate 90° Right Mathematically** and **Left** |
