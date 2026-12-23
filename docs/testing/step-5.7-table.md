<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5.7: Table, manual test

> **Changed on 2026-12-23, after these tests passed (step 5.7b):** dividers are now added and removed with **Cmd** (Ctrl on Windows) held, dragging a cell moves the whole table, and Columns and Rows are text boxes instead of sliders. So T2 step 7, T3 and T4 step 3 below no longer match the app. [Step 5.9's test doc](step-5.9-line-brush.md) has their replacements.

**Build:** the commit that adds this file
**Test on:** macOS. The tests marked "Also on Windows: Later" are worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 25 min

## What changed

The **Table** tool is the last of the shape tools: **U**, then **5**. Drag out a table, and it stays editable until you press **Return**: you can drag its lines, add and remove them, resize it, and change how many columns and rows it has.

Its lines always join each other, in every style, and the lines inside can have a different style from the border.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Start a new document of about 60 × 25 cells with **Unicode** characters and **Colors** set to **RGB (any color)**, and fit it in the window.
3. Open **Window → Characters**, **Window → Swatches** and **Window → History**.
4. Press **U**, then **5**. In Tool Options, set **Style** to **Standard** and **Fill** to **None**, and turn **Include joins** and **Rounded corners** off. The Rectangle shares the last three, so they may be on from earlier.
5. In these tests:
   - a **divider** is a line inside the table, between two columns or two rows;
   - an **edge** is one of the four sides of its border;
   - a **new table** means pressing **Return** to finish the last one, emptying the canvas with **Cmd+Z** if it's in the way, and dragging a box about 30 cells wide and 12 tall.

## Known limitations (not bugs)

- **You can't type in the cells with this tool.** Press **T** for the Text tool once the table is done.
- **No merged cells, no shaded header row, and no moving a whole table** while it's edited. They're in `docs/TEMPORARY-UI.md` as ideas.
- **A finished table is plain characters.** It can't be edited as a table again, except by undoing it and drawing another.
- **The pointer stays the normal arrow,** over dividers and corners too.
- **Columns and Rows are 30 at most.**
- **Box lines may have small gaps or look uneven,** as the Rectangle's do, since the font has no box-drawing characters.
- **Placeholders:** the names, the options' order, and the rings and lines on the canvas. See `docs/TEMPORARY-UI.md`, "The Table tool".

## Tests

### T1: Placing a table

This checks that a drag places a table, shaped as a rectangle is.

**Also on Windows:** Later, because the keys are Ctrl and Alt there

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **V**, then **U**, then **5** | The sub-toolbar shows **Line, Curve, Rectangle, Ellipse** and **Table**, with Table chosen. Tool Options shows **Style**, **Columns** (3), **Rows** (3), **Include joins**, **Fill** and **Rounded corners** |
| 2 | Press the mouse button near the top left of the canvas and drag a box about 30 × 12, without letting go | A table of 3 × 3 in `-`, `\|` and `+` follows the pointer, all its columns about as wide as each other |
| 3 | Let go | The table stays, with a small ring on each corner |
| 4 | Press **Return** | The rings go away. History has one new step, **Table** |
| 5 | Press **Cmd+Z**, then drag another one. While dragging, hold **Shift**, let it go, and hold **Option** | With Shift the table looks square on screen. With Option it grows from where you started, in every direction |
| 6 | Press **Esc** before letting go of the mouse | The table goes away, and History has no new step. Table is still the tool |
| 7 | Click once, without dragging | Nothing is drawn |

### T2: Moving its lines

This checks dragging dividers, edges and corners.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Place a new table, and move the pointer over its lines without pressing | A line shows along the divider under the pointer. On a corner, the ring gets a dot |
| 2 | Drag an upright divider left and right | It follows the pointer, and stops one empty cell before the line next to it. The other lines stay |
| 3 | Drag a flat divider up and down | The same |
| 4 | Drag the right edge outwards, then inwards as far as it goes | The table gets wider and narrower, and the dividers spread with it. It stops when every column is one cell wide |
| 5 | Drag a corner | The table changes both ways at once |
| 6 | Drag a corner with **Shift** held | The table looks square on screen |
| 7 | Press in the middle of a cell and drag, then do the same beside the table | Nothing happens |

### T3: Adding and removing dividers

This checks clicking an edge, and the two ways of removing a divider.

**Also on Windows:** Later, because the key is Backspace there

| # | Do this | Expected result |
|---|---|---|
| 1 | Place a new table. Move the pointer along the top edge, without pressing | A faded line shows where a new divider would go. It goes away right beside a line, where none fits, and the edge is marked instead |
| 2 | Click the top edge where the faded line shows | A new column starts there, and **Columns** in Tool Options says 4 |
| 3 | Click the left edge where a faded line shows | A new row, and **Rows** says 4 |
| 4 | Right-click a divider, away from where it crosses another | It goes away, and the number goes down |
| 5 | Put the pointer on another divider and press **delete** | It goes away too |
| 6 | Right-click an edge, then put the pointer in an empty cell and press **delete** | Nothing happens either time |

### T4: Columns and Rows

This checks the two numbers, before a table is placed and after.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Return** to finish the last table. Set **Columns** to 5 and **Rows** to 2, and drag a new table | It has 5 columns and 2 rows |
| 2 | Drag one of its dividers somewhere uneven, then set **Columns** to 4 | Four columns, all about as wide as each other again. The rows stay |
| 3 | Drag the **Columns** slider all the way to the right | The table gets as many columns as fit, one empty cell each, and the number goes back to how many that is |
| 4 | Press **Cmd+Z** once | The whole slider drag is undone in one go, back to 4 columns |
| 5 | Press **Return**, and drag another table about as wide | It starts with the number of columns that fitted in step 3 |

### T5: Styles, and dividers of their own style

This checks that the lines join in every style.

**Also on Windows:** Later, because the fonts that the box lines come from are different there

| # | Do this | Expected result |
|---|---|---|
| 1 | Set **Columns** and **Rows** to 3 and place a new table. Without pressing Return, set **Style** to **Box**, then **Heavy box**, then **Double box** | The table changes at once each time, and its lines join everywhere: `├` `┼` `┬` in Box, `┣` `╋` `┳` in Heavy box, `╠` `╬` `╦` in Double box |
| 2 | Look at Tool Options | A **Dividers** list is beside Style, on **Same as border**. **Rounded corners** is gone, since heavy and double lines have none |
| 3 | Still in Double box, set **Dividers** to **Box** | The border stays double and the dividers are thin. They still join it, as `╤` and `╟` |
| 4 | Set **Style** to **Heavy box** and open **Dividers** | The list has only **Same as border** and **Box**: no characters join heavy lines with double ones |
| 5 | Set **Style** to **Box**, and try each choice in **Dividers** | A thin border with heavy dividers, then with double ones, joined either way |
| 6 | Click `#` in the Characters window | **Style** turns to **Single character**, and the whole table is drawn in `#`. Table is still the tool |
| 7 | Press **Return** | One **Table** step in History, with all of these changes in it |

### T6: What it shares with the Rectangle

This checks Rounded corners, Fill and Include joins.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Set **Style** to **Standard** and place a new table. Turn **Rounded corners** on | The four corners of the table turn to `.` at the top and `'` at the bottom. The `+` inside stay |
| 2 | Set **Style** to **Box** | The corners are round: `╭ ╮ ╰ ╯` |
| 3 | Set **Fill** to **Character** | Every cell fills with the character in the **Character** box, and the lines stay |
| 4 | Give **BG** a colour you can see, and set **Fill** to **Background** | The cells get that colour, and so do the lines. The characters in them are gone |
| 5 | Set **Fill** to **None**, set **BG** to **None** and press **Return**. Empty the canvas and turn **Rounded corners** off, then draw a long flat line across it with the Rectangle (**3**) in the Box style, one row tall | A line of `─` |
| 6 | Press **5**, turn **Include joins** on, and place a table over the line, so that the line runs through its cells and out on both sides | The table's upright lines join it: `┼` where they cross, instead of cutting it |
| 7 | Turn **Include joins** off | The table's lines cut through the old line, without joining it |

### T7: Undo, Esc and finishing

This checks that every change can be undone while the table is edited, and what ends it.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Place a new table. Drag a divider, add one, and remove another | History says **Table** once |
| 2 | Press **Cmd+Z** three times, then **Cmd+Shift+Z** three times | Each change is taken back, one at a time, and then done again |
| 3 | Press **Esc** | The table goes away |
| 4 | Press **Cmd+Z** | It comes back, with its rings, and can still be edited |
| 5 | Press **B** for the Brush | The table is finished and stays, as one **Table** step |
| 6 | Press **Cmd+Z** | The whole table goes away |

## Worth poking at (optional)

### P1: An ASCII-only document

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document as in Setup. Choose **Style** **Double box** and **Dividers** **Box**, then turn on **Document → ASCII Only** | A warning says the box styles need a Unicode document, and the Dividers list is gone |
| 2 | Drag out a table | It's drawn in `-`, `\|` and `+` |

### P2: Selections and the canvas's edge

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Select a rectangle (**M**, then **1**), then drag a table that's partly outside it | Only the part inside the selection is drawn. The rings show the whole table |
| 2 | Press **Return**, then deselect. Drag a table past the edge of the canvas | Only the part on the canvas is drawn, and you can still drag the corner that's off it |

### P3: Zoomed far out

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Place a table, zoom out until a cell is only a few pixels wide, and drag a divider | It can still be taken hold of, from a little way off |
