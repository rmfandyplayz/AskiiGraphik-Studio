<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0090: Moving tables, and number boxes

Status: Accepted

## Context

After testing the Table tool (ADR 0089), the owner asked for three changes: drag a table by an empty cell to move all of it, add and remove dividers only with Cmd (Ctrl) held, so that dragging an edge never adds one by accident, and something better than a slider for Columns and Rows. A slider from 1 to 30 is too coarse to hit a number with, and it jumps back when fewer fit. The owner suggested a text box with up and down buttons that also takes the scroll wheel, without a scroll meant for something else changing it.

## Decision

- **What a press does** (`TableAim`) depends on where the pointer is and whether Cmd (Ctrl) is held. Without it, a line or corner is held, or from anywhere else, a cell of the table or beside it, the whole table, which a drag moves. With it, a press on an edge adds a divider and one on a divider takes it away, at the press, and nothing is ever held. A right click and Backspace still take a divider away.
- **A click beside the table** finishes it, as Enter does, when it's let go. One that was dragged, even back to where it began, doesn't. With Cmd (Ctrl) held it does nothing, so missing an edge can't end the table.
- **Moving** is one step of the tool's own. Shift and Ctrl (Cmd) keep it to directions, as with the Move tool (`MoveConstraint`). The table may go partly off the canvas.
- **The pointer** says what a drag would do. `ITool.CursorAt` gives a `ToolCursor`, such as `ColumnDivider` or `SideEdge`, and the App's `ToolCursors` gives the platform's cursor for it. Dividers have the arrows with a bar that docked windows have between them, and edges and corners the arrows that resize a window. Avalonia has none of the latter on a Mac, so the App draws them there (`ResizeCursors`, `PlatformTraits.HasResizeCursors`). Floating windows' edges and corners have the same ones.
- **Number boxes.** A `NumberToolOption` says how it looks (`ToolOptionNumberLook`): a slider, for amounts judged by eye, or a box, for counts. Only the table's Columns and Rows are boxes.
- **`NumberBox`** is Avalonia's `NumericUpDown` with other rules. A typed number counts on Enter or on leaving the box, not at each digit, so typing 12 doesn't draw a table of 1 first. Esc brings the old number back. Enter and Esc give the canvas the keyboard. The buttons never take it.
- **Whose scroll it is** (`WheelOwnership`). A scroll belongs to what it began on until it stops, which is a pause of 250 ms, the same as for zooming (`WheelGestureTracker`). A new scroll with the pointer still where it was scrolling something else doesn't count either. Moving the pointer onto the box is what shows it's meant. One scroll is one undo step.

## Alternatives

- **AppKit's own window-resize cursors:** they'd be exactly the system's, but Avalonia has no way to show a cursor it didn't make, so it would take native code that works against its own.
- **Only a cooldown between scrolling the view and changing the number:** simple, but someone who stops scrolling for a moment to look, then goes on, would change the number.
- **The wheel works only in a box that was clicked first:** never wrong, but it's a click more each time, and nothing shows that it's needed.
- **A text box of our own:** `NumericUpDown` already has the parsing, limits, buttons and arrow keys.
- **Boxes for every number:** size, intensity and the like are judged by eye, which a slider is better for. Changing one is a word in its option.

## Consequences

- Any whole number can become a box by its option's `Look`, with no change to the toolbar.
- `NumberBox` has to see every wheel event in its window, so it listens on the window while it's shown.
- The drawn cursors have one pixel per point, since Avalonia passes a cursor's image on without a scale, so they're a little soft on a Retina screen.

Updated 2026-12-23: after the owner's testing, a drag from beside the table moves it too, a click there finishes it, and the pointer shows what a drag would do. Floating windows' edges and corners then got the same cursors, and each corner a cursor of its own, since Linux's differ.
