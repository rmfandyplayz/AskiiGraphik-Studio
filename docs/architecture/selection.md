<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Selection

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 10. Selection

### 10.1 What a selection is

- A selection is a **mask**: an arbitrary set of cells plus a cached bounding rect. It isn't limited to rectangles. The mask is immutable and stores bits only for its bounding rect, or none when it's a rectangle, so a selection costs little on a huge canvas and undo steps can share masks (ADR 0055).
- It lives in the **editing session**, not in the document, and it isn't saved to files. Resizing the canvas moves it with the art and drops the cells that are cropped, in the same undo step (ADR 0055).

### 10.2 Making one

- **Tools:** rectangle, ellipse, lasso (freehand), polygonal lasso and magic wand. A cell is in a shape when its centre is, and a lasso fills every loop it goes round (ADR 0060).
- **The magic wand** (ADR 0063) works contiguously or globally, matches by the whole cell, glyph, lightness, text colour or background colour, and samples either the active layer or all visible layers. It joins cells along their sides only, and compares lightness and colours within a tolerance, which dragging sideways during a click also changes. Fill uses the same matching (`Tools/Matching`, §8.7, ADR 0088).
- **Commands:** select all, select none, invert, grow, shrink, select the cells with glyphs, and select the cells with a background colour. Grow and Shrink go one cell, corners included, and Shrink keeps cells along the canvas's edges (ADR 0063).
- **Combine modes** (ADR 0060): replace, add, subtract and intersect. Shift, Alt or both held at the press pick add, subtract or intersect for that gesture; otherwise a Mode option shared by the selection tools does. Pressed during a drag, Shift makes the box look square and Alt draws it from the middle.

### 10.3 What it does to other tools

- **Clipping:** when a selection exists, every drawing tool clips to it. Tools get their cell edits from the session, which leaves out cells outside the selection, so no tool checks it itself. The Text tool's caret still moves over unselected cells without writing them (ADR 0065).
- **Delete,** from the Edit menu or the Delete and Backspace keys on the canvas while no Text caret shows, empties the active layer's selected cells, characters, colours and backgrounds alike, and keeps the selection (ADR 0065).

### 10.4 Moving cells

**The Move tool** moves the active layer's selected cells, or the whole layer when nothing is selected, by dragging from anywhere or with the arrow keys (Shift for 10 cells). Alt at the press copies them (ADR 0066). It's the one tool that writes outside the selection.

- **The cells float.** The document always shows the move: each new place takes back the last one's undo step and makes a new one from the cells as they were, so they pass over other art without harming it. Empty cells don't cover anything, and cells off the canvas are lost when the move ends, though the selection stays there (ADRs 0066, 0071).
- **What ends a move:** Enter, or anything else that changes the history, the active layer or the tool (ADR 0066). Undos and redos of the move's own steps keep its cells floating. Enter also deselects. Esc puts back only a drag under way; otherwise it picks the Hand tool and the cells stay where they are (ADR 0070).
- **A click** that stays in an unselected cell ends the move and deselects, as Rectangle Select's does (ADR 0069).
- **Constraints during a drag:** Shift keeps the move to an axis, Ctrl (Cmd on macOS) to the diagonals that look like 45°, and Ctrl+Shift to the diagonals of one column per row, chosen as the drag looks on screen and following the keys at once (ADR 0069).
- **Every move sets the selection,** so moving the whole layer selects it (ADR 0069).
- **Steps:** each drag is its own Move step, and so is each run of arrow presses. A run ends when a press comes 0.4 s or more after the last arrow was let go, or turns after three or more presses one way, so pressing two arrows in turn moves diagonally in one step. Each Shift+arrow is a step of its own (ADR 0070).

**Scaling** (ADR 0096): the Move tool shows a box round what it would move, the whole canvas when nothing is selected, with handles at its corners and at the edges long enough for one.

- **A drag of a handle** (`ScaleHandle`, `ScaleDrag`) moves its sides in whole cells. Shift keeps the proportions, Alt scales about the middle, and going past the opposite side flips the art. Each drag is a Scale step of the floating move.
- **The art is drawn again** by `ArtRedrawer` (§7), always from the cells as they were when the move began (`FloatingPose`), so scaling back to the old size gives the art back exactly.
- **Text keeps its size** and goes along, unless the Scaled Text option says to repeat its characters. Where it has no room between the box's edges and the lines around it, its end is cut off, so nothing sticks out of the box.

**Rotating** (ADR 0097): a knob on a line off the middle of the box's top edge (`TurnKnob`) turns the art about the box's middle, to any whole degree.

- **Keys during a drag** (`TurnDrag`): Shift for steps of 15°, Ctrl (Cmd on macOS) for 45°, and Alt for a mathematical turn, which reckons with square cells. Otherwise the turn is perceptual and looks right on screen. Each drag is a Rotate step of the floating move, and the status bar shows the angle meanwhile.
- **The box stays tilted** (`MoveBox`) until the move ends, and its handles scale along the art's own sides. The selection is the cells inside the box, and those of any text that sticks out.
- **The angle is part of the `FloatingPose`,** as quarter turns and a tilt, so 0° gives the art back exactly and 90° is the same as Shift+R.
- **The Rotated Text option** keeps words upright and whole, or has their letters follow the angle. It counts for Rotate 90° Perceptually too, in any tool.

**The arrows** move the selected cells in every selection tool too, as the Move tool's do, through the same `CellMover`, while nothing is being drawn. With nothing selected they do nothing, and Enter ends a move they made and deselects (ADR 0073).

**Flips and turns** (Edit menu, and Shift with H, V, R and L on the canvas) change the active layer's selected cells, or the whole layer when nothing is selected (ADRs 0092, 0093, 0095):

- They're steps of a floating move, so the cells float on in the Move tool and the selection tools (`ITool.Reorient`). In any other tool they land at once (`CellFlips`).
- A flip or a turn takes up the last move again (`EditingSession.LastMove`) if nothing has changed since it ended, whichever tool made it and whichever is in use. Scaling and rotating with the Move tool do too, but other drags don't.
- Each is worked out from the cells as they were when the move began and how they stand now (`CellOrientation`, in the move's `FloatingPose`), so flipping twice or turning four times gives the art back exactly.
- **Rotate 90° Perceptually** (Shift+R and L) draws the art again so that it keeps its look: `ArtRedrawer` (§7) fills a box of the size that looks like the old one turned, about the same middle. Its words stay readable however often it's used. **Rotate 90° Mathematically** (menu only) takes each cell to a cell of its own, which makes the art look wider or narrower. A flip of cells on their side keeps the kind of turn made last.
- In flips and in mathematical rotations, characters are swapped for the ones that look like them flipped or turned (`GlyphTwins`). Letters and digits never are. Upside down in an ASCII-only document, a run of `_` goes up a row instead, if there's room.

### 10.5 Past the canvas

- **How far:** a move can take the selection past the canvas, into a zone 10 columns wide left and right and as far on screen above and below (ADR 0071). The zone is a ring the selection must still touch: a move goes as far as the selection's bounding box still shares an edge or a corner with it, so everything, a whole layer too, can go off the canvas (ADR 0072).
- **Only moves make such a selection** (`SelectionMask.MovedWithin`). Every other way of making one still crops to the canvas (ADR 0071).
- **How it looks:** past the canvas only the outline shows, at half strength, and it stays where a move leaves it (ADR 0071).
- **Selection tools and commands** work on the canvas part only (`CutToCanvas`), so in any mode they drop the rest, which shows at 15% while a selection tool is in use (ADR 0071).
- **A selection all past the canvas** still counts: the whole canvas is hatched, drawing tools paint nothing, Move moves it, and Copy, Cut, Delete, Grow, Shrink and Copy as Text or ANSI are greyed out (ADR 0071).

### 10.6 Cut, copy and paste

- **Copy** takes the active layer's selected cells. It puts them on the clipboard as plain text and in the app's own format, which keeps their colours, shape and place. **Cut** also empties them, as one step (ADR 0067).
- **Paste** floats the clipboard's cells as a Move-tool move, selected, as a Paste step. They're centred on the pointer, or where they were copied from when the pointer isn't over the canvas or too little would land. Characters the document can't hold leave their cells empty (ADR 0067).
- **At the Text tool's caret,** Paste types the clipboard's text in instead (ADR 0067).

### 10.7 How it looks

- How the selection looks (marching ants or similar) is the owner's design call. Until then it's a dashed black-and-white outline whose dashes run clockwise round the selection, with diagonal stripes of dark and light side by side over every cell that isn't selected, moving to the top left (ADR 0064, `docs/TEMPORARY-UI.md`).
- **While a selection tool is used,** the canvas previews what letting go would leave (ADR 0061):
  - Lines that would stay run brightly, the shape's other lines show faintly, and the old selection's fainter still.
  - Subtract runs a red outline round the shape and hatches the cells it would deselect in red, the other way. Intersect runs a blue outline round what stays and hatches what it would deselect in blue. During those two, only their coloured hatching moves.
  - The hatching over what isn't selected stays while a gesture would leave nothing, and the grid shows less under hatching.
  - A shape with no cells, such as one drawn off the canvas, combines like any other; only a click leaves the selection alone outside Replace.
  - The lassos show faintly how they'd close. The Polygonal Lasso's corners have markers that keep their size on screen, and a click on the first corner's marker finishes the shape.
