<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0097: Rotating with the Move tool

Status: Accepted

## Context

Step 5b.3b lets the Move tool's box rotate the art to any angle, by a long handle off the middle of its top edge (ADR 0096). Cells can't stand at an angle, so the art has to be drawn again at each one, and the box, the selection and the text each need a rule of their own. The owner answered the open questions on 2026-12-28.

## Decision

- **The knob** (`TurnKnob`, drawn from `ToolOverlay.Knob`) is a disc on a line that's as long on screen at any zoom. Dragging it (`TurnDrag`) turns the art about the box's middle, in whole degrees. Each drag is a Rotate step of the floating move, and Esc cancels only the one under way.
- **The keys match those for moving diagonally** (ADR 0069): Shift goes in steps of 15°, Cmd (Ctrl) in steps of 45°, and Alt makes the turn mathematical. Steps count from upright and are chosen as the drag looks on screen, so adding Alt gives the same angle the other way. With Alt alone, the knob stays under the pointer.
- **Perceptual** turns look right on screen. **Mathematical** ones reckon with square cells, so 45° is one row down for each column across, and the box looks slanted. `BoxTurn` holds the angle and which of the two it is.
- **The box stays tilted** until the move ends, and its handles then scale along the art's own sides (`MoveBox`), as with Unity's Local gizmo. The selection is whole cells, so its outline goes in steps round the box.
- **Always from the original** (ADRs 0095, 0096). `FloatingPose` holds quarter turns and a tilt of up to 45° beside the size. Without a tilt, the cells are the ones that a quarter turn or no turn gives, so 0° gives the art back exactly and 90° is the same as Shift+R.
- **The Rotated Text option** says what words do. **Keep Upright**, the default, keeps them level and whole, even where they stick out of the art, and the selection grows to hold them. **Follow Angle** (`SlantedText`) gives each letter, still upright, a cell along the slope: one per column, or one per row when it's steep. It counts from the knob's next drag, and in Rotate 90° Perceptually with any tool. Rotate 90° Mathematically and flips still take each character along.
- **So two perceptual quarter turns leave words readable.** They used to give the original with its cells turned twice, which reversed them.
- **The status bar shows the angle** during a drag (`ToolOverlay.TurnDegrees`).

## Alternatives

- **An upright box round the turned art after each drag:** the handles would then skew the art instead of scaling it, and the box would grow with each turn.
- **Turning from the last result:** redrawing isn't exact, so the art would wear away.
- **Cutting text off at the tilted box's sides,** as scaling does: most words would lose letters at most angles.
- **Following letters as far apart as they look on screen:** on a steep slope, several would need the same cell.

## Consequences

- Following text is longer than it was on screen wherever it's not level, so it can run over a box's sides.
- Words written downwards, one letter per row, aren't recognised as text. Text that followed a steep angle and has landed is redrawn letter by letter by the next turn, and letters can double. Within the move, turning back is exact.
- Skew (5b.3c) can add a slant to `FloatingPose` and reuse `MoveBox`, whose sides may already run any way.
- A dedicated Rotate tool with a pivot point can give `TurnDrag` another middle.
