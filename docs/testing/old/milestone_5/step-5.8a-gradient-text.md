<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5.8a: Gradient of text, manual test

**Build:** the commit that adds this file
**Test on:** Windows, plus macOS for the tests marked "Also on macOS: Yes" (Linux is covered by CI only)
**Time needed:** about 35 min

## What changed

There's a new **Gradient** tool on **G**. You place a line on the canvas, and the canvas (or the selection) fills with characters going from dark at one end of the line to light at the other. You can add points along the line, and give each one its own character and its own strength. **Ctrl+Z** and redo go through every change you make, and **Enter** turns the whole gradient into one step.

Colours come in the next step, 5.8b, as does Ctrl+click for midpoints.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Start a new document of about 60 × 25 cells, and fit it in the window.
3. Open **Window → History** and **Window → Characters** if they aren't open already.
4. In these tests:
   - the **line** is the thin line between the points you place;
   - a **node** is one of the round markers on that line: a ring, a ring with a dot in it while the pointer is on it, or filled in while it's **selected**;
   - an **end node** is the first or last one on the line, and a **middle node** is any between them.

## Known limitations (not bugs)

- **Text only.** The gradient's characters are in the current FG and BG colours. Gradients of colour are 5.8b.
- **A finished gradient can't be edited.** It's ordinary cells after Enter.
- **The last gradient's ends are forgotten when the app closes.**
- **Clicking a character with no node selected switches to the Character Brush,** as it does from most tools, and that finishes the gradient.
- **Placeholders:** the nodes' look, the options' names and their defaults. See `docs/TEMPORARY-UI.md`, "The Gradient tool".

## Tests

### T1: The tool and its options

This checks where the tool sits, and that Tool Options shows only the options that do something.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Click the canvas once, then press **G** | The Tools toolbar's last button, **Gradient**, is chosen. The **Tools** menu also lists **Gradient**, last |
| 2 | Look at Tool Options | Two buttons, **Text** (down) and **Text density** (up), then a **Ramp** dropdown on **Standard** |
| 3 | Click **Text density** | It goes down, and a **Fade to** dropdown appears before **Ramp**, on **Art underneath**. Its other choice is **Empty** |
| 4 | Click **Text** | Only **Text** is left, with the warning "Turn on Text to draw a gradient". Clicking the canvas places nothing |
| 5 | Click **Text** again, then **Text density** | Back to **Text**, **Text density** and **Ramp**, with **Text density** up |

### T2: Placing a gradient

This checks both ways of placing one, and that it ends as one step.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Click a cell near the left edge | A node appears there. Nothing is drawn yet |
| 2 | Move the pointer to the right without clicking | A line follows the pointer, and the whole canvas fills with characters from dark (`@`) to light (`.`) along it |
| 3 | Click a cell near the right edge | A second node, and the gradient stops following the pointer. Left of the first node it's all `@`, and right of the second all `.` |
| 4 | Look at the History window | One **Gradient** step |
| 5 | Press **Enter** | The line and nodes go away and the characters stay. Still one **Gradient** step |
| 6 | Press **Ctrl+Z** | The whole gradient goes away at once |
| 7 | Press on a cell near the top left, drag to the bottom right and let go | The same kind of gradient, running diagonally. The bands of characters run straight across the line as it looks on screen |
| 8 | Press **Esc** | The gradient goes away, and the Gradient tool is still chosen |

### T3: Nodes on the line

This checks adding, moving and removing nodes.

**Also on macOS:** Yes, because of the right click and the Backspace key

| # | Do this | Expected result |
|---|---|---|
| 1 | Place a gradient from left to right, about 40 cells long | Two nodes |
| 2 | Click the line halfway along | A filled-in node appears there. The characters don't change at all |
| 3 | Press on that node and drag it left, then right, moving the pointer above and below the line too | The node slides along the line and stays on it. The characters squeeze together on one side of it and spread out on the other |
| 4 | Press on the right end node and drag it to another row, then let go | The end follows the pointer from cell to cell, and the gradient turns with the line. The middle node keeps its place along the line |
| 5 | Right-click the middle node | It goes away, and the gradient is even again |
| 6 | Click the line twice, in two different places, then move the pointer onto one of the new nodes (a dot appears in it, unless it's the filled-in one) and press **Backspace** | That node goes away |
| 7 | With the pointer on empty canvas, press **Backspace** | Nothing changes |
| 8 | Right-click the left end node | It goes away, and the line now starts at the node that was next to it |
| 9 | Right-click one of the last two nodes | Nothing happens: a gradient keeps at least two |

### T4: Undo, redo and Esc while editing

This checks that every change can be undone on its own while the gradient is being edited.

**Also on macOS:** Yes, because the shortcuts are Cmd+Z and Cmd+Shift+Z there

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Esc** if a gradient is still being edited. Draw something with the Brush, then press **G** | The History window has a **Brush** step |
| 2 | Click one cell, click another, click the line between them, then drag the new node along the line | Three nodes, one of them moved |
| 3 | Press **Ctrl+Z** | The new node goes back to where you clicked |
| 4 | Press **Ctrl+Z** again, then once more | First the middle node goes away. Then the second node does, and the gradient follows the pointer again |
| 5 | Press **Ctrl+Y** (Cmd+Shift+Z) three times | The second node, the middle node and its new place come back, one at a time |
| 6 | Look at the History window | The **Brush** step and one **Gradient** step, however many changes you made |
| 7 | Press **Esc** | The gradient goes away |
| 8 | Press **Ctrl+Z** | The gradient comes back with all its nodes, still being edited |
| 9 | Press **Esc**, then press **B**, draw with the Brush, and press **Ctrl+Z** | The Brush stroke is undone, as usual. The gradient is gone for good |

### T5: A node's character

This checks choosing a node's own character, and what comes between.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **G** and place a gradient from left to right. Click the left node without moving it | The node is filled in. Tool Options now shows only **Character**, with `@` |
| 2 | Look at the Characters window | `@` is marked as chosen there |
| 3 | Click `W` in the Characters window (in **Basic Latin**) | Everything left of the node is now `W`, and so are the first cells after it. The characters in between still come from the ramp. The Gradient tool is still chosen |
| 4 | Click the line halfway, then click `O` in the Characters window | A band of `O` round that node, between the ramp's characters on each side |
| 5 | Click the canvas away from the line | No node is selected, and Tool Options shows **Text**, **Text density** and **Ramp** again |
| 6 | Change **Ramp** to another one | The characters between change to the new ramp's. `W` and `O` stay |
| 7 | Press **Ctrl+Z** twice | `O` goes back to the ramp's character, then the middle node goes away. The ramp isn't a step, so it stays as you chose it |
| 8 | Press **Enter**. Then place another gradient | It starts with `W` again: a new gradient starts with the last one's end characters |

### T6: Text density

This checks fading into the art that's there, and into nothing.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Esc**. Undo until the canvas is empty, then cover a good part of it with the Brush, at about 50% intensity | Some art to fade into |
| 2 | Press **G**, set **Ramp** back to **Standard**, turn **Text density** on, and place a gradient from left to right across the art | `@` on the left, getting lighter to the right until only your art is left |
| 3 | Click the right node | Tool Options shows **Character** and **Density**, at 0% |
| 4 | Drag the **Density** slider to about 50%, then let go | The gradient now covers the right side halfway: darker than your art, lighter than `@` |
| 5 | Drag the slider again, to about 20%, then let go. Press **Ctrl+Z** once, then again | The density goes back to about 50%, then to 0%: each drag of the slider is one step |
| 6 | Click the canvas away from the line, and change **Fade to** to **Empty** | The gradient now fades to empty cells on the right, and your art is hidden under it |
| 7 | Change it back to **Art underneath** | Your art is back |
| 8 | Press **Enter**, then **Ctrl+Z** | The gradient goes away, and your art is as it was |

### T7: A selection, and other ways of ending it

This checks where a gradient draws and when it's kept.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Select an ellipse (**M**, then **2**), press **G**, turn **Text density** off, and place a gradient from one side of the ellipse to the other | Only the selected cells are filled |
| 2 | With the pointer away from the nodes, press **Backspace** | Nothing happens: the selected cells aren't emptied |
| 3 | Press **B** for the Brush | The gradient stays, as one **Gradient** step |
| 4 | Press **G**, place another gradient, then click an older step in the History window | The line and nodes go away at once, and the canvas shows that step |
| 5 | Lock the active layer, then click the canvas with the Gradient tool | Nothing is placed |

## Worth poking at (optional)

### P1: A big canvas

Every move redraws the whole gradient, so this checks that it keeps up.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a 400 × 400 document, turn **Text density** on, place a gradient corner to corner, and drag an end node quickly | It follows the pointer without long stalls. Note the frame rate if it feels slow |

### P2: Shift and Ctrl

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Click a cell, then hold **Shift** and move the pointer nearly straight to the right | The line stays flat, as the Line tool's does |
| 2 | Place the second node, then drag an end node with **Shift** held | The line stays flat or upright |

### P3: An ASCII-only document

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | In an ASCII-only document, choose the **Blocks** ramp for the Gradient | A warning that the ramp doesn't fit, and nothing can be placed |
| 2 | Go back to **Standard**, place a gradient, select a node, and show a set with non-ASCII characters in the Characters window | Those characters are greyed out, and clicking one does nothing |
