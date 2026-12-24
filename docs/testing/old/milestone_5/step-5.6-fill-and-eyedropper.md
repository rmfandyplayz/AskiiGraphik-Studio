<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Step 5.6: Fill and the Eyedropper, manual test

**Build:** the commit that adds this file
**Test on:** Windows, plus macOS for the tests marked "Also on macOS: Yes" (Linux is covered by CI only)
**Time needed:** about 30 min

## What changed

**Fill** (**G**) fills an area with one click: with a character, the FG colour, the BG colour, or any mix of them. It decides which cells belong to the area as the Magic Wand does. The Gradient is now second in the same group, so it's **G** and then **2**.

The **Eyedropper** (**I**) picks a character or a colour up from the canvas. The keys you hold say which.

The Magic Wand has a new choice under **Match**, **Same Cell**, which Fill starts with.

## Setup

1. From the repo root, run `dotnet run --project src/AskiiArt.App` (or use the AskiiArt.App run configuration in Rider).
2. Start a new document of about 60 × 25 cells, with **Colors** set to **RGB (any color)**, and fit it in the window.
3. Open **Window → Characters**, **Window → Swatches** and **Window → History**.
4. Set **FG** to **Bright Red** and **BG** to **None**: click the swatch on the Colors toolbar, then the colour in the Swatches window (their names are in the tooltips).
5. In these tests:
   - the **closed shape** is a rectangle drawn with the Rectangle tool (**U**, then **3**) somewhere in the middle of the canvas, about 20 × 8 cells, with its Fill option on **None**;
   - the **character's box** is the small square in Tool Options that shows the character in use, such as `#`.

## Known limitations (not bugs)

- **"Character" is in Fill's Tool Options twice:** the button that turns it on or off, and the character's box further along.
- **Area, Sample, Match and Tolerance** may be off the end of the Tool Options toolbar in a narrow window. Scroll the toolbar to reach them.
- **The Eyedropper's button** is at the end of the Tools toolbar, which may need scrolling too.
- **The pointer stays the normal arrow** for both tools.
- **The Wand still shows Tolerance with Same Cell and Same Glyph,** where it does nothing. Fill hides it there.
- **Placeholders:** the names, the options' order and the warnings. See `docs/TEMPORARY-UI.md`, "Fill and the Eyedropper".

## Tests

### T1: Filling an area

This checks that one click fills a closed-in area, and that it's one step.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Draw the closed shape, then press **G** | The sub-toolbar shows **Fill** (chosen) and **Gradient**. Tool Options has **Character** and **FG color** (both down), **BG color** (up), the character's box, **Area**, **Sample** and **Match**, which says **Same Cell** |
| 2 | Press the mouse button on an empty cell inside the shape, and hold it | The inside fills with the box's character, in red, before you let go |
| 3 | Let go | It stays. History has one new step, **Fill** |
| 4 | Press **Ctrl+Z**, then click outside the shape | The inside is empty again. Then everything outside the shape fills, and the inside stays empty |
| 5 | Press **Ctrl+Z**. Press the mouse button inside the shape, and press **Esc** before letting go | The fill goes away, and History has no new step. Fill is still the tool |
| 6 | Press **2**, then **1** | The Gradient, then Fill again |

### T2: What it fills with

This checks the three buttons, alone and together.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Set **BG** to **Blue**. Turn **Character** and **FG color** off and **BG color** on, and click inside the shape | The character's box goes away. The inside gets a blue background and no characters |
| 2 | Set **FG** to **Bright Yellow**. Turn **BG color** off and **FG color** on, and click the shape's outline | The joined cells of the outline that have the same character turn yellow. They keep their characters |
| 3 | Click **FG color** so that nothing is down | A warning says "Turn on Character, FG color or BG color to fill", and clicking the canvas does nothing |
| 4 | Click a character in the Characters window | **Character** goes down, the box shows that character, and Fill is still the tool |
| 5 | Turn all three on, and click inside the shape | The inside gets that character, in yellow on blue |
| 6 | Set **BG** to **None**, leave only **BG color** on, and click inside the shape again | The blue goes away. The characters stay |

### T3: Which cells match

This checks Area and Match, and that Fill's choices are its own.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document as in Setup. With the Character Brush (**B**, then **4**) and the character `a`, paint two separate blobs. Set **FG** to another colour and paint a third blob of `a` | Three blobs, two in the same colour |
| 2 | Press **G**, click `#` in the Characters window, turn off everything but **Character**, and click the first blob | Only that blob turns to `#` |
| 3 | Press **Ctrl+Z**, set **Area** to **Global**, and click the first blob | Both blobs of that colour turn to `#`, and the third stays |
| 4 | Press **Ctrl+Z**, set **Match** to **Same Glyph**, and click the first blob | All three turn to `#`, each in its own colour |
| 5 | Press **M**, then **5** for the Magic Wand, and look at its options | **Area** and **Match** are what they were for the Wand before. Its **Match** list starts with **Same Cell** |
| 6 | Set the Wand's **Area** to **Global** and **Match** to **Same Cell**, and click the first blob | The first two blobs are selected, and the third isn't |

### T4: Dragging for the tolerance

This checks that a drag before letting go takes in more cells or fewer.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document as in Setup. Press **G**, then **2**, and with only **Text** on, place a gradient from left to right. Press **Enter** | Characters from dark to light |
| 2 | Press **1** for Fill. Turn on only **BG color**, with a BG colour you can see, and set **Match** to **Lightness** | A **Tolerance** slider appears at the end of Tool Options |
| 3 | Press the mouse button in the middle of the gradient, then drag right and left without letting go | Dragging right takes in more of the gradient on both sides, and dragging left takes in less. The slider follows |
| 4 | Let go | One **Fill** step |
| 5 | Press the mouse button again, drag, and press **Esc** before letting go | The fill goes away, and the slider goes back to where it was before the press |
| 6 | Set **Match** to **Same Cell** | The **Tolerance** slider goes away, and dragging after a press changes nothing |

### T5: Filling a selection

This checks that Fill stays inside the selection.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document as in Setup. Select a rectangle (**M**, then **1**), then press **G**, turn **Character** on, and click inside the selection | Only the selection fills |
| 2 | Click outside the selection | Nothing happens, and History has no new step |
| 3 | Press **Ctrl+Z** to empty the canvas. Select two separate rectangles (hold **Shift** for the second), and click in one of them with Fill | With **Area** on **Contiguous**, only that one fills |
| 4 | Press **Ctrl+Z**, set **Area** to **Global**, and click in one again | Both fill, and nothing outside them does |

### T6: The Eyedropper

This checks what each key picks.

**Also on macOS:** Yes, because the keys are Option and Cmd there. Use Cmd wherever this says Ctrl, and Option wherever it says Alt

| # | Do this | Expected result |
|---|---|---|
| 1 | Paint some `A` in red on blue and some `%` in yellow on green. Then set **FG** to **Bright White** and **BG** to **Black**, and press **I** | Tool Options shows only the character's box |
| 2 | Click an `A` | The box shows `A`. FG and BG stay as they were |
| 3 | Hold **Shift** and click a `%` | Only FG changes, to yellow |
| 4 | Hold **Ctrl** and click an `A` | Only BG changes, to blue |
| 5 | Hold **Alt** and click a `%` | The box shows `%`, FG is yellow and BG is green |
| 6 | Press the mouse button on an `A` and drag to a `%`, then let go | The box follows the pointer, and stays on `%` |
| 7 | Click an empty cell | Nothing changes |
| 8 | Press **B**, then **4**, and paint | The Character Brush paints `%` in yellow on green |
| 9 | Press **G**, and Alt+click an `A` | Nothing is filled. The box, FG and BG are the `A`'s |
| 10 | Look at History | The picks made no steps |

### T7: Other kinds of document

This checks the options without colours, and a character that the document can't hold.

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Make a new document with **Colors** set to **Monochrome (no colors)**, and press **G** | No **FG color** or **BG color** buttons |
| 2 | Turn **Character** off | A warning says "Turn on Character to fill" |
| 3 | Choose `█` in the Characters window, then turn on **Document → ASCII Only** | A warning says "This character needs a Unicode document", and clicking fills nothing |

## Worth poking at (optional)

### P1: More than one layer

**Also on macOS:** No

| # | Do this | Expected result |
|---|---|---|
| 1 | Draw the closed shape in a new document, then make a new layer in the Layers window | The new layer is chosen and empty |
| 2 | With Fill, and **Area** on **Contiguous**, **Sample** on **Active Layer** and **Match** on **Same Cell**, click inside the shape | The whole canvas fills, since the shape isn't on this layer |
| 3 | Press **Ctrl+Z**, set **Sample** to **Visible Layers**, and click inside the shape | Only the inside fills, on the new layer |
| 4 | Lock the new layer and click with Fill, then pick with the Eyedropper | Nothing is filled, and the Eyedropper still picks |
