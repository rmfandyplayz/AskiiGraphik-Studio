<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Steps 5.7b and 5.9: Table changes and the Line Brush, manual test

**Build:** the commit that adds this file
**Test on:** macOS. The tests marked "Also on Windows: Later" are worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 25 min

## What changed

**The Line Brush** is the last tool of the Brush group: **B**, then **5**. It draws lines by hand in the characters the Line tool uses, such as `-`, `|`, `/` and `\`. **Pixel perfect** makes them step diagonally instead of in little L shapes.

**Tables** changed after your tests of 5.7: dragging an empty cell moves the whole table, **Cmd** + click adds and removes dividers, and **Columns** and **Rows** are text boxes with up and down buttons.

**A bug is fixed:** the sub-toolbar no longer comes back too small when the window is closed and opened again from the Dock.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Start a new document of about 60 × 25 cells with **Unicode** characters and **Colors** set to **RGB (any color)**, and fit it in the window.
3. Open **Window → Characters** and **Window → History**.
4. In these tests:
   - the **sub-toolbar** is the small toolbar with the tools of the chosen group;
   - a **divider** is a line inside a table, and an **edge** is one of the four sides of its border.

## Known limitations (not bugs)

- **The last few characters of a line can still change while you draw.** They're chosen by the way the line runs over a few cells, and the next cells aren't known yet.
- **No box-drawing styles in the Line Brush.** It shares its **Style** with the Line tool, which has none either.
- **Right-clicking a divider, or Backspace on it, still removes it,** besides Cmd + click.
- **Placeholders:** the names, the options' order, and everything under "The Line Brush" and "Number boxes" in `docs/TEMPORARY-UI.md`.

## Tests

### T1: The sub-toolbar after closing the window

This checks the bug you found: the sub-toolbar's size after the window is closed and opened again.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **M**, so that the sub-toolbar shows the selection tools | All five tools are in it |
| 2 | Close the window with the red button (not Cmd+Q), then click the app in the Dock | The window comes back, and the sub-toolbar is as big as before, with all five tools in it |
| 3 | Drag the Tools toolbar to the left or right side of the window, so that it's vertical, and do step 2 again | The same |

### T2: Moving a whole table

This checks dragging a table by one of its cells.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document as in Setup. Press **U**, then **5**, and drag a table about 30 × 12 | A table of 3 × 3 with a ring on each corner |
| 2 | Move the pointer over an empty cell of the table, then over its lines | A hand over the cells, arrows with a bar over the dividers, and two arrowheads over the edges and corners |
| 3 | Press in an empty cell and drag | The whole table moves with the pointer, dividers and all, and the pointer stays a hand |
| 4 | Drag it partly off the canvas, let go, and drag it back | The part that was off the canvas is still there |
| 5 | Drag it with **Shift** held | It only moves straight across, or straight up and down |
| 6 | Press **Cmd+Z** | The last move is undone, in one go |

### T3: Adding and removing dividers with Cmd

This checks that only Cmd + click adds and removes dividers, and that dragging an edge never does.

**Also on Windows:** Later, because the key is Ctrl there

| # | Do this | Expected result |
|---|---|---|
| 1 | Click the table's top edge, without holding anything | Nothing changes |
| 2 | Hold **Cmd** and move the pointer along the top edge | A faded line shows where a new divider would go. Let go of Cmd and it goes away |
| 3 | **Cmd** + click there | A new column starts there, and **Columns** goes up by 1 |
| 4 | **Cmd** + click the left edge | A new row, and **Rows** goes up by 1 |
| 5 | Hold **Cmd** and point at a divider, then click | A faded line shows along it. The click takes it away, and the number goes down by 1 |
| 6 | Hold **Cmd**, press in an empty cell and drag | Nothing moves |
| 7 | Drag the right edge outwards | The table gets wider, and no divider is added |

### T4: The Columns and Rows boxes

This checks typing, the buttons and scrolling.

**Also on Windows:** Later, because mice and touchpads scroll differently there

| # | Do this | Expected result |
|---|---|---|
| 1 | Click the up button in the **Columns** box, then the down button | One more column, then one fewer. The columns are about as wide as each other again |
| 2 | Click in the box, type `5` and press **Return** | The table changes to 5 columns when you press Return, not before. It stays editable |
| 3 | Type `9` in the box and press **Esc** | The box goes back to 5, and the table stays as it was |
| 4 | Type `30` and press **Return** | As many columns as fit, and the box shows how many that is |
| 5 | Put the pointer on the **Rows** box and scroll slowly, up and down | The number goes up and down by 1 at a time, and the table follows |
| 6 | Press **Cmd+Z** | The whole last scroll is undone in one go |
| 7 | Zoom in until the canvas can scroll. Scroll the canvas, and move the pointer onto the **Rows** box without stopping | The number doesn't change |
| 8 | Stop for a second, then scroll with the pointer on the box | Now it changes |

### T5: Drawing with the Line Brush

This checks that lines drawn by hand look like the Line tool's.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document as in Setup. Press **B**, then **5** | The sub-toolbar has a fifth tool, **Line Brush**, and it's chosen. Tool Options shows **Style**, **Pixel perfect** (on), **Include joins** and **Character**, and no size |
| 2 | With **Style** on **Standard**, draw a line straight across by hand, without trying to be very steady | Mostly `-`. A small wobble doesn't add slashes |
| 3 | Draw lines straight down and along both diagonals | `\|`, `\` and `/` |
| 4 | Draw a big circle, slowly, then another one fast | Both follow the pointer with no gaps, and the characters lean the way the line runs |
| 5 | Draw a wave in **Standard by step**, then in **Precise** | Standard by step has a slash at every step. Precise looks the smoothest, with characters such as `_`, `.` and `` ` `` |
| 6 | Click once without moving | One character |

### T6: Pixel perfect

This checks the rule you described: no cell of a line has a neighbour beside it and another above or below it.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Click `#` in the Characters window | **Style** turns to **Single character**, and the Line Brush is still chosen |
| 2 | With **Pixel perfect** on, draw some slow curves and slopes | The `#`s touch side by side, one above the other, or corner to corner, but a line never turns in an L |
| 3 | Turn **Pixel perfect** off and draw the same | Now there are L shapes in the slopes |
| 4 | Turn it on again. Draw a short flat line, let go, and draw a second line down from right below its end | The first line keeps all its `#`s, though the two make an L together |
| 5 | Type a few words with the Text tool (**T**), then draw a slope across them with the Line Brush, slowly | Letters next to the line stay as they were, also where the line was for a moment before its corner was taken out |
| 6 | *Added 2026-12-23, after the fix.* Choose **Precise** and draw slopes, some steep and some nearly flat, slowly and fast. Do it with **Pixel perfect** on, then off | No `/` in a line that goes down to the right, no `\` in one that goes up to the right, and no `-` where the line runs along the top or the bottom of a cell. A very shaky line can still have one now and then |

### T7: Joins, undo and picking

This checks what the Line Brush shares with the other tools.

**Also on Windows:** Later, because the keys are Ctrl and Alt there

| # | Do this | Expected result |
|---|---|---|
| 1 | Set **Style** to **Standard**. Draw a flat line, turn **Include joins** on, and draw a line down across it | A `+` where they cross |
| 2 | Turn **Include joins** off and cross the flat line again | The new line cuts through, with no `+` |
| 3 | Press **Cmd+Z** | The whole last line goes away, as one **Paint** step |
| 4 | Start another line and press **Esc** before letting go | The line goes away, and what was under it is back |
| 5 | Choose another **FG** color, then **Option** + click a character on the canvas | The **FG** color is the clicked character's again. Nothing is drawn |
| 6 | Select a rectangle (**M**, then **1**) and draw a line across it with the Line Brush | Only the part inside the selection is drawn |

## Worth poking at (optional)

### P1: Sharp turns without Pixel perfect

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | In **Standard**, with **Pixel perfect** off, draw a flat line and turn sharply down without letting go | Usually a `+` at the turn, as at a rectangle's corner |

### P2: A line that crosses itself

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Turn **Include joins** on and draw a loop that crosses its own line | A `+` where a flat part and an upright part cross |

### P3: Numbers that aren't

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Choose the Table tool, type `abc` in **Columns** and press **Return** | The box goes back to the number it had |
