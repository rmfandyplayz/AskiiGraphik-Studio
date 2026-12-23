<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0089: The Table tool

Status: Accepted

ADR 0090 changed how dividers are added and removed, and added moving the whole table.

## Context

Step 5.7 adds tables, the last of the Shapes group's tools. The owner agreed to a table that's dragged out like a rectangle and then stays editable until Enter, as a gradient does (ADR 0084), with lines that always join each other and dividers that can have another style than the border.

## Decision

- **The table** (`Table`) is immutable: two `TableLines`, one for the upright lines and one for the flat ones. Each is a list of canvas columns or rows in order, where the first and last are the border. Every edit makes another table. Two lines always have at least one canvas cell between them, and a table has 1 to 30 cells each way.
- **Spacing:** placing a table, and choosing another number of Columns or Rows, space the lines evenly, and what's left over makes the first cells one wider each. When fewer fit than were asked for, there are as many as fit.
- **What's held** (`TableGrip`) is an upright line, a flat line, or a corner. A divider moves between the lines beside it. The border's lines take the dividers with them, each keeping its share of the way across, worked out from where they were at the press, so squeezing a table and letting it out again in one drag loses nothing. A line is as wide to the pointer as its cells, or as a marker when that's wider. Where a divider meets the border, it's the divider that's held.
- **What a press does** is in ADR 0090: Ctrl (Cmd) adds and removes dividers, and a cell moves the whole table.
- **Characters** come from arms (ADR 0081), not from a path: `TablePainter` works out each line cell's arms from the two lines through it, and `LineJoins` gives the character. So every T and crossing is right in every style. `- | +` come from the same arms.
- **Dividers** is one option to the user and three to the code, one for each box style of the border, since each offers different styles. Heavy and double are never offered together, as Unicode has no characters that join them.
- **Columns and Rows** exist twice: the saved ones, which the next table starts with, and the edited table's, which the tool fills in and which are never saved. Changing the edited ones sets the saved ones too. Adding or removing a divider by hand doesn't.
- **Sharing:** Include joins, Fill and Rounded corners are the Rectangle's options with the same values. Style is the table's own, since straight lines look the same in Standard by step and Precise as in Standard.
- **Shared with the Gradient:** its own undo steps are now `ToolSteps<T>`, and drawing live over many drags, ending when something else changes the history or the layer, is now `LiveEdit`. The Rectangle's corners are in `RoundedCorners`, and `ShapeOptions` works out warnings for whichever Style it's given.

## Alternatives

- **A table as a rectangle plus lines drawn with joins on:** little new code, but the lines would join old art too, moving one would leave its joins behind, and heavy or double corners would depend on the order.
- **A table object that stays editable in the document:** the owner's file would need a new kind of thing that isn't cells, which nothing else in the app has (ADR 0084 chose the same for gradients).
- **One Dividers option with every style,** showing a warning for heavy with double: the option would offer something that can't be drawn.
- **Columns and Rows sizes typed as widths:** exact, but dragging shows the result and is quicker.

## Consequences

- A finished table is ordinary cells and can't be edited again.
- Merged cells, a shaded header row and typing in the cells were left out, and are in `docs/TEMPORARY-UI.md`. Merged cells would need more than two lists of lines.
- The next tool that edits something until Enter can start from `ToolSteps` and `LiveEdit`.

Updated 2026-12-23: a click on an edge no longer adds a divider, a table is moved by its cells, and Columns and Rows are number boxes (ADR 0090).
