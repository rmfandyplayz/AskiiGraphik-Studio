<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5.8b: Gradient colours and midpoints, manual test

**Build:** the commit that adds this file
**Test on:** Windows, plus macOS for the tests marked "Also on macOS: Yes" (Linux is covered by CI only)
**Time needed:** about 35 min

## What changed

The **Gradient** tool can now do colours: the text's, the background's or both, with or without characters of its own. Each node has a colour swatch for each, and clicking one makes the **Color** and **Swatches** windows change that node instead of FG and BG. In ANSI documents, a **Dither** button mixes two colours cell by cell.

**Ctrl+click** (Cmd+click on a Mac) on the line between two nodes places a **midpoint**, which says where the gradient is halfway from one to the other.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Start a new document of about 60 × 25 cells, with **Colors** set to **RGB (any color)**, and fit it in the window. Most tests use this one. T5 asks for another.
3. Open **Window → Color**, **Window → Swatches** and **Window → History**. Color and Swatches aren't in the default layout, so they're probably closed.
4. Click the **FG** swatch on the Colors toolbar, then **Bright Yellow** in the Swatches window (their names are in the tooltips). Click the **BG** swatch, then **Blue**.
5. In these tests:
   - the **line**, the **nodes** and the **end nodes** are as in step 5.8a: the thin line you place, the round markers on it, and the first and last of them;
   - a **midpoint** is the small diamond on the line between two nodes;
   - **FG color** and **BG color** are buttons in Tool Options while no node is selected, and swatches there while one is. The **FG** and **BG** swatches are the ones on the Colors toolbar.

## Known limitations (not bugs)

- **Text can disappear into the background** partway along when both have gradients whose colours cross. With the first gradient's colours it happens halfway.
- **A node added in a dithered part takes the nearer of the two colours,** so the mix around it changes. With RGB colours, adding a node changes nothing.
- **Clicking a node's swatch doesn't open the Color or Swatches window,** just as clicking FG or BG doesn't.
- **The last gradient's colours are forgotten when the app closes.**
- **Placeholders:** the swatches' look, the midpoint's look, the options' names and the first gradient's colours. See `docs/TEMPORARY-UI.md`, "The Gradient tool".

## Tests

### T1: The options

This checks that Tool Options shows the colour options only where they do something.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Click the canvas once, then press **G** | Tool Options has four buttons, **Text** (down), **Text density**, **FG color** and **BG color**, then the **Ramp** dropdown |
| 2 | Click **BG color**, then click **Text** | **BG color** goes down. Then **Text density** and **Ramp** go away, and **Text**, **FG color** and **BG color** are left |
| 3 | Click **BG color** again | It goes up, and a warning says "Turn on Text, FG color or BG color to draw a gradient". Clicking the canvas places nothing |
| 4 | Make a new document with **Colors** set to **Monochrome (no colors)**, then press **G** | Only **Text** is left, and the warning says "Turn on Text to draw a gradient" |
| 5 | Turn **Text** back on, then go back to an RGB document as in Setup | **Text**, **Text density**, **FG color**, **BG color** and **Ramp** again |

### T2: A gradient of background colour

This checks the blend between two colours, with no characters.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **G**, turn **Text** off and **BG color** on, and place a gradient from left to right | The whole canvas goes smoothly from blue on the left to yellow on the right. There are no characters, and no dark or grey band halfway |
| 2 | Drag the right end node down a few rows | The colours turn with the line, live |
| 3 | Press **Enter**, then **Ctrl+Z** | One **Gradient** step, and undoing it empties the canvas |

### T3: A gradient of text colour

This checks colouring art that's already there, and then characters and both colours at once.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Cover about half of the canvas with the Brush (**B**) | Some art, in yellow on blue |
| 2 | Press **G**, turn **BG color** off and **FG color** on (with **Text** still off), and place a gradient from left to right across the art | Only the art's characters change colour, from yellow on the left to blue on the right, where they fade into their blue backgrounds. They stay the same characters, their backgrounds stay, and empty cells stay empty |
| 3 | Press **Esc**, turn **Text** and **BG color** on too, and place the same gradient | Every cell has a character and a background. The text goes from yellow to blue and the background from blue to yellow, so the text disappears halfway |
| 4 | Press **Esc** | The art is back as it was |

### T4: A node's own colours

This checks that a node's swatch takes the place of FG and BG in the colour windows, and gives them back.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Turn **Text** and **FG color** off, so only **BG color** is on. Place a gradient from left to right, then click the left node | Tool Options shows only **BG color**, now a swatch in the node's blue |
| 2 | Look at the Colors toolbar, then click the node's swatch | The swatch looks pressed. On the Colors toolbar, the swatch that was chosen still looks chosen, but darker. The Color and Swatches windows now say "Changes BG color in Tool Options" |
| 3 | Click **Red** in the Swatches window | The left side of the gradient turns red, and so does the node's swatch. FG and BG keep their colours |
| 4 | In the Color window, drag around in the big square, then let go | The gradient follows while you drag. FG and BG keep their colours |
| 5 | Press **Ctrl+Z** once, then again | First it goes back to red, however far you dragged, then to blue |
| 6 | Click the right node, then click **Green** in the Swatches window | The node's swatch is still pressed, and now the right side turns green |
| 7 | Click the node's swatch again | It's no longer pressed, the Colors toolbar's swatch is no longer dark, and the windows say "Changes the FG color" or "Changes the BG color" again |
| 8 | Click the node's swatch once more, then click **FG** on the Colors toolbar | FG is chosen and not dark, and the node's swatch is no longer pressed |
| 9 | Click the node's swatch once more, then click the canvas away from the line | No node is selected, Tool Options shows the buttons again, and FG is no longer dark |

### T5: ANSI colours and Dither

This checks the mix of two colours when there's nothing in between them.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Enter**. Make a new 60 × 25 document with **Colors** set to **ANSI (the 16 standard colors)**, and press **G** | With **BG color** on, Tool Options ends with a **Dither** button, down |
| 2 | Place a gradient from left to right | One colour goes over into the other through a regular pattern of cells, with more and more of the second one |
| 3 | Drag an end node around | The pattern follows, and stays regular |
| 4 | Click the canvas away from the line, then click **Dither** | It goes up, and the gradient is now two flat colours with a straight edge halfway |
| 5 | Click **Dither** again, then turn **Text** and **FG color** on | The pattern is back, with characters on it. Each cell has its text and its background from the same side, so the text can be read everywhere |

### T6: Midpoints

This checks placing, moving and removing the diamond that says where halfway is.

**Also on macOS:** Yes, because it's Cmd+click there. Use Cmd wherever this says Ctrl

| # | Do this | Expected result |
|---|---|---|
| 1 | Press **Enter** and go back to an RGB document. Press **G**, turn on only **Text** and **BG color**, and place a gradient from left to right, about 40 cells long | Two nodes and an even gradient |
| 2 | Hold **Ctrl** and click the line about a quarter of the way along | A small diamond appears there, and no node. The gradient is now halfway at the diamond: it changes quickly before it and slowly after it, for the characters and the colours alike |
| 3 | Without **Ctrl**, drag the diamond to the right | It slides along the line, and the gradient follows. It stops just short of the nodes |
| 4 | Hold **Ctrl** and click the line somewhere else | The same diamond moves there. There's still only one |
| 5 | Without **Ctrl**, click the line between the diamond and the right node | A node appears and the gradient doesn't change. There's now a diamond on each side of it |
| 6 | Right-click that node | It goes away, and the one diamond is back where it was |
| 7 | Move the pointer onto the diamond (it fills in) and press **Backspace** | The diamond goes away, and the gradient is even again |
| 8 | Press **Ctrl+Z** a few times, then **Ctrl+Y** (Cmd+Shift+Z) as often | Each change above is undone and redone on its own |
| 9 | Right-click the diamond, if there's one, or place one and right-click it | It goes away |

### T7: The next gradient

This checks that a new gradient starts with the last one's colours.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Select the left node, click its **BG color** swatch, and choose **Magenta**. Press **Enter** | One **Gradient** step |
| 2 | Place another gradient somewhere else | It starts with magenta again, not with the BG colour. It has no midpoint |

## Worth poking at (optional)

### P1: A node with no colour

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Over some art with coloured backgrounds, place a gradient with only **BG color** on. Select the right node, click its swatch, and click **None** in the Swatches window | The gradient fades out to the right cell by cell, in a regular pattern, until only your art's own backgrounds are left |

### P2: Speed in a Release build

Rider and `dotnet run` start a Debug build, which works out gradients about six times slower than the Release build people will get. This checks how the slow drag from 5.8a's P1 feels there. A Release build has no Debug menu, so there's no frame rate to read: go by feel.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | In the usual Debug build, open the tall sample document from 5.8a's P1 and save it as a file. Close the app | A saved copy of the sample |
| 2 | Run `dotnet run -c Release --project src/AskiiArt.App` from the repo root, and open the file | The sample, with no **Debug** menu |
| 3 | Place a gradient from the top edge to the bottom one, and drag an end node around quickly | Clearly smoother than in 5.8a's test |
