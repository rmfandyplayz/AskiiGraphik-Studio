<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Tools

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 8. Tools

### 8.1 Shape of a tool

Tools are **Core** classes with no UI dependencies. Each has:

- **A descriptor:** a stable string id (`"askiiart.brush"`), a resource key for its localized name, an icon key and a category.
- **A group**, **options**, **input handling** and **undo steps**, as described below.
- **Constraints:** every tool respects the active selection (§10) and the active layer's lock.
- **Space:** each tool says whether Space + drag pans the canvas while it's active. Text mode doesn't, so Space types a space (ADR 0017). The Hand tool also pans with a plain left-drag.
- **Esc:** a tool uses Esc only to cancel what it's doing. Any other Esc on the canvas switches to the Hand tool, so a tool is always chosen (ADR 0041).

Tools edit through an **editing session**: the document, its undo history and the active layer. New replaces the window's session, and everything that edits the document follows the active one (ADR 0020).

Tools and their groups are registered through DI in a `ToolRegistry`, exactly the way a future plugin's would be (§18). A tool is created per session from a `ToolContext`:

- the session;
- the FG and BG colours, which every document shares (ADR 0042);
- the tool settings;
- the shape of the document's cells, which a brush that looks round needs (ADR 0047);
- the glyph densities in the document's font, which a ramp needs (ADR 0049).

#### Groups

Every tool belongs to one `ToolGroup`, which has the shortcut letter and its tools in order. The Tools toolbar has a button per group, which brings back the group's last tool. A group with several tools shows them on a sub-toolbar, where keys 1–9 choose them. A group can also give one of its tools a letter of its own (ADR 0063), and list tools still to come (`PlannedTools`), which only its sub-toolbar shows, as disabled buttons (ADR 0096). The letter and number keys work while the canvas has focus and the active tool isn't taking text (ADRs 0033, 0049).

| Group | Key | Tools, in the order of their number keys | ADRs |
|---|---|---|---|
| Hand | none; Esc picks it, and it's the tool at launch | Hand | 0041, 0066 |
| Transform | V | Move, which scales and rotates too; Rotate, Scale, Skew, Distort and Perspective are still to come | 0066, 0096, 0097 |
| Select | M | Rectangle Select, Ellipse Select, Lasso, Polygonal Lasso, Magic Wand (also W) | 0055, 0060, 0063 |
| Text | T | Text | 0017 |
| Brush | B | Brush, FG Brush, BG Brush, Character Brush, Line Brush | 0049, 0053, 0091 |
| Eraser | E | Eraser, Soft Eraser, BG Eraser | 0050 |
| Shapes | U | Line, Curve, Rectangle, Ellipse, Table | 0079, 0080, 0083, 0089, 0090 |
| Fill | G | Fill, Gradient | 0084, 0088 |
| Eyedropper | I | Eyedropper | 0088 |

#### Options

Options are data, not controls. A tool's definition may carry `ToolOptionGroup`s (numbers, choices, characters, colours and toggles, each with an id and a label). `ToolSettings` holds the values for each group, so they outlive the tool, tools can share them, and they can be exported. The Tool Options toolbar is drawn from the chosen tool's groups, so the tool doesn't know what draws its options.

- **A warning:** a definition can give one for the toolbar to show when the tool can't work in the document. It can also say what choosing a character in the Characters window does while the tool is active (ADR 0079).
- **More choices:** a choice can take more of them from a source that `ToolSettings` registers, which is how the Ramp option lists the user's ramps (ADRs 0047, 0049, 0052).
- **Which options show:** a tool can say which count at the moment (`ITool.ShownOptions`), its own or those of something it has selected. The toolbar and the Characters window follow that (ADR 0084).
- **Numbers:** a number's option says whether it shows as a slider, for amounts judged by eye, or as a box with up and down buttons, for counts (`ToolOptionNumberLook`). A scroll changes a box only when it began on it, not when it carries on from scrolling something else (`WheelOwnership`, ADR 0090).
- **Colours:** a colour option shows as a swatch. Choosing it makes it the colour that the Color and Swatches windows change, in place of the FG or BG one (`PaintColors.OptionTarget`, ADR 0085).

#### Input handling

The tool receives Core input events, which the App translates from Avalonia's:

- **Pointer down, move and up,** in cell coordinates plus sub-cell position, with modifiers, the click count, how far the tool's markers reach and how wide a cell is on screen at the current zoom.
- **Pressure:** a pen's, from 0 to 1; a mouse or touch presses fully. It scales how strongly the Brush and the Soft Eraser cover a cell, not their intensity, so a light touch never erases. The other tools ignore it (ADR 0054).
- **Flips and turns** (`ITool.Reorient`), for a tool that moves cells and keeps them floating (§10.4, ADRs 0092, 0093, 0095).
- **Right clicks,** except during a drag (`ITool.SecondaryPressed`). The Gradient and Table tools use them, to take away a node or a divider (ADRs 0084, 0089).
- **Key commands** (move left, jump right, row end, …) for text mode. A per-platform keymap turns keys into them, following each platform's conventions (ADR 0017).

#### One gesture, one undo step

During a gesture, a tool does one of these:

- It draws a **preview overlay** that isn't part of the document, and emits one command when the gesture ends.
- It applies **small commands that coalesce** into one step, where the result has to show as it happens, as the eraser does (ADR 0033).
- It draws **the result itself** into the document. Each change takes back the tool's last step and executes a new one, so the preview is exactly the result and the gesture ends as one step, as the Line tool does (ADR 0079).

Pressing Esc cancels the gesture and leaves no trace. Some tools take Undo for themselves meanwhile:

- **A tool that builds a shape point by point,** as the Curve and the Polygonal Lasso do, takes Undo while it does (`ITool.TakesUndo`). Undo takes its last point away, even with nothing in the history, and Redo does nothing (ADR 0083).
- **The Gradient and Table tools** take Redo as well (`ITool.TakesRedo`). They keep undo and redo steps of their own (`ToolSteps`) while a gradient or a table is edited, and the history has one step for the whole of it (ADRs 0084, 0089). `LiveEdit` draws it and tells the tool when something else changes the history or the active layer, which ends it.

### 8.2 Planned tools

None are left of those planned for M5. M5b adds the transform tools. Each tool's detailed behavior is specified with the owner when its milestone or step starts.

### 8.3 Erasers

The Eraser group (ADR 0050) has three erasers, which share one size and shape (ADR 0047), separate from the brushes'.

- **Eraser** (step 2.4): everything inside the footprint becomes empty, and everything outside it is untouched.
- **Soft Eraser** (step 3.4): lightens text along the ramp it shares with the Brush (§8.4).
  - Each glyph moves lighter by the strength times the tip's weight there, and at least one level, once per stroke. One lightened to nothing goes.
  - Where the tip covers only part of a cell, the cell keeps the glyph whose ink lies away from the tip (step 4.7, ADR 0068), judged with the cells around it as the Brush's are (step 4.10b, ADR 0075).
  - Glyphs keep their colours, and backgrounds stay. A glyph that isn't in the ramp counts as the level that measures nearest.
- **BG Eraser** (step 3.4): takes backgrounds away, and leaves glyphs and their colours. In a monochrome document it erases nothing, and Tool Options says so.

A soft background eraser was parked on 2026-11-24, with M8's idea for erasing text and backgrounds separately (§23). If alpha ever becomes real, an eraser could lower alpha instead. That one is reserved; don't build it.

### 8.4 Brushes

The Brush group (ADR 0049) has five brushes. All but the Line Brush share one size and shape (ADR 0047). Alt+click (Option+click) picks up from what the canvas shows, as the Eyedropper does (§8.7).

- **Brush** paints a ramp's characters (§7, ADR 0045), along the ramp it shares with the Soft Eraser (§8.3).
  - **Blending:** its middle paints at the chosen intensity, and its edge fades by the chosen softness. Each cell moves towards the intensity by how strongly the brush covers it, once per stroke.
  - **Edges (PATS, step 4.7, ADR 0068):** where the tip covers only part of a cell, hard edges included, the cell gets the ramp glyph whose ink lies where the tip painted. Each part of the cell moves by its own weight, and `RampShapeMatcher` (§7) picks the level.
  - **Settling (step 4.10b, ADR 0075):** edge cells near the tip are picked again with the cells around them, art already on the layer included, so they may change as the stroke grows, though only cells the stroke paints change. A cell whose glyph wouldn't clearly show its edge moves as a whole by the tip's weight at its middle.
  - **Colours:** it writes the FG and BG colours on every glyph it reaches, and Alt+click picks both.
  - A ramp the document's character set can't hold paints nothing.
- **FG Brush and BG Brush** (step 2b.3b) paint colour onto cells that are already there: text colour or background. Choosing one chooses the colour the colour windows change, and choosing the other colour while one of them is active switches to the other brush (ADRs 0042, 0043).
- **Character Brush** (step 3.6, ADR 0053) puts one chosen character in every cell under the tip, hard-edged, in the FG and BG colours as typing gives them. Alt+click picks the character and both colours.
  - **The Characters window** chooses the character. It lists Recent (the 16 characters painted with last), the user's character sets and built-in Unicode blocks. User sets are made from typed characters, edited live, and imported and exported as `.asciicharset` files, as ramps are (§7).
  - **Sharing:** the character is also the one that the Line tool's Single character style draws (§8.5) and that Fill puts down (§8.7), and the Eyedropper picks it. Choosing one in the Characters window keeps the Line tool or Fill rather than switching to the Character Brush (ADRs 0079, 0088).
  - A character the document's character set can't hold paints nothing.
- **Line Brush** (step 5.9, ADR 0091) draws freehand lines in the line characters of §8.5, with the Line tool's Style and Include joins. It has no tip, so no size, intensity or softness.
  - **Characters** come from the way the line runs over a few cells around each one (`FreehandLine`), so a wobble doesn't make them flicker, and the last few can change as the line goes on.
  - **Pixel perfect** (on by default) takes out a cell where the line turns from one side of it to the next, so the line steps diagonally. On a slope it keeps the cell that the line runs through more of, so it takes the cells that the Line tool takes. Only the stroke's own cells count.
  - Alt+click picks both colours, and the character too in Single character.

### 8.5 Lines and shapes

The Line, Curve, Rectangle and Ellipse tools follow a `LinePath`, straight pieces in canvas coordinates. Rectangles and ellipses run through the middles of their outermost cells. The Table works from its own list of lines instead. All five share how they draw live (`LiveShape`, `ShapeCells`), as real cells while they're dragged.

**Which cells a path takes** (ADR 0078): one to a column where it runs more across than down and one to a row elsewhere, unbroken, each once. A turn sharper than 45° on screen makes a corner. Every style takes the same cells.

**Styles** choose each cell's character (`LineGlyphPicker`). The Style is one option that the Line, Ellipse and Curve tools and the Line Brush share; the Rectangle and the Table each have one of their own, with the box styles too (ADRs 0082, 0089).

- **Standard** goes by the path's direction on screen: `- | \ /`, with `+` at corners (ADR 0078).
- **Standard by step** goes by each cell's step from the cell before to the cell after (ADR 0079).
- **Precise** picks the candidate glyph whose measured ink (§7) lies most like a thin stroke along the path through the cell, centred across where the path is steep (ADR 0078).
- **Single character** draws the Character Brush's character (ADR 0079).
- **Box**, **Heavy box** and **Double box** draw in box-drawing characters by direction, with corners such as `┌`. In an ASCII-only document they draw as Standard (ADR 0081).

**Include joins** (off by default) makes lines join the line characters already on the active layer (`LineJoins`, ADR 0081). The Line, the Rectangle, the Table and the Line Brush have it (ADRs 0082, 0089, 0091). A cell keeps the old character's arms and takes the new line's at its weight, so a line across `│` makes `┼` and one ending on it `┤`. Lines in `- | +` join as `+`.

**The tools:**

- **Line** (ADR 0079) draws from the middle of the cell it starts in to the middle of the cell under the pointer, kept to a direction by the Move tool's constraints.
- **Rectangle** and **Ellipse** (ADR 0080) draw in the box a drag makes. Shift makes it look square and Alt grows it from the first cell, as in the box-shaped selection tools (`DragBox`).
  - A rectangle's corners can be rounded with `.` and `'`.
  - A **Fill** of the Character Brush's character or the background colour goes in every cell the outline closes in (`ShapeInterior`). A rectangle filled with a character covers the old lines inside it, so they stop at its outline rather than crossing it (ADR 0082).
- **Curve** (ADR 0083) works like a pen tool.
  - **Placing:** clicks place anchors in cell middles, smooth by default with handles set from their neighbours as a Catmull-Rom spline's are. A drag pulls out mirrored handles, Alt+click places a corner and Alt unlinks a pair.
  - **Drawing:** each piece between anchors is a cubic Bézier (`CurveShape`) flattened into a `LinePath`. A piece follows the pointer to where the next anchor would go, or the curve shows closed while the pointer is on the first anchor. The canvas draws the handles from `ToolOverlay.Handles` and the line, faded, from `ToolOverlay.Path`.
  - **Finishing:** anchors and handles can be dragged until the curve is finished with Enter, a double-click, or a click on the first anchor, which closes it. Any other change to the history ends the curve where it is, at once.

- **Table** (ADRs 0089, 0090) draws a table in the box a drag makes, shaped as a rectangle's is, with the chosen number of Columns and Rows spaced evenly.
  - **Editing:** until Enter or a click beside the table, dividers can be dragged, and edges and corners, which resize the table and take the dividers with them. A drag from anywhere else, beside the table too, moves all of it. The pointer's shape says which it would be (`ITool.CursorAt`). Every change is a step of the tool's own.
  - **Dividers** are added by Ctrl+click (Cmd+click) on an edge, and taken away by the same on a divider, a right click or Backspace. `TableAim` says what a press would do.
  - **The model:** `Table` is immutable, two lists of lines (`TableLines`) at least one cell apart.
  - **Characters:** `TablePainter` works out each cell's arms from the lines through it, so the lines always join each other, in any style. In a box style, the **Dividers** can have another style than the border, apart from heavy with double.
  - It shares Include joins, Fill and Rounded corners with the Rectangle.

### 8.6 Gradients

The **Gradient** tool (ADRs 0084, 0085) fills the selection, or the whole canvas, along a straight line with two or more nodes on it.

- **Characters:** each node has one, either chosen or the ramp's at some darkness. The cells between two nodes go through the ramp's levels from one to the other.
- **Text density**, when it's on, gives each node a density, the opacity equivalent. A cell is that far from what it fades to towards the gradient's character, counted in ramp levels. It fades to the art on the layer or to empty cells.
- **Colours:** a gradient can also give the text its colours, and the cells their backgrounds, each with or without characters of its own (`GradientParts`). Without characters, text colours go to the art already there.
  - RGB colours are blended in OKLab.
  - Two ANSI colours, or a colour and none, have nothing in between, so each cell takes one of them: by an ordered pattern, or, with Dither off in an ANSI document, changing halfway.
- **A midpoint** between two nodes says where the gradient is halfway. Its curve (`MidpointCurve`) is one whose every stretch is the same kind of curve, so adding a node never changes the characters or a blend of RGB colours.
- **Editing:** `Gradient` is immutable, so each change the user makes is another one, kept as a step of the tool's own until Enter.
- **Drawing:** it's drawn live as real cells (`LiveEdit`). `GradientFill` makes the edits for a whole canvas at once, since every pointer move redraws it.

### 8.7 Fill and the Eyedropper

**Fill** (ADR 0088) fills the cells that match the one clicked.

- **What it puts down** (`FillParts`): the Character Brush's character, the FG colour and the BG colour, in any mix. Whatever is off stays as it was. Colours don't count in a monochrome document.
- **Which cells:** the Magic Wand's Area, Sample, Match and Tolerance (§10.2), with values of Fill's own, in code the two share (`Tools/Matching`). Fill compares by Same Cell at first.
- **The selection:** it fills only inside it, and doesn't spread through cells outside it. A click outside it fills nothing.
- **The gesture:** the press fills at once, as real cells (`LiveShape`). Dragging sideways changes the tolerance, where the match has one, and the fill follows. Letting go makes one step and Esc takes it back.
- A character the document's character set can't hold fills nothing.

**The Eyedropper** (ADR 0088) picks up from a cell, as the canvas shows it, and goes on while it's dragged. The modifiers held at the press say what:

| Held | What it picks |
|---|---|
| Nothing | The character, for every tool that uses the Character Brush's |
| Alt (Option) | The character and both colours |
| Ctrl (Cmd) | The background colour |
| Shift | The text colour |

The brushes' and Fill's Alt+click share its code (`CellPicker`).
