<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5b.3b: Rotating with the Move tool, manual test

**Build:** the newest commit
**Test on:** macOS. The test marked "Also on Windows: Later" is worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 15 min

## What changed

- **The Move tool rotates to any angle.** Its box has a round knob on a line, off the middle of the top edge. Drag it round the box.
- **The box stays tilted with the art,** so the square handles still scale along the art's own sides.
- **Text has a choice:** it stays upright and whole, or its letters follow the angle.
- **Shift+R and Shift+L keep words readable now.** Two turns used to leave them backwards ("olleh").

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Make a new document of 80 × 40 cells, with **Unicode** characters and **RGB** colors, in the default font (JetBrains Mono).
3. Open **Window → History**.
4. With the Rectangle tool, draw a box about 24 × 8 cells in the middle of the canvas. Type `hello there` in it and make a small dab with the Brush beside the words. The tests call this "the art".
5. Select it right along the box's edges (**M**, then **1**), and press **V**.

## Known limitations (not bugs)

- **Lines at odd angles look rough,** since each cell holds one whole character. 90° and 45° look best.
- **Upright text can stick out of a tilted box,** or cover its sides, where it has no room.
- **Text that follows a steep angle gets longer,** since each letter needs a row of its own, and can run over the box's sides.
- **Words written downwards** aren't recognised as text. Turning one can double its letters.
- **Placeholders:** how the knob looks, the hand pointer over it, and everything under "Rotating with the Move tool" in `docs/TEMPORARY-UI.md`.

## Tests

### T1: Dragging the knob

This checks that the art turns with the pointer and keeps its look.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Look at the box round the art | A line sticks up from the middle of its top edge, with a small round knob at its end |
| 2 | Move the pointer over the knob | It's filled in, and the pointer is a hand |
| 3 | Drag the knob slowly to the right and down, round the box | The art turns about its middle, following the pointer. The box, its handles and the knob tilt with it |
| 4 | Look at the status bar while dragging | **Angle** and the degrees. It goes away when you let go |
| 5 | Look at the lines, the dab and the words at a few angles | The box's sides stay joined, the dab stays round, and the words stay level and whole. Note anything that comes out badly |
| 6 | Zoom in and out | The line to the knob is as long on screen as before |

### T2: The keys

This checks the steps of 15° and 45°, and the mathematical turn.

**Also on Windows:** Later, because Cmd and Option are Ctrl and Alt there, and Alt also opens the menu bar

| # | Do this | Expected result |
|---|---|---|
| 1 | Drag the knob with **Shift** held | The angle goes in steps of 15: 0, 15, 30 and so on |
| 2 | Drag it with **Cmd** held | Steps of 45 |
| 3 | Hold **Cmd** and drag to 45°, then press **Option** as well | The box changes from one that looks turned by 45° to a slanted one, whose long sides go down one row for each column. The status bar still says 45°, and the knob can be a little off the pointer |
| 4 | Let go of the keys, without moving the pointer | The art changes at once, back to the angle the pointer is at |

### T3: Steps, and back to the original

This checks that rotating never wears the art away.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Rotate the art several times by different angles, then hold **Shift** and drag back to 0° | Exactly the art you started with |
| 2 | Look at History | One **Rotate** step for each drag |
| 3 | Press **Cmd+Z** a few times, then **Shift+Cmd+Z** | One drag at a time. The box tilts back and forth with the art |
| 4 | Start a drag, and press **Esc** before letting go | The art goes back to how that drag found it. Earlier drags stay |
| 5 | Rotate to 90° with **Cmd** held, look closely, then undo and press **Shift+R** | The same art both times |
| 6 | Rotate it, press **B** for the Brush, then **V** | The box is still tilted. Dragging back to 0° gives the original |

### T4: The tilted box

This checks moving, scaling and flipping art that's tilted.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Rotate the art to about 30°, then drag it from inside | It moves, and the tilted box goes along |
| 2 | Drag the square in the middle of a side | Only that side moves, along the tilt. The angle stays |
| 3 | Drag a corner with **Shift** held | The art keeps its proportions and its angle |
| 4 | Press **Shift+R** | It turns by another 90°, and the box is as tilted as before |
| 5 | Press **Shift+H** | The art is mirrored, and the box leans the other way |
| 6 | Press **Enter**, then select the art again and press **V** | The box is upright again, round the selection |

### T5: Text

This checks both choices for text.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Type `hello there` somewhere empty, select it, press **V**, and look at the Tool Options toolbar | **Rotated Text**, set to **Keep Upright** |
| 2 | Drag the knob to 30° | The words stay level and whole. The selection still holds all of them |
| 3 | Undo, choose **Follow Angle**, and drag to 30° | The letters go down to the right in steps, each one upright |
| 4 | Drag on to 90° | They read downwards, one letter per row |
| 5 | Drag back to 0° | `hello there` again, exactly |
| 6 | Choose **Keep Upright**, and press **Shift+R** twice | The words are still readable, not backwards |
| 7 | Choose **Follow Angle**, press **Enter**, select the words again, press **B** for the Brush, then **Shift+R** | They read downwards: the choice counts in other tools too |

### T6: Nothing selected, and locked layers

This checks the knob without a selection.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Cmd+D** (Deselect), then **V** | The knob is above the middle of the canvas's top edge |
| 2 | Drag it a little | The whole layer turns. What goes past the canvas's edges is out of sight, and comes back when you turn it back |
| 3 | Undo, and lock the layer in the Layers window | The knob and the handles are gone. They come back when you unlock it |
