<!-- Written by Claude (Anthropic). Claude Code updates step status; changes to scope or order need the owner's approval. -->

# Roadmap

## How this file works

- Milestones run in order. Only the current milestone is broken into steps; later milestones are listed as scopes. **Before starting a milestone, Claude Code proposes its step breakdown and the owner approves it.**
- **One step = one Claude Code session.** Each step ends with something the owner can test (or, for core-only steps, green CI plus a short check). Steps are sized to fit comfortably in one usage window.
- **Step status:** `[ ]` to do · `[~]` built and ready for the owner to test · `[x]` the owner confirmed it passes. Claude Code sets `[~]` and the owner's confirmation sets `[x]`.
- **`[VOLATILE - WINDOWS]`** after a step's name means the owner has only tested it on macOS. On Windows it has passed CI and nothing else, so if something breaks there later, look at these steps first. The owner is away from the Windows PC until 2027-01-10 (agreed 2026-12-18), so every step tested before then that changes the app gets the tag. It stays when the step shrinks to one line, and goes once the step has been tried on Windows.
- **An open step** has its scope, what the owner checks, and a note of a line or two on where it stands.
- **A done step shrinks to one line:** what it added, its ADRs and its test docs. Nothing is kept here twice: decisions are in the ADRs and the architecture docs, placeholder choices in `docs/TEMPORARY-UI.md`, and each round of testing in the step's test doc and the git history.

---

## M0: Foundation (done 2026-10-30)

- [x] **0.1 Repo scaffold.** The solution and projects, shared build settings, code style, license and the ADR process. ADRs 0001–0004 · [test doc](testing/old/milestone_0/step-0.1-repo-scaffold.md)
- [x] **0.2 CI.** Build, test and format check on Windows, macOS and Ubuntu. ADR 0005 · [test doc](testing/old/milestone_0/step-0.2-ci.md)
- [x] **0.3 App skeleton.** DI, file logging, string resources, theme tokens, the action registry, platform shortcuts and the error handler. ADRs 0006–0009 · [test doc](testing/old/milestone_0/step-0.3-app-skeleton.md)

## M1: MVP: type, undo, save (done 2026-11-01)

- [x] **1.1 Document model.** Documents, frames, layers and cells, compositing, change events, and resizing the canvas with an anchor. ADRs 0010, 0011 · [test doc](testing/old/milestone_1/step-1.1-document-model.md)
- [x] **1.2 Commands and undo.** Cell edits, composite commands, coalescing, history with a memory budget, dirty state and the layer commands. ADR 0012 · [test doc](testing/old/milestone_1/step-1.2-commands-and-undo.md)
- [x] **1.3 Fonts and glyph atlas.** Bundled fonts, cell size from font metrics, the monospace check, the rasterizer and atlas, and missing glyphs. ADRs 0013, 0014 · [test doc](testing/old/milestone_1/step-1.3-fonts-and-glyph-atlas.md)
- [x] **1.4 Canvas control.** Virtualized drawing, zoom, pan, the grid, hover, the status bar and HiDPI. ADR 0015 · [test doc](testing/old/milestone_1/step-1.4-canvas-control.md)
- [x] **1.5 Text mode.** The text tool, caret keys, typing coalesced into undo steps, and a character set per document. ADRs 0016–0018 · [test doc](testing/old/milestone_1/step-1.5-text-mode.md)
- [x] **1.6 Document actions.** New, Resize Canvas, the font picker, and placeholder menus and toolbar. ADRs 0019, 0020 · [test doc](testing/old/milestone_1/step-1.6-document-actions.md)
- [x] **1.7 Saving and opening.** `.asciiart` and `.asciiartz`, atomic saves, format migrations and unsaved-changes prompts. ADR 0021 · [test doc](testing/old/milestone_1/step-1.7-saving-and-opening.md)
- [x] **1.8 Output and macOS windows.** Copy as Text, Export .txt, and the app outliving its window on a Mac. ADRs 0022–0024 · [test doc](testing/old/milestone_1/step-1.8-output-and-macos-windows.md)

## M2: Shell and layers (done 2026-11-13)

- [x] **2.1 Dock shell.** The canvas under see-through windows, the safe area, the settings file, a saved layout and the Window menu. Its last checks moved into 2.5. ADRs 0025–0027, 0029 (all but 0026 since superseded) · [test doc](testing/old/milestone_2/step-2.1-dock-shell.md)
- [x] **2.2 History panel.** Named undo steps; clicking one jumps there. ADR 0028 · [test doc](testing/old/milestone_2/step-2.2-history-panel.md)
- [x] **2.3 Layers panel.** The active layer and every layer operation, with a Layer menu. ADRs 0030, 0031 · [test doc](testing/old/milestone_2/step-2.3-layers-panel.md)
- [x] **2.4 Space option and hard eraser.** Spaces as empty per layer, tool switching, and a 1-cell eraser. ADR 0033 · [test doc](testing/old/milestone_2/step-2.4-space-option-and-eraser.md)
- [x] **2.4b Remembered font files.** Fonts loaded from a file survive a restart. ADR 0034 · [test doc](testing/old/milestone_2/step-2.4b-remembered-fonts.md)
- **2.5 Docking pass.** Our own docking system replaced the Dock library. Spec: `docs/architecture/docking.md`, ADR 0035.
  - [x] **2.5a Spec.** `docs/architecture/docking.md` and this split. No code.
  - [x] **2.5b Replace Dock.** The `AskiiArt.Docking` project, the default layout, the Window menu, a saved layout, the safe area and click-through. [test doc](testing/old/milestone_2/step-2.5b-replace-dock.md)
  - [x] **2.5c Toolbars.** Floating, dragging with zones and a live preview, Horizontal and Vertical, fades and grips. [test doc](testing/old/milestone_2/step-2.5c-toolbars.md)
  - [x] **2.5d Sub-toolbars.** One at a time, with a Debug sample. [test doc](testing/old/milestone_2/step-2.5d-sub-toolbars.md), [follow-ups](testing/old/milestone_2/step-2.5d-hidden-toolbars.md)
  - [x] **2.5e Widgets and floating windows.** Stacks, title-only windows, hover buttons and menus, dragging, resizing, floating and the edge strip. [test doc](testing/old/milestone_2/step-2.5e-widgets-and-floating-windows.md), [follow-ups](testing/old/milestone_2/step-2.5e-window-follow-ups.md)
  - [x] **2.5f Docks.** Columns, tabs, and converting between docks and widgets. [test doc](testing/old/milestone_2/step-2.5f-docks.md)
  - [x] **2.5g Opening rules and polish.** Where new windows go, the drop marker, too-small windows, and 2.1's last checks. [test doc](testing/old/milestone_2/step-2.5g-opening-rules-and-polish.md), [follow-ups](testing/old/milestone_2/step-2.5g-follow-ups.md)

## M2b: Colour (done 2026-11-16)

Added after 2.3's testing (ADR 0032), before M3 so every tool from then on writes colour. Later milestones keep their numbers.

- [x] **2b.1 Colour model.** Text and background colours per cell, the colour mode and its conversion, backgrounds composited on their own, and file format version 2. ADRs 0036, 0037 · [test doc](testing/old/milestone_2b/step-2b.1-colour-model.md)
- [x] **2b.2 Colour on the canvas.** Each cell's colours drawn in the same batched glyph draw, a Debug colour sample, and box and block characters fitted to the cell so they join without seams. ADRs 0038, 0039 · [test doc](testing/old/milestone_2b/step-2b.2-colour-on-the-canvas.md)
- [x] **2b.2b Frame-rate readout.** Debug → Show Frame Rate: the average, the 1% low and the slowest draw at the right of the status bar. ADR 0040 · [test doc](testing/old/milestone_2b/step-2b.2b-frame-rate-readout.md)
- [x] **2b.3a Hand tool and colours.** A Hand tool (V) that Esc switches to, the New dialog's colour choice, colour modes in the Document menu, the FG and BG colours (X swaps them, D resets them), the text tool writing them, the Brush Options toolbar, and the Color and Swatches windows. ADRs 0041, 0042 · [test doc](testing/old/milestone_2b/step-2b.3a-hand-tool-and-colours.md), [follow-ups](testing/old/milestone_2b/step-2b.3a-follow-ups.md)
- [x] **2b.3b Brush.** A colour Brush (B) with FG and BG brushes (1 and 2) on its sub-toolbar, and Alt+click (Option+click) to pick a colour up from the canvas. ADR 0043 · [test doc](testing/old/milestone_2b/step-2b.3b-brush.md), [follow-ups](testing/old/milestone_2b/step-2b.3b-follow-ups.md)
- [x] **2b.4 ANSI export.** Export as ANSI and Copy as ANSI, with 16-colour or 24-bit escape codes, and Debug test samples sized for a terminal. ADR 0044 · [test doc](testing/old/milestone_2b/step-2b.4-ansi-export.md)

## M3: Ramps and brushes (done 2026-11-19)

Glyph density, ramps and their editor and files, a Brush that paints ramps, a Character Brush, the soft eraser, a Tool Options toolbar and a character picker. Steps agreed with the owner on 2026-11-16.

- [x] **3.1 Glyph density and ramps.** The ramp model, the five built-in ramps, and each character's darkness measured per font as the canvas draws it, with a Debug density sample. ADR 0045 · [test doc](testing/old/milestone_3/step-3.1-glyph-density-and-ramps.md)
- [x] **3.2 Brush sizes and shapes.** Sizes 1–100 with `[` and `]`, square or circle, Perceptual or Mathematical, an outline under the pointer, and the Tool Options toolbar built from the active tool's options as data, with floating toolbars growing from their nearest corner. ADRs 0047, 0048 · [test doc](testing/old/milestone_3/step-3.2-brush-sizes-and-shapes.md)
- [x] **3.3 The Brush paints ramps.** Tool groups, with the Brush group (Brush, FG, BG) on keys 1–3, and a soft blending Brush with Ramp, Intensity, Softness and Blend mode on Tool Options. ADR 0049 · [test doc](testing/old/milestone_3/step-3.3-the-brush-paints-ramps.md)
- [x] **3.4 Soft eraser.** The Eraser group (Eraser, Soft Eraser, BG Eraser on keys 1–3) sharing one tip, with a Soft Eraser that lightens along the Brush's ramp at least one level per stroke. ADR 0050 · [test doc](testing/old/milestone_3/step-3.4-soft-eraser.md)
- [x] **3.5 Ramp editor and ramp files.** Window → Ramps to view, edit, preview, sort, generate, add, duplicate, rename, delete, import and export `.asciiramp` files, and ramps, tool options and colours remembered between runs. Built with the .NET 11 SDK from here on. ADRs 0051, 0052 · [test doc](testing/old/milestone_3/step-3.5-ramps-window.md)
- [x] **3.6 Character Brush and character picker.** A hard-edged Character Brush on Brush key 4, and Window → Characters with Recent, the user's character sets (`.asciicharset` files) and Unicode blocks. ADR 0053 · [test doc](testing/old/milestone_3/step-3.6-character-brush.md)
- [x] **3.7 Pen pressure.** A pen's pressure scales how strongly the Brush and the Soft Eraser cover each cell, and Debug → Mouse Acts as a Pen at Half Pressure; a real tablet is checked in M10. ADR 0054 · [test doc](testing/old/milestone_3/step-3.7-pen-pressure.md)

## M4: Selection (done 2026-11-24)

The selection mask and its tools, combine modes and commands, clipping, cut, copy and paste with a floating selection, the Move tool, selections past the canvas, the PATS brush, and a view that brings pastes and arrow moves into view. Steps agreed with the owner on 2026-11-19, with follow-ups added after testing; 4.10c moved to the start of M5 on 2026-11-24.

- [x] **4.1 Selection mask, Rectangle Select, Select All and Deselect.** The mask, Rectangle Select on M with a running dashed outline, selection undo steps that don't make the document unsaved, and the selection following a canvas resize. ADRs 0055, 0057, 0058, 0059 · [test doc](testing/old/milestone_4/step-4.1-selection-mask.md) · [follow-ups](testing/old/milestone_4/step-4.1-follow-ups.md) · [follow-ups 2](testing/old/milestone_4/step-4.1-follow-ups-2.md)
- [x] **4.2 Ellipse, Lasso, Polygonal Lasso and combine modes.** The rest of the M group, with replace, add, subtract and intersect by Shift, Alt or the Mode buttons. ADR 0060 · [test doc](testing/old/milestone_4/step-4.2-selection-tools.md)
- [x] **4.2b Selection overlay.** Hatching over what isn't selected, live previews of every selection tool, coloured Subtract and Intersect, and the Polygonal Lasso's markers. ADR 0061 · [test doc](testing/old/milestone_4/step-4.2b-selection-overlay.md)
- [x] **4.2c Smooth hatching.** Hatching that glides in sub-pixel steps without flicker, at about 1% CPU when idle. ADR 0062 · [test doc](testing/old/milestone_4/step-4.2c-smooth-hatching.md)
- [x] **4.3 Magic Wand and selection commands.** The Magic Wand on W with its matching modes and tolerance, Invert, Grow, Shrink and the Select Cells commands. ADRs 0063, 0064 · [test doc](testing/old/milestone_4/step-4.3-magic-wand-and-selection-commands.md)
- [x] **4.4 Clipping and Delete.** Every tool that changes cells keeps to the selection, and Delete empties the selected cells. ADR 0065 · [test doc](testing/old/milestone_4/step-4.4-clipping-and-delete.md)
- [x] **4.5 Floating selection and the Move tool.** The Move tool on V moves the selected cells or the whole layer as a floating move, with Alt copying; the Hand tool has no letter. ADR 0066 · [test doc](testing/old/milestone_4/step-4.5-move-tool.md)
- [x] **4.6 Cut, Copy and Paste.** Cut, Copy and Paste as text for other apps and with colours for this one, a paste floating centred on the pointer. ADR 0067 · [test doc](testing/old/milestone_4/step-4.6-cut-copy-paste.md)
- [x] **4.7 The PATS brush.** The Brush and the Soft Eraser pick edge glyphs by where the tip covers each cell, with glyphs measured in 4 × 8 parts; its tests were voided and 4.10 revisited it. ADR 0068 · [test doc (voided)](testing/old/milestone_4/step-4.7-pats-brush.md)
- [x] **4.8 Move tool follow-ups.** Click to deselect, Shift and Ctrl constraints, and each drag or arrow run its own step. ADRs 0069, 0070 · [test doc](testing/old/milestone_4/step-4.8-move-tool-follow-ups.md)
- [x] **4.9 Selections past the canvas edge.** A move can take the selection past the canvas, where only its outline shows. ADR 0071 · [test doc](testing/old/milestone_4/step-4.9-selections-past-the-canvas-edge.md)
- [x] **4.9b Moving past the zone, scrolling round it, and arrows in the selection tools.** The zone became a ring the selection must touch, the view reaches and settles round it, a reduce-motion setting, and arrows moving the selection in every selection tool. ADRs 0072, 0073 · [test doc](testing/old/milestone_4/step-4.9b-moving-past-the-zone-and-arrows-in-selection-tools.md)
- [x] **4.10a PATS comparison.** Comparison sheets and a Debug-menu choice of edge-picking variants, for the owner to judge. ADR 0074 · [test doc](testing/old/milestone_4/step-4.10a-pats-comparison.md)
- [x] **4.10b Build the chosen PATS.** Edge cells judged with their neighbours, with a whole-cell fallback, as the Brush's only behaviour, and faster. ADR 0075 · [test doc](testing/old/milestone_4/step-4.10b-settled-pats.md)
- [x] **4.11 A paste brings the view to fit it.** A paste not fully in view glides the view to it, zoom and all, with the zoom locked meanwhile. ADR 0076 · [test doc](testing/old/milestone_4/step-4.11-paste-fits-the-view.md)
- [x] **4.11b Fit without zooming in, and after arrow runs.** The fit keeps the zoom when it can and never zooms in, arrow runs bring the selection into view, and a paste while the view settles no longer snaps. No test doc; the owner looked it over. ADR 0077

## M5: Drawing tools

Line, curve, rectangle (rounded or not), ellipse, box-drawing joins, fill, an eyedropper, table and gradient. Steps agreed with the owner on 2026-11-24. Each tool's exact behaviour is asked at the start of its step. Decided at the same time: the shape tools share one group on U (Line 1, Curve 2, Rectangle 3, Ellipse 4, Table 5), Fill is on G, which it shares with Gradient (2026-12-02), and the Eyedropper on I; lines and shapes keep the Move tool's Shift, Ctrl and Ctrl+Shift constraints (ADR 0069), and rectangles and ellipses the selection tools' Shift for looking square or round and Alt for drawing from the middle (ADR 0060). Left out: big text, since text from any online generator already pastes in (4.6) and too few FIGlet fonts are clearly licensed to bundle (parked as a plugin idea for M9), and a soft background eraser (parked with M8's idea for erasing text and backgrounds separately). Both are in `docs/TEMPORARY-UI.md`.

- [x] **5.1 Line characters (was 4.10c).** How lines and shape outlines choose their characters, as comparison sheets the owner judges by eye. The owner chose to offer every way, as a Style option: **Standard** (characters by direction: `- | / \ +`), **Precise** (the character whose measured ink best follows the line through each cell, such as `_ . - '` for shallow slopes) and **Single character**. The sheets show two candidates for Standard and draw lines at every angle, rectangles, ellipses and curves each way in all four bundled fonts. No tool yet: the picking code is kept for 5.2.
  - *The owner checks:* the sheets; which Standard to keep, and whether Precise needs tuning. [Test doc](testing/step-5.1-line-characters.md)
  - *Built 2026-11-24:* `LineGlyphPicker` and its paths and cells in Core, with sheets in `.local/line-sheets` from all four bundled fonts. ADR 0078.
  - *Tested 2026-11-24:* the owner found it looks good and kept both Standards as styles, with Single character sharing the Character Brush's character. Precise's two halves not always picking mirror-image characters is left for tuning once the tool is in the app (`docs/TEMPORARY-UI.md`). ADR 0079.
- [x] **5.2 Shapes group and the Line tool.** The Shapes group on U, with Line on 1: press, drag and let go, with a live preview of the real cells, one undo step, Esc cancelling, clipped to the selection, the Move tool's constraints, and the Style option from 5.1.
  - *The owner checks:* drawing lines in each style, the constraints, Esc and undo, and the shared character. [Test doc](testing/step-5.2-line-tool.md)
  - *Built 2026-11-24:* `LineTool` and the shared Style option in Core, the comparison sheets removed. ADR 0079.
  - *Tested 2026-11-25:* all passed on every platform, the extra tests too. The owner then asked for a line brush (5.9).
- [x] **5.3 Rectangle and ellipse.** Rectangle on 3, with rounded corners as an option, and Ellipse on 4: outline or filled, Shift for looking square or round, Alt from the middle.
  - *Agreed 2026-11-25:* a Fill of None, Character or Background; rounded corners as `.` and `'`; number keys as simple as works, since M8 overhauls shortcuts, so Rectangle and Ellipse are on 2 and 3 until Curve comes.
  - *The owner checks:* rectangles and ellipses in each style, rounded corners, each fill, Shift and Alt, and the shared character. [Test doc](testing/step-5.3-rectangle-and-ellipse.md)
  - *Built 2026-11-25:* `BoxShapeTool`, the Fill and Rounded corners options with a new on-or-off kind of option, and drawing shared with the Line tool. ADR 0080.
  - *Tested 2026-11-25:* all passed, the extra test too. Big Precise ellipses dragged quickly on a 400 × 400 canvas run at about 25 fps, which is left as a lead for M10.
- [x] **5.4 Box-drawing joins.** Off by default: an "Include joins" option where lines and outlines drawn in box-drawing characters join the ones already there (`┬ ┼ ╋`). In an ASCII-only document every join is `+`, and Tool Options warns that box-drawing styles are drawn in Standard there.
  - *Agreed 2026-11-25:* since no style drew box-drawing characters yet, the Style gains Box, Heavy box and Double box. A line's end joins only on its side, the new line's kind and weight decide the join, and Single character, fills and diagonals never join. Box styles in an ASCII-only document draw as Standard and warn on Tool Options now. Include joins is one toggle shared by the shape tools.
  - *The owner checks:* the box styles, joins where lines cross, end on and run along others, rectangles sharing edges, and ASCII-only documents. [Test doc](testing/step-5.4-box-drawing-joins.md)
  - *Built 2026-11-25:* the box styles in `LineGlyphPicker`, every box-drawing character's arms in `LineJoins`, and `ShapeCells.PutLine` joining for the Line, Rectangle and Ellipse tools. ADR 0081.
  - *Tested 2026-11-26:* all passed, the extra tests too, but the owner meant the box styles for the Rectangle only (5.4b), and asked that a character fill cover the lines it joins. Roboto Mono has no box-drawing characters, so drawing them ourselves is parked for M8.
- [x] **5.4b Box styles on the rectangle, and fills over joins.** Only the Rectangle has the box styles, in a Style of its own; the Line keeps the plain styles and Include joins, and the Ellipse goes back to how it was before 5.4. A rectangle filled with a character covers the old lines inside it, so they stop at its outline. No test doc; the owner looks it over. ADR 0082
- [x] **5.5 Curve.** Curve on Shapes 2.
  - *Agreed 2026-11-26:* like a pen tool, looking like the Polygonal Lasso. Clicks place smooth anchors whose handles follow their neighbours; a drag pulls out mirrored handles; Alt+click places a corner, and Alt while dragging a handle unlinks the pair. Shift keeps an anchor in line and a handle to 45°. Anchors and handles can be dragged until the curve is finished, the selected anchor's handles and the hovered one's showing at 90% and the rest at 20%. Enter, a double-click or a click on the first anchor (which closes it) finishes it, Esc throws it away and switching tools keeps it. Backspace and Ctrl+Z (Cmd+Z) take the last anchor away, in the Polygonal Lasso too. Rectangle and Ellipse move to 3 and 4.
  - *The owner checks:* placing anchors with clicks and drags, Alt and Shift, editing anchors and handles, finishing, closing and throwing away, Backspace and Ctrl+Z here and in the Polygonal Lasso, and the Style, joins and character. [Test doc](testing/step-5.5-curve.md)
  - *Built 2026-11-26:* `CurveTool` and `CurveShape` in Core, handles in the tool overlay, and Undo going to a tool that builds a shape point by point. ADR 0083.
  - *Tested 2026-12-02:* all passed on every platform, the extra tests too. The owner asked for a preview of the closed curve and a line over the characters, and found that a click in the History window left the anchors showing (5.5b).
- [x] **5.5b Curve follow-ups.** With the pointer on the first anchor, the curve shows closed, as a click there would leave it, until a drag moves the anchor. The curve's line shows over its characters at 50%. Going back in the History window takes the anchors and handles away at once. No test doc; the owner looks it over. ADR 0083
- [x] **5.8a Gradient: text.** The Gradient tool on G, ahead of 5.6 at the owner's word on 2026-12-02 (the gradient itself added on 2026-11-24, in place of big text). Nodes on a line, the text between them through a ramp, text density, and undo for every change.
  - *Agreed 2026-12-02:* a gradient fills the selection, or the whole canvas when nothing is selected, and its end nodes' values carry on past them. A click on a cell and another on a second one, or a drag between them, places two nodes with a line between, as the Polygonal Lasso's. A click on the line adds a node, which takes the values already there; Backspace on a hovered node or a right click removes it. End nodes drag anywhere, middle ones slide along the line, and the last two can't be removed. Clicking a node shows its options in Tool Options, and clicking empty canvas brings the tool's own back. Text density fades to the art already there or to empty cells, chosen in a dropdown. Every change is its own undo and redo step while editing, and Enter makes the gradient one History step. Esc takes it away and Ctrl+Z brings it back, until something else changes. Switching tools keeps it. A new gradient's ends are the last one's. The Characters window sets the selected node's character. The Ramp is a choice of its own, with the Brush's ramps for now and room for gradient ramps.
  - *The owner checks:* placing a gradient by clicks and by a drag, adding, moving and removing nodes, undo, redo and Esc while editing, a node's character, text density and what it fades to, and a selection. [Test doc](testing/step-5.8a-gradient-text.md)
  - *Built 2026-12-02:* `GradientTool`, `Gradient` and `GradientFill` in Core, tools that say which options to show and can take Redo and right clicks, and the Characters window setting a node's character. ADR 0084.
  - *Tested 2026-12-02:* all passed on every platform, the extra tests too. Dragging the ends about on the tall sample document ran at about 22 fps, 12 at its 1% lows, which is left as a lead for M10.
- [x] **5.8b Gradient: colours and midpoints.** Text and background colours, alone or with the text: a node's swatches override the FG and BG ones, which show darkened, and the colour wheel and swatches then change the node's. A perceptual blend in RGB documents, and with the 16 ANSI colours a Dither button, on by default. Ctrl+click (Cmd+click) on the line between two nodes places a midpoint, as Illustrator's, for how the gradient passes between them.
  - *Agreed 2026-12-02:* text and background colours work alone or with the text. Background colour fills every cell, and text colour only the cells that have a character. Without Dither, ANSI colours change in hard bands. Monochrome documents don't show the colour options. The first gradient goes from the text colour to the BG colour, and later ones start with the last one's ends. Every change is an undo step, as in 5.8a.
  - *The owner checks:* the options in each kind of document, gradients of background and text colour, a node's swatches in place of FG and BG, Dither in an ANSI document, midpoints, and the next gradient's colours. [Test doc](testing/step-5.8b-gradient-colours-and-midpoints.md)
  - *Built 2026-12-02:* `GradientColors`, `OklabColor`, `DitherPattern` and `MidpointCurve` in Core, colour options for tools, and the colour windows changing a tool's own colour. The first background gradient goes from the BG colour to the FG colour, the opposite way to the text. ADR 0085.
  - *Tested 2026-12-11:* all passed, the extra test of a node with no colour too. The owner skipped trying the speed in a Release build, since speed is left for M10.
- [x] **5.6 Fill and the Eyedropper.** Fill on G, reusing the Magic Wand's flood fill, contiguous or global. The Eyedropper on I, like Illustrator's, with modifiers choosing what it copies: a click the character, Alt everything (as Alt+click in the brushes does), Ctrl (Cmd) only the background colour, Shift only the text colour.
  - *Agreed 2026-12-11:* Fill puts down a character, the FG colour and the BG colour, in any mix, with a button for each. It has the Wand's Area, Sample, Match and Tolerance with values of its own, and both tools get a Same Cell match, Fill's default. Pressing shows the fill, dragging sideways changes the tolerance, letting go makes one step and Esc cancels. The Eyedropper picks what the canvas shows, keeps picking while dragged and stays chosen, and the picked character is the one the Character Brush, the Line and shape tools and Fill share. Fill is on 1 and Gradient on 2 in the group on G. Alt+click with Fill picks up everything.
  - *The owner checks:* each button alone and together, the area and the matches, a drag with a tolerance, the selection, and what each key picks with the Eyedropper. [Test doc](testing/step-5.6-fill-and-eyedropper.md)
  - *Built 2026-12-11:* `FillTool` and `EyedropperTool`, with the Wand's matching and the brushes' picking each moved into code that the tools share. ADR 0088. Just before it, the architecture docs were split by topic (ADR 0086) and the platform checks gathered in one place (ADR 0087).
  - *Tested 2026-12-18:* all passed on every platform, the extra test too.
- [x] **5.7 Table.** `[VOLATILE - WINDOWS]` Table on 5 in the Shapes group: a drag places a table, which stays editable until Enter, with its dividers dragged, added and removed on the canvas.
  - *Agreed 2026-12-18:* in one step. Columns and Rows in Tool Options, 3 × 3 at first, spaced evenly again when they change. Dragging a divider moves it, dragging an edge or corner resizes, clicking an edge adds a divider, and a right click or Backspace takes one away. Undo, Esc and switching tools work as in the Gradient. A Style of its own (Standard, Box, Heavy box, Double box, Single character), dividers in another style than the border apart from heavy with double, and the Rectangle's Include joins, Fill and Rounded corners. Typing in cells, merged cells and shaded header rows are left out (`docs/TEMPORARY-UI.md`).
  - *The owner checks:* placing a table, moving, adding and removing its lines, the two numbers, the styles and dividers, what it shares with the Rectangle, and undo, redo and Esc. [Test doc](testing/step-5.7-table.md)
  - *Built 2026-12-18:* `TableTool`, with the Gradient's own undo steps and live drawing moved into code that the two share. ADR 0089.
  - *Tested 2026-12-23:* all passed on macOS, the extra tests too. The owner asked for the changes in 5.7b.
- [x] **5.7b Moving tables, and number boxes.** `[VOLATILE - WINDOWS]` From the owner's testing of 5.7: dragging one of a table's cells moves all of it, with the hand pointer. Cmd+click (Ctrl+click) adds and removes dividers, so dragging an edge only resizes. Columns and Rows become text boxes with up and down buttons, which a scroll changes only when it's meant for them. Also fixes the sub-toolbar coming back too small after the window is closed and opened again from the Dock.
  - *Built 2026-12-23:* `TableAim`, `NumberBox` and `WheelOwnership`. ADR 0090. Tested together with 5.9, in its [test doc](testing/step-5.9-line-brush.md).
  - *Tested 2026-12-23:* all passed on macOS. The owner then asked for cursors that show how an edge, a corner or a divider would move, and for a drag from beside the table to move it and a click there to finish it. Both are built and need no test doc.
- [~] **5.9 Line brush.** `[VOLATILE - WINDOWS]` Added by the owner on 2026-11-25, after trying the Line tool. A brush that draws freehand lines in the line characters, as if the shape tools' outlines were drawn by hand, with the Style option and no size, intensity or softness. A **Pixel perfect** option works as Aseprite's does: among the last few cells the stroke drew, a cell with stroke cells on two sides that turn a corner (one above and one to the right, say) is taken out, so lines step diagonally instead of in L shapes. Cells drawn by earlier strokes are never changed. Last in M5, so it can use 5.4's joins. Its exact behaviour is asked at its start.
  - *The owner checks:* drawing by hand in each style, Pixel perfect on and off, joins, undo and Esc, and picking with Option+click. [Test doc](testing/step-5.9-line-brush.md)
  - *Built 2026-12-23:* `LineBrushTool` on 5 in the Brush group, sharing the Line tool's Style and Include joins. The owner left the details open, so they're placeholders in `docs/TEMPORARY-UI.md`. ADR 0091.
  - *Tested 2026-12-23:* all passed on macOS but T6, where Precise drew stray slashes and dashes on slopes. Pixel perfect kept cells that the line only touched a corner of. Fixed the same day, and T6 waits for a retest.

## M5b: Transform tools

Added by the owner on 2026-12-02. Flipping and turning a selection by 90°, with characters that have a mirrored or turned twin swapped for it (`/` and `\`, for example), then scaling, free rotation and free transform. Those last three can't just move cells, since a cell holds one whole character, so they pick new characters whose shapes match the transformed art. M5b builds that shape matcher and M6 reuses it. Its steps and exact behaviour are agreed with the owner at its start.

## M6: Image → ASCII

As described in ARCHITECTURE §17: an import dialog with a live preview, the structural matcher (from M5b) plus a fast ramp mode, dithering, and adjustable parameters. The result goes onto a new layer.

## M7: Export and import

PNG export (font, scale, padding, colors, and a transparent-background option), HTML export, text import, ANSI import, a classic `.ans` export (CP437 with a SAUCE record) for old-school ANSI art viewers, pasting text from the clipboard, and export options (line endings, trimming trailing spaces). PNG and HTML carry the document's colours (M2b).

## M8: UI Pass

Building the real UI with the owner and polishing the app until it looks professional (reshaped from Customization on 2026-11-16, ADR 0046). It opens with fixed steps for what has to exist, such as all the menus the app needs, then turns open-ended: the owner brings the UI and UX they've envisioned, one step at a time. At its start, go through the parked ideas in `docs/TEMPORARY-UI.md` with the owner. Already planned for it: how the user is warned about characters borrowed from another font (ARCHITECTURE §23), whether the Brush and the Soft Eraser round to the nearest ramp level or always move at least one (raised after 3.4's testing, `docs/TEMPORARY-UI.md`), and a toolbar customizer: a window for searching tools and dragging them anywhere, adding to toolbars or making new ones. It replaces the earlier "layout builder" idea, since the docking pass already lets everything be placed anywhere. Also our own colour picker in place of Avalonia's, laid out to grow with its window and with control over each part (decided 2026-11-15), a tool palette, a shortcut-rebinding UI, a settings window, light/dark theme switching, layout presets, and frosted glass with a progressive blur for widgets, after a trial to see what they cost (`docs/architecture/docking.md` §10).

## M9: Plugins

Added with M2b as M8b (ADR 0032), and given its own number in ADR 0046. Loading plugins, a versioned public API for tools, importers, exporters, actions and panels, a way to manage installed plugins, and a Discord ANSI message plugin built in as the API's first user. How plugins are written, what they're allowed to do and how they're licensed get decided with the owner first (ARCHITECTURE §23).

## M10: Ship-readiness

Autosave and crash recovery, recent files, checking pen pressure (3.7) on a real drawing tablet and a choice of what it controls, a notice when the open file is deleted or changed outside the app (ADR 0024), a file association for the document extension, the app icon, and an About / credits / licenses screen. A profiling pass, where the owner profiles the app on both machines and sends the results (added on 2026-11-20, after 4.2's testing). One lead to start from (added on 2026-11-21, after 4.3's testing): on a busy 500 × 500 sample, a ragged Magic Wand selection of many small pieces kept the slowest frame at about 23.5 ms while idle, probably from walking and dashing every outline edge each frame (ADR 0055), while dragging the wand's tolerance drew in 12 to 15 ms at 3.5 to 4.5% CPU. Another (added on 2026-11-23, after 4.10a's testing): the Brush with idea 3 of 4.10a and a big, fully soft tip stutters on the owner's machines. Another (added on 2026-11-21, after 4.5's testing): dragging a whole, full 500 × 500 layer with the Move tool ran at about 40 fps, its slowest frames 18 to 20 ms, at 2 to 3% GPU and 5% CPU. On a 32-thread CPU, 5% is about one thread kept busy, so the drawing is held up by one thread doing the work rather than by the machine. Another (added on 2026-11-25, after 5.3's testing): on a 400 × 400 canvas, a Precise ellipse with no fill, 50 to 275 cells across and about 100 tall, dragged quickly from side to side, ran at about 25 fps on average and 11 fps at its 1% lows, while its slowest frame drew in 1.1 ms at 3 to 3.5% CPU. That fits Precise's cost of about 33 µs a cell (ADR 0079): such an outline has about 600 cells, so each redraw spends about 20 ms picking characters before the frame is drawn. Picking each cell once per slope and offset, or only the cells that changed, would cut it. Another (added on 2026-12-02, after 5.8a's testing): dragging a gradient's ends about on the tall sample document ran at about 22 fps on average and 12 fps at its 1% lows. Working out each move takes about 55 ms in a Debug build but 8 to 10 ms in Release, so the Debug build explains most of it. The frame rate readout is in the Debug menu, which only Debug builds have, so every frame rate above was measured in one. The pass therefore starts with a way of showing the readout in a Release build, and measures these leads again there before anything is optimized. Packaging for Windows (installer or zip), macOS (an unsigned `.app` bundle, with instructions in the README) and Linux (AppImage or tarball). A release workflow that runs when a tag is pushed. A `CONTRIBUTING.md` with a walkthrough of adding a tool, and the biggest source files split, then tried by someone new to the code (added on 2026-12-18, after the owner asked how readable the code is for contributors).

---

## Parallel track: the owner's UI design

Whenever the owner delivers designs (layout, icons, text), Claude Code adds an integration step at the front of the queue.

The designs will be made in **Penpot** (decided 2026-12-02), most of them for M8. Claude Code reads them through Penpot's MCP server, which is free on design.penpot.app, so nothing needs hosting. Nothing has to be set up until there's a design to read. Then:

1. Run `claude mcp add --transport http penpot https://design.penpot.app/mcp/stream` once, then `/mcp` in Claude Code, and choose **penpot** and **Authenticate**.
2. Keep the Penpot file open in a browser tab while Claude Code works with it, connected through **MCP → Connect** in its menu.

Claude Code only reads the files, unless the owner asks it to change one.

**When the work turns mostly to UI design, remind the owner of the parked ideas in `docs/TEMPORARY-UI.md`,** the minimap in particular.

## Reserved, not planned

Per-cell alpha, text attributes (bold, underline and so on), layer opacity, blend modes, animation and wide characters. See ARCHITECTURE §18. The owner doesn't plan opacity or attributes for the base app; they and wide characters could come from plugins.
