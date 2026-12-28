<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5b.2b: Turned shading, and turning in any tool, manual test

**Build:** the commit that adds this file
**Test on:** macOS. The test marked "Also on Windows: Later" is worth a look there after 2027-01-10 (Linux is covered by CI only)
**Time needed:** about 10 min

## What changed

This fixes what failed in [step 5b.2's test](step-5b.2-turn-that-keeps-the-look.md), T3 and T4.

- **Turned shading** is drawn again by how dark it is and which way its characters lean, so a dab of the Brush stays round.
- **Turning again and again** goes on from the original art in every tool, so nothing wears away and the selection doesn't grow.
- **New names:** the turn that keeps the look (Shift+R and L) is **Rotate 90° Right Perceptually** and **Left**. The one that moves each cell is **Rotate 90° Right Mathematically** and **Left**.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Make a new document of 80 × 40 cells with **ASCII only** characters, in the default font (JetBrains Mono).
3. Open **Window → History**.

## Known limitations (not bugs)

- **A turned dab isn't perfectly even.** It uses only the characters it had, and those don't lean every way.
- **A new start after a change:** once you draw something, select something else, or drag the cells after switching tools, the next turn starts from what's on the canvas then. An already turned drawing gets a little rougher that way.
- **Small line drawings,** such as a cat's face, still come out rough, as in step 5b.2.
- **Placeholders:** the keys, and everything under "Flip and turn" in `docs/TEMPORARY-UI.md`.

## Tests

### T1: Turned shading

This checks that shading keeps its shape and its tones.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | With the Brush (**B**), click once with a soft tip of size 10 or so. Select the dab (**M**, then **1**) and press **Shift+R** | Still round, darkest in the middle and fading towards the edge, without gaps or loose characters around it |
| 2 | Look at its characters | Only ones that were in the dab before |
| 3 | Press **Shift+R** three more times | Exactly the dab you started with |
| 4 | Do the same with dabs of other sizes, a few strokes, and the Brush's other ramps | The same shapes on their sides, with about the same tones |

### T2: Turning with other tools

This checks what went wrong before: art wearing away while a tool that doesn't move cells is in use.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Draw two or three things close together, such as a box, some text and a dab. Select one of them closely, press **B** and then **Shift+R** eight times | It turns with the brush still in hand. After the fourth and the eighth turn, everything is exactly as it was, and so is the size of the selection |
| 2 | Look at what's next to it while you turn | It may be covered for a moment, but it's never turned, and it comes back |
| 3 | Press **Shift+R** once, choose the Hand tool, **Shift+R**, **M** (Rectangle Select), **Shift+R**, **I** (Eyedropper), **Shift+R** | Exactly what you started with. Switching tools changes nothing |
| 4 | Press **Cmd+Z** until the turns are gone, and **Shift+Cmd+Z** until they're back | Each turn is a step of its own |
| 5 | Press **Shift+R** once, draw a stroke over the turned art, then press **Shift+R** again | The stroke turns with the rest, since the turn starts from what's there now |

### T3: Your own art

This is T6 of step 5b.2, which you left out because of the bugs.

**Also on Windows:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Turn a few drawings of your own, big and small | Note which come out well and which don't. The ones that don't are worth sending, as text if you can, since they can be added to the comparison sheets |

### T4: The new names

This checks the menu and the history.

**Also on Windows:** Later, because the menu is in the window there

| # | Do this | Expected result |
|---|---|---|
| 1 | Open the **Edit** menu | At the bottom: the two flips, **Rotate 90° Right Perceptually** and **Left**, then **Rotate 90° Right Mathematically** and **Left** |
| 2 | Use each of them on a drawing and look at the History window | **Rotate Right Perceptually**, **Rotate Left Perceptually**, **Rotate Right Mathematically** and **Rotate Left Mathematically** |
