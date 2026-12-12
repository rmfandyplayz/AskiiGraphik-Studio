<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# 0035: Our own docking system replaces the Dock library

Status: Accepted

## Context

Testing 2.1 showed that docking felt like a programming IDE, not an art app. On 2026-11-04 the owner delivered a brief for what they want instead: Unity-style toolbars on 8 anchors, widget stacks that behave like iOS widgets, and Illustrator-style docks (`docs/architecture/docking.md`).

Dock is built for tiled layouts. It has no idea of anchored toolbars that fight for space, stacks with gaps, or a side that converts as a whole. We already bend it to work as a see-through layer: selectors that remove its backgrounds, a flag to bring them back during drags, measuring what's around the canvas's dock, and correcting the sizes it gives new splits (ADRs 0025 and 0029). Going further would mean replacing its templates and fighting its drop logic, on top of following its updates.

Little depends on it: 6 files and 4 packages. Windows don't know their host (ARCHITECTURE §14.4), so the Layers and History views aren't affected.

## Decision

- **Build our own system,** and remove the 4 Dock packages. Step 2.5b did this.
- **New project:** `src/AskiiArt.Docking`, with no dependencies, tested by `tests/AskiiArt.Docking.Tests`. `App` references it. Views stay in `App/Shell/Docking`.
- **Layout as data → pure solver → thin view.** The layout is immutable data. A solver turns it, the app window's size and measured sizes into rectangles. Edits are pure functions from layout to layout. A drag's preview and its drop come from the same zone, through the same code, so they can't disagree.
- **A host panel with no background** (`DockingHost`), so empty pixels reach the canvas with no workaround.
- **Unchanged from ADR 0029:** the menu bar (except on macOS) and the status bar are plain strips outside the host, the canvas's scrollbars are off unless `CanvasView.ShowScrollBars` is set, and the window has a minimum size lowered to fit small screens.
- **Safe area:** the solver works it out, and `MainWindow` passes it to `CanvasView` after each layout pass. Sides count, and so does an anchored toolbar along the edge it lies on.
- **Windows and toolbars are registered by id,** ready for M8's customizer and M9's plugins.
- **A drag is data too.** `ToolbarDrag` holds the zones, worked out once at the start, and gives the layout and the preview for any pointer position. The preview and the drop both ask it, and nothing is committed until the drop. `ToolbarDragController` only connects the pointer to it.
- **Zones have fixed places, and the solver doesn't know about them.** Every other toolbar is out of sight during a drag, so zones have nothing to fit around, and `ToolbarDrag` works each one out from the canvas region and the dragged toolbar's shape alone. An earlier version had zones go through the solver's lanes as reserved spots, with toolbars shrinking for them, but the owner found strips of different lengths inconsistent, and a thick strip could push a corner toolbar down.
- **The landing preview is a second real toolbar view,** not a picture of the first, for a toolbar pushed back inside the canvas region. Over a zone only its outline shows, around the zone. Measuring a copy both ways also tells a drag the toolbar's size each way round, without turning the real one and losing its scroll position.
- **A window drag is data too,** as `WindowDrag`. Its zones come from the layout without the window and don't move during the drag. Over a zone, the preview names the room to make for a marker where the window would go (`WindowDragPreview.Room`), and the solver leaves that room empty in the layout without the window and says where the marker goes (`LayoutMeasurements.DropRoom`, `SolvedLayout.DropMarker`). Making the room in the solver keeps every size rule in one place, and the host animates the windows moving apart as it does any other change. For a tab, the preview lends a "+" tab to the strip of the window it would join (`IncomingTab`), which keeps showing its contents. Until 2.5g the preview showed the edited layout, with a placeholder the size the window would land at, but the owner found that it took too much room and was noisy, and over a dock window's middle it hid that window. A marker with nothing moving felt too static. A resize is an `IWindowResize`, which turns how far the pointer has moved into a layout. The layout only changes when either ends, as with a toolbar. The held window follows the pointer anywhere, and only where it would float is kept inside, so the pointer stays on its title past the app window's edge.
- **Floating windows are a list on the layout, in drawing order,** rather than a kind of side, because they have a position and share nothing. A stack's shares are relative, so a resize can simply store the lengths it wants. A floating window that's removed leaves its size behind (`FloatingSizes`), so it floats at that size again, and a squeezed stack window keeps the length to open to (`OpenLength`). Both are optional, so older saved layouts still read.
- **Every window in a dock's tab group has its own frame,** each with the group's tab strip, and only the selected one shows (`WindowGroup.SelectedWindowId`, optional, so older layouts read). A drag from a strip moves the tab pressed, which the strip notes as the press goes down. A click selects on release, so the frame holding the pointer stays put until the button comes up. A closed window remembers its column and a neighbouring tab (`ClosedWindow.Column`, `TabmateId`), so that it can go back into its group.
- **A dock column's border resizes only that column** (`ColumnWidthResize`), and the dock grows into the canvas region. The solver says how much room a new column has (`LayoutSolver.RoomForANewColumn`), and a drag or Turn into Dock only offers one where at least the narrowest window fits. Conversions that need the app window's size, such as Turn into Dock, are in `WindowConversions`; the rest are `LayoutEdits`.
- **Opening a window is split by what it needs.** Rules 1 to 4 of docking.md §6 are `LayoutEdits.OpenWindow`, which needs only the layout. Rule 5, floating, is `WindowOpening`, because it centres the window on the canvas region and so needs the app window's size. Repairing a saved layout runs without that size, so a window missing from it that no side or dock can take stays closed there, rather than floating somewhere arbitrary; this only happens with both sides full of widgets.
- **Columns too wide for the app window shrink in proportion, but none below the narrowest a window can be** (`ColumnWidths`). Once all are that narrow, the canvas region gives way rather than the columns.
- **A window's menu always opens through a context request,** even from the ≡ button or a tab. Opening a menu directly skips its `Opening` event, which is where it hides the items that don't apply and checks the rest.
- **A sub-toolbar is an input to the solver, not part of the layout.** The active tool decides it, so it's handed in with the measurements and never saved. The only thing saved is the side a floating toolbar's goes on, which belongs to where the user put the toolbar. The solver places the parent's lane first, then re-solves the neighbouring lanes with the sub-toolbar taking room from them, and works out the safe area from the first pass, so that it can't move the canvas whatever it pushes.
- **A floating toolbar stores its top left,** measured from the corner of the space between the strips. The solver moves it just enough to stay inside without changing what's stored, so regrowing the window puts it back. A drop stores where it landed rather than where the pointer was.
- **A toolbar's right-click menu binds to actions (ARCHITECTURE §14.2), one per verb,** with the toolbar's id as the command parameter. An action per toolbar would mean new actions for each toolbar that M8's customizer makes.
- **Movement is a small per-frame animation in `DockingHost`** (`LayoutMotions`), not Avalonia transitions, because the same rectangle has to be able to jump to the pointer, slide, or snap. Windows and toolbars both move this way. A change from the user slides, and resizing the app window snaps, so nothing trails behind the window's edge. Fades are ordinary opacity transitions, because nothing has to take one over partway.
- **Floating stays inside the app window, less the margin,** as in ADR 0025, for the same reasons. It also keeps frosted glass possible.
- **Words:** "dock" and "widget" replace "hard dock" and "soft dock". Code says *panel* for a window, because `Window` is an Avalonia class.
- **A new settings key,** `dockingLayout`, so everyone's layout resets once when this arrives. `IAppSettings` has no way to remove an entry, and adding one for this alone isn't worth it, so the old `dockLayoutV2` stays in the file, unread. A layout with the wrong shape falls back to the default. One with the right shape is repaired (`LayoutRepair`), so a window or toolbar added in a later version appears rather than counting as closed.
- **Built in steps 2.5b to 2.5g,** with dragging temporarily gone between 2.5b and the steps that bring it back.

## Alternatives

- **Keep Dock and restyle further:** toolbars and widget stacks would still have to be built beside it, leaving two systems and the existing workarounds.
- **Fork Dock:** we'd own a large codebase designed around tiling, for the parts we'd keep (drag and drop, tabs).
- **Another docking library:** the ones for Avalonia are also tiled, and none has anchored toolbars or widget stacks.
- **Views doing their own layout, with no solver:** quicker at first, but the rules would spread across controls, and only slow, flaky UI tests could check them.
- **No separate project, just a folder in `App`:** nothing would stop layout rules from using Avalonia types, which the solver's tests depend on not happening.

## Consequences

- We own every drag and edge-case bug that Dock handled for us. Property tests check the rules, but only the owner's testing can check how it feels, so expect tuning rounds.
- The dependency rule in ARCHITECTURE §4 gains `App → Docking`.
- Windows can't be dragged to a second monitor, as is already true today.
- Most of 2.1's retest list checks Dock behaviour that goes away. What still applies moves into the tests for 2.5b to 2.5g, and 2.5g closes 2.1 with a new set of tests.
- M8's "layout builder" idea becomes a toolbar customizer, since this system already places things anywhere.
- The same word, "Dock", is still the macOS icon bar in the app's code and in test docs.

Updated 2026-11-12: a window drag's preview is room the solver makes for a marker, or an incoming tab, not the edited layout (owner's 2.5g mockups and notes).
Updated 2026-11-16: plugins are M9 now (ADR 0046).

Updated 2026-11-17: a toolbar whose buttons change size by themselves, such as Tool Options when the tool changes, slides to its new size too. The host notices it when it measures, whatever caused it.

Updated 2026-11-20: `LayoutRepair` dropped every window a saved layout had that the default layout didn't open (Ramps, Characters, Color, Swatches), so only Layers and History came back after a restart. The catalog now lists every window, and those the default doesn't open are `WindowsThatStartClosed`: kept where a saved layout has them, and not opened where it doesn't. The Debug menu's sample windows are left out, so a restart still forgets them.
