<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0084: The Gradient tool

Status: Accepted

## Context

Step 5.8a adds gradients of text; colours and midpoints come in 5.8b. The owner described the tool: nodes on a line, each with options of its own, and every change undoable until Enter makes the gradient one step. Three things were new to the app. Tool Options showed a tool's fixed list of options, a tool could take Undo but not Redo (ADR 0083), and no tool used a right click.

## Decision

- **The gradient** (`Gradient`) is immutable: a straight line and two or more nodes on it. Each node has an *ink* and a density. An ink is either a chosen character or a darkness along the ramp, so a gradient nobody gave characters follows whichever ramp is chosen. Distances along the line are measured as they look on screen.
- **Between nodes**, the character goes through the ramp's levels from one node's darkness to the next's. A chosen character stands in for the ramp's at its own level, the one that measures nearest. Two nodes of the same level switch characters halfway. Past the ends, the end nodes carry on.
- **Text density** is the opacity equivalent. Each cell is as far from what it fades to towards the gradient's character as the density says, counted in ramp levels. It fades to the art on the active layer (the default) or to empty cells, as the Fade to option says. Without density, the gradient replaces what's there.
- **Where it draws:** the selection, or the whole canvas. It's real cells while it's edited, through `LiveEdit`, which draws as the Line tool does, so the preview is exact and the history has one step. `GradientFill` builds that step's edits itself: a 500 × 500 canvas takes about 8 ms, or 13 ms with density (Release, Core only).
- **Steps:** while a gradient is edited, its undo and redo steps are the tool's own (`ToolSteps`), each a whole gradient. A drag that places both nodes is one step, two clicks are two, and one drag of the density slider is one. Esc is a step too, so Undo brings the gradient back until another is started or the history changes from elsewhere. `ITool` gains `TakesRedo` and `Redo`.
- **Options shown:** `ITool.ShownOptions` says which options count now, and the Tool Options toolbar and the Characters window follow it. A tool that returns null shows its groups' options, as every other tool does. The selected node's options are ordinary `ToolOptionValues` that the tool fills in from the node and reads back. The toolbar adds and removes items one by one, so a control in use isn't replaced. Letting go of the pointer calls `ToolOptionValues.EndAdjustment`, which ends the slider's step.
- **The ramp** is the Brush's option with a value of its own in the Gradient's group, so gradient ramps can be added to it later. A choice option says how it looks with `ToolOptionChoiceLook`, which replaces `IsShownAsButtons`.
- **Right click:** the canvas passes it to the tool as `ITool.SecondaryPressed`, except during a drag.
- **The group:** Gradient is in a new group on G, which Fill joins in 5.6.

## Alternatives

- **Each change in the document's history:** Undo would need nothing new, but the History window would fill with steps that the owner wants as one, and merging them on Enter would rewrite the history.
- **A preview drawn over the canvas:** no document changes until Enter, but a second way of drawing that could differ from the result.
- **Node values as plain characters:** simpler, but changing the ramp would leave the ends in the old one's characters.

## Consequences

- A change to the history from anywhere else ends the gradient where it is, as it ends a curve.
- A finished gradient is ordinary cells and can't be edited again.
- 5.8b adds colours to `GradientNode` and midpoints to `Gradient`. Its node swatches can use `ShownOptions`.

Updated 2026-12-02: colours and midpoints came in 5.8b (ADR 0085). With a midpoint, halfway between two nodes is where it says. The gradient's characters take the FG and BG colours only while it has no colours of its own for them.

Updated 2026-12-11: Fill has joined the group on G, as its first tool. The Gradient is the second, on 2 (ADR 0088).

Updated 2026-12-18: the Table tool is edited the same way, so the steps and the live drawing moved into `ToolSteps` and `LiveEdit`, which the two share. `GradientSteps` is gone (ADR 0089).
