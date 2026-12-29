<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# Temporary UI and ideas to revisit

Everything the user sees is the owner's to design (CLAUDE.md). Until the owner's designs arrive, Claude Code builds plain placeholder UI and makes the small UX calls itself (ARCHITECTURE §14.6). This file lists every one of those calls, so the owner can review and replace them, plus ideas the owner parked for later.

**Rule:** a step that adds or changes placeholder UI, or a UX behaviour the owner hasn't specified, adds a row here in the same step. Strings live in `src/AskiiArt.App/Resources/Strings.resx`, and colours and sizes in `src/AskiiArt.App/Theme/Tokens.axaml`.

## Temporary choices

### Window and menus

| Choice | Where | Step |
|---|---|---|
| Menus: File (New, Open, Save, Save As, Export as Text, Export as ANSI, Quit), Edit (Undo, Redo; Cut, Copy, Paste; Copy as Text, Copy as ANSI; Delete; the flips and turns), Select (Select All, Deselect, Invert; Grow by 1 Cell, Shrink by 1 Cell; Select Cells with Glyphs, Select Cells with Background Color), Document (Resize Canvas, Font, ASCII Only, then Monochrome, ANSI Colors and RGB Colors), Layer (see the Layers panel), View (Zoom In, Zoom Out, Actual Size, Show Grid), Help (Open Log Folder, About). On macOS: About and Quit in the app menu, so File has no Quit, and File has Close between Open and Save | `Shell/Menus/MenuLayout.cs` | 0.3, 1.4, 1.5, 1.6, 1.7, 1.8, 2b.3a, 2b.4, 4.1, 4.3, 4.4, 4.6 |
| Four toolbars of plain text buttons: File (New, Open, Save), Tools (one toggle per tool group: Hand, Transform, Select, Text, Brush, Eraser), Edit (Undo, Redo; Resize Canvas, Font) and View (Zoom Out, Zoom In, Actual Size, Show Grid, a toggle). The owner asked for the first two, and Edit and View hold the rest until the toolbar customizer (M8). The buttons never take keyboard focus. Two more toolbars, Colors (called Brush Options until 3.2) and Tool Options, have their own rows below | `Shell/Toolbars/ToolbarLayout.cs`, `ShellToolbars.cs` | 1.6, 1.7, 2.1, 2.4, 2.5b, 2b.3a, 4.1, 4.5 |
| A Tools menu between Layer and View: Hand, Move, Rectangle Select, Ellipse Select, Lasso, Polygonal Lasso, Magic Wand, Text, Brush, FG Brush, BG Brush, Character Brush, Line Brush, Eraser, Soft Eraser, BG Eraser, Line, Curve, Rectangle, Ellipse, Table, Fill, Gradient and Eyedropper, every tool rather than every group, with a check mark on the active one | `MenuLayout.cs`, `Canvas/ToolActions.cs` | 2.4, 2b.3a, 2b.3b, 3.3, 3.4, 4.1, 4.2, 4.3, 4.5, 5.2, 5.3, 5.5, 5.6, 5.7, 5.8a, 5.9 |
| A Window menu between View and Help: Layers, History, Color, Swatches, Ramps, Characters, then the five toolbars (all check-marked), then Reset Layout. It shows on a Mac too | `MenuLayout.cs`, `Shell/Docking/WindowMenuActions.cs` | 2.1, 2.5b, 2b.3a, 3.5, 3.6 |
| Default layout (`docs/architecture/docking.md` §9): the menu bar as a strip along the top (Windows and Linux) and the status bar along the bottom. Layers above History as widgets on the right, 240 wide. File toolbar top left and Tools in the bottom middle, as the owner asked. Edit top right and View bottom right, as placeholders | `Shell/Docking/ShellDefaultLayout.cs`, `Theme/Tokens.axaml` | 2.1, 2.5b |
| A toolbar that doesn't fit scrolls along its length with no scrollbar, 50 pixels per wheel notch on a horizontal one. Its buttons fade over the last 20 pixels on a side with more to scroll to | `Shell/Docking/ToolbarFrame.axaml`, `ToolbarFades.cs`, `AppToolbarWheelStep`, `AppToolbarFadeLength` | 2.1, 2.5c |
| The window can't go below 1280 × 720, or below what its screen has room for when that's less | `Shell/WindowMinimumSize.cs`, `AppWindowMinWidth`, `AppWindowMinHeight` | 2.1 |
| The menu bar and status bar can't be moved or closed, and nothing can be docked above the menu bar or below the status bar | `Shell/MainWindow.axaml` | 2.1 |
| Widgets and toolbars look like plain square boxes, 85% opaque, with margins and gaps of 8. A window has a plain title 28 tall. Frosted glass waits for M8 | `Shell/Docking/WindowFrame.axaml`, `Shell/Docking/ToolbarFrame.axaml`, `AppWidgetBrush` and the tokens beside it | 2.1, 2.5b |
| Starting numbers for the layout rules: a window goes title-only below 140, sides shrink rather than leave the canvas region under 320, toolbars sharing an edge have a gap of 8, a toolbar shorter than 80 hides until there's room, and a middle toolbar gets 25% more of a shared edge | `Theme/Tokens.axaml`, `Shell/Docking/ShellLayoutMetrics.cs` | 2.5b |
| A window's title row: ≡ and ✕ drawn as thin lines in 20-pixel buttons, faint at 50%, with a light square behind the one under the pointer. Tooltips say Window Options and Close. The menu's order is Float, Turn into Widget, Turn into Dock, Close, with the window's own kind left out. A dock window's Turn into Widget is hidden when its dock couldn't be widgets, as the owner chose; other items that can't work are greyed out. The buttons also hide while a window is resized, not only dragged, which is my addition | `Shell/Docking/WindowFrame.axaml`, `Shell/Docking/WindowMenu.cs`, `AppWindowButton*`, `AppWindowIcon*` | 2.5e |
| While a window is dragged: an empty side shows its edge strip in blue, 24 wide, which is my addition so that it can be found. So does the edge strip of the side the held window is alone on, widget or dock, since that side looks empty while it's held. The window held over a zone is 35% opaque, as a toolbar is. Toolbars stay showing during a window drag, unlike a toolbar drag. The marker's sizes are the owner's (2.5g): 20 thick on a dock's borders and 48 deep elsewhere, every edge strip included, like the bands, and in a dock 4 from everything around it on every side, with the room growing to allow for that, except on a dock side's edge strip, where it keeps 8 like the other sides (the owner's choice, 2026-11-14). The "+" is 10 across. The marker jumps from zone to zone and the windows slide, as the owner prefers. My choices: the room comes from the two windows beside it, half each, then from the others nearest first, never below their minimums; columns at their narrowest give nothing and the dock grows instead; there's no padding on an empty side or in a widget stack, where the margins and gaps already set it apart; and a column's top zone is in its first tab strip, but its room is at the column's very top. When a stack can't spare all of the room, nothing moves and the marker lies across the border, over the windows. The owner suggested that overlay for tight spots (2.5g retest); I kept the windows moving apart wherever they can give the room, as everywhere else. On a widget side's edge strip the marker is 48 wide, with the margin on the app window's side and the widgets' gap on the other, as the owner asked | `Shell/Docking/WindowPlaceholderView.cs`, `AskiiArt.Docking/Dragging/WindowDrag.cs`, `AskiiArt.Docking/Solving/LayoutSolver.cs`, `AskiiArt.Docking/Solving/RoomTaking.cs`, `AppWindowEdgeStripWidth`, `AppThinDropMarkerThickness`, `AppDropMarkerPadding`, `AppDockBandLength`, `AppDockBorderZoneThickness`, `AppWindowPlaceholder*` | 2.5e, 2.5g |
| Where a window lands: a window dropped on an empty side keeps the width it wanted, a floating window's own or its old side's, and so does Turn into Widget onto an empty side. A window floated by dragging keeps its size, unless it's alone on its side (the owner's rule); Float in the menu follows the same rule, which is my addition. Float in the menu moves it 24 in and down, so that it visibly comes off, and on the right side it keeps its right edge 24 in. A title-only widget that floats opens to 280 tall. A floating title-only window that's only moved stays title-only, though the owner's rule says a title-only window that lands gets a normal size, because collapsing a window and then having it open whenever it's moved seemed wrong | `AskiiArt.Docking/Dragging/WindowDrag.cs`, `Shell/Docking/ShellDocking.cs`, `AppFloatingWindowHeight`, `AppWindowFloatOffset` | 2.5e |
| Past the app window's edge: the held window follows the pointer, and the landing preview, a light hatch with no "+" inside the toolbar's running dashes, shows wherever it would land more than half a pixel from where it's held. Floating windows stay 8 in from the app window's edges, the same margin as widgets, and get no wider than the app window less the canvas region's minimum width and the margin, which is the widest a side can be. One already wider stays as it is until it's narrowed | `AskiiArt.Docking/Dragging/WindowDrag.cs`, `Shell/Docking/WindowLandingPreview.cs`, `AppWindowLandingHatchBrush` | 2.5e |
| Double-clicking a title: a floating window keeps its height for when it opens again. In a stack, the only window showing its contents doesn't squeeze, and opening one takes room from the largest first, down to the others' minimums. A widget squeezed by dragging a gap remembers the height it had when the drag started. A dock's tab group squeezes as a whole, to its tab strip | `AskiiArt.Docking/Dragging/TitleOnlyToggle.cs`, `Shell/Docking/ShellDocking.cs` | 2.5e |
| Resizing windows: the narrowest is 160. A window at its minimum height sticks there until the drag has gone halfway to its title, then snaps, and the same in reverse, so the gap never strays far from the pointer. The gaps' and inner edge's handles fill the 8-pixel spaces, with a 3-pixel line down the middle in the accent colour, 35% opaque under the pointer and solid while held. Floating windows' edges show no line. A floating window's grips are invisible too, 5 thick along its edges and 10 square at its corners | `AskiiArt.Docking/Dragging/WindowResizes.cs`, `Shell/Docking/StackResizeHandleView.cs`, `AppWindowMinWidth`, `AppWindowResizeGripSize`, `AppWindowResizeCornerSize` | 2.5e |
| Docks: opaque light or dark grey with a 1-pixel border, edge to edge. The tab strip is as tall as a title row, each tab its title with 8 pixels each side, and the selected one a shade darker. No ≡ or ✕; the wheel scrolls the tabs sideways, with a toolbar's fades | `Shell/Docking/WindowFrame.axaml`, `Shell/Docking/DockTabStrip.cs`, `AppDock*` tokens | 2.5f |
| Tabs: a click shows its window when the button comes up, so a press that becomes a drag doesn't switch tabs. Pressing the strip's empty part drags the tab showing, and right-clicking it opens that window's menu. A held tab looks like a floating window, with its title, until it lands, as a torn-off tab would. A tab that lands is the one showing. When the tab showing closes or leaves, the next one shows, or the one before if it was last. The strip scrolls the tab showing fully into view, clear of the fades, starting from where the group's strip was, so choosing a tab that's already in view doesn't move the strip | `Shell/Docking/WindowDragController.cs`, `Shell/Docking/DockTabStrip.cs`, `AskiiArt.Docking/Layouts/LayoutEdits.Windows.cs` | 2.5f, 2.5g |
| Dropping on a dock: the top quarter of a column's first tab strip stacks above it, as the owner chose, so that every window's top works the same way. The band along a column's bottom is 48 deep, and the zones on borders 24 thick, or a quarter of a short window's contents. The zones between columns and on a dock's inner edge win over the bands and tab strips they cross, and the column at the app window's edge uses the edge strip. The zone between two stacked windows sits just above their border rather than across it, so the lower window's tab strip keeps its whole height. Beside a window squeezed to its tab strip, which has no contents, the zone below it takes the bottom quarter of its strip and the top quarter of the next one's, straddling the border, and at the bottom of the column that quarter is the band. The rest of the strip makes a tab, as usual. The tab strip splits halfway along each tab. The middle adds a tab at the end. A tab's own window's middle puts it back where it was. A side's only dock window has just its side's edge strip, which puts it back, as the owner chose in 2.5g | `AskiiArt.Docking/Dragging/WindowDrag.cs`, `AppDockBandLength`, `AppDockBorderZoneThickness` | 2.5f, 2.5g |
| Making a tab: the outline around the window it would join is a toolbar's running dashes, around the whole window, tab strip included. The "+" tab has the strip's look, as long as a tab with the dragged window's title. A strip that scrolled to show it scrolls back to where it was when the pointer moves on | `Shell/Docking/DockTabStrip.cs`, `Shell/Docking/DockingHost.Windows.cs` | 2.5g |
| Resizing docks: their borders' handles are 6 wide, half each side, since docks have no gaps, with the same line as a widget gap. A column is at least 160 wide. A floating window turned into a dock keeps its width as far as it fits | `AskiiArt.Docking/Solving/StackResizeHandles.cs`, `AskiiArt.Docking/Dragging/WindowConversions.cs`, `AppDockHandleThickness` | 2.5f |
| Reopening a dock window: it goes back as the last tab of the group its old neighbouring tab is in, if that's still in a dock, or else into its old column at its old place. If the column has gone, it's a new column on the canvas side. If its side isn't a dock any more, the opening rules for a new window decide | `LayoutEdits.OpenWindow` | 2.5f |
| Debug → Sample Window 1 to 3 open empty windows, because stacks can't be tried with only Layers and History. A restart forgets them. They go when there are enough real windows | `Shell/Docking/WindowSampleActions.cs` | 2.5e |
| Toolbar grips: 14 long, with dots of 2 and gaps of 2 in the secondary text colour at 60%, and a move cursor. A press has to move 4 pixels before it counts as a drag | `Shell/Docking/ToolbarGrip.cs`, `AppToolbarGrip*`, `AppDockingDragThreshold` | 2.5c |
| While a toolbar is dragged, the drop zones are see-through blue. The owner set their rules (`docs/architecture/docking.md` §5.1). The 30% that a strip always gets, which only matters in a very small region, is taken from the owner's picture and scales with the edge. A strip's thickness comes from the dragged toolbar, so strips can differ between drags until toolbars are all one shape. The owner asked for a corner square that's a strip wrapped around a strip, and never thinner than the strips. Adding the two thicknesses is my reading of that | `Shell/Docking/DropZoneView.cs`, `AskiiArt.Docking/Dragging/ToolbarDrag.cs`, `AppToolbarZoneMinimumShare`, `AppDropZoneBrush` | 2.5c |
| The owner asked for all existing toolbars to disappear during a drag. I took that to include floating toolbars and other toolbars' sub-toolbars, though neither holds a strip or a square. A zone overlapped by a pushed-back copy dims to 40%. After a drag the zones, the outline and the pushed-back copy fade out, and the other toolbars fade in, over the 120 ms a toolbar takes to slide. A cancel does the same | `Shell/Docking/DockingHost.cs`, `AppDropZoneDimmedOpacity`, `AppDockingMotionMilliseconds` | 2.5d |
| The preview's look: a pushed-back copy of the toolbar is 60% opaque. The outline is 1.5 thick, in the accent blue, with dashes of about 6 and gaps of about 4.5, stretched slightly so a whole number fit around it. Its dashes run clockwise at 24 a second. Over a zone, the zone's blue fades away altogether, and the dragged toolbar and its sub-toolbar are 35% opaque, fading over 120 ms | `Shell/Docking/ToolbarLandingPreview.cs`, `Shell/Docking/MarchingAnts.cs`, `AppLanding*`, `AppToolbarAnchoringOpacity` | 2.5c |
| Sub-toolbars: the same look as a toolbar, with no grips and no right-click menu. One appears at once, with no animation of its own, while whatever it pushes slides. A floating toolbar's doesn't push anchored toolbars. During a drag it stays centred on the held toolbar, even if it would land aligned to a corner. Over a zone there's no outline for where it would land, only the zone's | `AskiiArt.Docking/Solving/ToolbarSolver.SubToolbar.cs`, `Shell/Docking/DockingHost.cs` | 2.5d |
| A dragged toolbar turns as soon as it's over an edge middle's zone, to show what a drop would do, and turns back when it leaves. The pointer keeps its place along the toolbar | `Shell/Docking/DockingHost.cs` | 2.5c |
| Anything the user does slides toolbars to their new places over 120 ms, slowing at the end. Resizing the app window snaps them | `Shell/Docking/LayoutMotions.cs`, `AppDockingMotionMilliseconds` | 2.5c |
| A toolbar's right-click menu works anywhere on it, buttons included: Horizontal and Vertical with a dot on the current one (greyed out on an edge middle), a line, then Hide | `Shell/Docking/ToolbarMenu.cs` | 2.5c |
| Floating toolbars draw over anchored ones, and the one dropped last draws over other floating ones. Dropping one on another just overlaps | `Shell/Docking/DockingHost.cs`, `LayoutEdits.FloatToolbar` | 2.5c |
| A hidden toolbar shown again when its anchor has been taken floats exactly where it would sit with that anchor to itself | `LayoutSolver.WhereAloneOnItsAnchor` | 2.5c |
| Debug → Allow Tiny Window lifts the minimum size until the window closes, to test the fights along an edge. An app window narrower than its sides' windows at their narrowest, which only this reaches, lets the sides overlap, with the left drawn over the right. Nothing more gives way, since the normal minimum width never gets there | `MainWindow.AllowAnySize`, `AskiiArt.Docking/Solving/LayoutSolver.cs` | 2.5c, 2.5g |
| A new window that has to float moves down and right by 24, the same as Float from the menu, while another floating window is exactly where it would go | `WindowOpening`, `AppWindowFloatOffset` | 2.5g |
| The main window opens where it closed last time: same position and size, maximized if it was. If the screen it was on has gone, or its title bar wouldn't be on any screen, it opens in the middle of the main screen, at its saved size made to fit. A window closed full screen opens full screen (from 4.2b) | `Shell/Placement/RememberedWindowPlacement.cs` | 4.1 |
| Clicking a window or toolbar, or closing a menu, hands keyboard focus back to the canvas, unless a text box has it. If the click opened a dialog, the canvas gets it when the dialog closes | `MainWindow.GiveTypingBackToCanvas` | 2.1, 3.6 |
| A damaged settings file: a message says so when the window opens, and the old file is kept with "damaged" in its name. An unreadable saved layout alone resets silently, and one that's readable but wrong is put right | `Settings/AppSettingsFile.cs`, `Shell/Docking/ShellDocking.cs`, `AskiiArt.Docking/Layouts/LayoutRepair.cs` | 2.1, 2.5b |
| Layers panel: a plain list, top layer first, with the active one highlighted. Each row has a visible checkbox, a locked checkbox, a "spaces are see-through" checkbox and the name, which turns grey when hidden. Below it, text buttons that wrap: New, Duplicate, Delete, Rename, Move Up, Move Down, Merge Down | `Layers/LayersPanelView.axaml`, `ToolbarLayout.CreateLayersPanel` | 2.3 |
| A Layer menu between Document and View, with the same items as the buttons. No shortcuts yet | `MenuLayout.cs`, `Layers/LayerActions.cs` | 2.3 |
| A new layer goes above the active one and is called "Layer N", with the first number not in use, counting from how many layers there'll be. A copy goes just above its original, called "… copy", with the same visible and locked settings. Each becomes active | `LayersPanelViewModel` | 2.3 |
| Rename: double-click a row, or Rename. Enter or clicking away keeps the new name, and Esc cancels. An empty name changes nothing. With the panel closed, Rename does nothing | `LayersPanelView`, `LayersPanelViewModel.FinishRename` | 2.3 |
| Deleting needs another layer to remain and the layer unlocked, and the one below it takes over (or above, for the bottom one). No confirmation, since it can be undone | `LayersPanelViewModel` | 2.3 |
| Merge Down needs both layers visible and unlocked. The result keeps the lower layer's name and settings, and the picture doesn't change | `LayersPanelViewModel`, `MergeLayerDown` | 2.3 |
| Typing does nothing on a hidden layer, as on a locked one, and gives no message | `EditingSession.CanEditActiveLayer` | 2.3 |
| Clicking a row or a checkbox doesn't take the keyboard from the canvas. Hiding or locking a row that isn't active leaves the active layer alone | `LayersPanelView`, `MainWindow` | 2.3 |
| The active layer isn't undone, and choosing one doesn't mark the document unsaved, so changing only that and closing asks nothing and loses the choice. The file remembers it from the last save (the owner asked for that part). When the active layer goes away because of an undo, the top one takes over | `EditingSession`, `DocumentFiles` | 2.3 |
| History panel: a plain list, oldest step first and newest at the bottom, below a "Start" row. The current row is highlighted and undone rows are dimmed. A single click jumps, and focus then returns to the canvas | `Editing/HistoryPanelView.axaml` | 2.2 |
| Step names: Typing, Edit Cells, Resize Canvas, Change Font, Change Character Set, Add Layer, Duplicate Layer, Delete Layer, Move Layer, Merge Down, Rename Layer, Show or Hide Layer, Lock or Unlock Layer, Change Space Option, Erase, Change Layer, Change Color Mode (2b.1, not reachable until 2b.3). Backspace and Delete count as Typing, because they merge into the same burst | `Strings.resx`, `TextTool` | 2.2 |
| "Start" stays at the top even after the oldest steps are dropped to save memory, when it means the oldest point still reachable | `HistoryPanelViewModel` | 2.2 |
| A Debug menu (Open Sample Document, Open Color Sample, Open ANSI Test Sample, Open RGB Test Sample, Open Density Sample, Throw Test Exception, Show Frame Rate, Mouse Acts as a Pen at Half Pressure) in Debug builds only | `MenuLayout.cs`, `ShellActions.cs`, `DocumentActions.cs`, `Canvas/CanvasActions.cs`, `Ramps/RampActions.cs` | 0.3, 1.7, 2b.2, 2b.2b, 3.1, 3.7 |
| Debug → Mouse Acts as a Pen at Half Pressure: while ticked, the mouse presses like a pen at half pressure, to try pen pressure without a tablet. It's off at every start and isn't remembered | `Canvas/PointerPressure.cs`, `Canvas/CanvasActions.cs` | 3.7 |
| Debug → Show Frame Rate: at the right of the status bar, plain text such as "144 fps · 1% low 120 · slowest draw 1.2 ms", from the last 2 seconds and refreshed twice a second, or "Canvas idle". It's off at every start and isn't remembered | `Canvas/FrameRate/FrameRateReadout.cs`, `Shell/StatusBarView.axaml`, `AppStatusBarFrameRateMargin` | 2b.2b |
| Shortcuts (Cmd on macOS): New Ctrl+N; Open Ctrl+O; Save Ctrl+S; Save As Ctrl+Shift+S; Quit Ctrl+Q; Undo Ctrl+Z; Redo Ctrl+Shift+Z or Ctrl+Y; Zoom In Ctrl+= (also Ctrl+Shift+= and keypad +); Zoom Out Ctrl+- (keypad -); Actual Size Ctrl+0; Show Grid Ctrl+'; Cut Ctrl+X; Copy Ctrl+C; Paste Ctrl+V; Copy as Text Ctrl+Shift+C; Select All Ctrl+A; Deselect Ctrl+D; Invert Ctrl+Shift+I (for now; the owner may move it); Close Cmd+W (macOS only). Export as Text, Export as ANSI, Copy as ANSI, Grow, Shrink and the two Select Cells commands have none. Delete shows none either: the Delete and Backspace keys do it from the canvas (see "Clipping and Delete") | each feature's `*Actions.cs` | 0.3–1.8, 4.1, 4.3, 4.4, 4.6 |
| The menu shows only an action's first shortcut, so Redo shows Ctrl+Shift+Z on Windows too | `NativeMenuBuilder.cs` | 1.5 |
| About window and unexpected-error dialog (Open Log Folder, Quit, Continue) | `Shell/Dialogs/` | 0.3 |
| A plain yes-or-cancel dialog, with Cancel as the default button | `Shell/Dialogs/ConfirmWindow.axaml` | 1.5 |
| The menu bar on Windows and Linux: Avalonia's built-in menu in a plain strip along the top, not a widget. Its look isn't customized yet | `Shell/MainWindow.axaml` | 2.3 |
| Status bar, a plain strip along the bottom, not a widget: zoom, canvas size, character set, font, cell under the pointer (counted from 0) | `Shell/StatusBarView.axaml` | 1.4, 1.5, 1.6, 2.1 |
| A plain message dialog with OK, for files that can't be opened or saved and for a missing font | `Shell/Dialogs/MessageWindow.axaml` | 1.7 |

### Documents and fonts

| Choice | Where | Step |
|---|---|---|
| New asks for the width, height (80 × 25 to begin with) and characters (ASCII only to begin with, or Unicode) | `Documents/NewDocumentWindow.axaml`, `NewDocumentViewModel` | 1.6 |
| The size boxes take whole numbers from 1 to 4096, and a number outside that is clamped to the nearest limit (shown once you leave the box); above 500 a warning appears under them, and OK still works | `Documents/CanvasSizeFieldsView.axaml` | 1.6, 1.7 |
| Resize Canvas starts at the current size, anchored in the centre. The anchor is a 3 × 3 grid of arrows, and shrinking shows "cells outside the new size will be removed" | `Documents/ResizeCanvasWindow.axaml` | 1.6 |
| The font picker: a search box, one list (the bundled fonts, marked "comes with the app", then fonts loaded from files, then installed fonts), Load from File, and a warning when the selected font isn't monospaced. No preview | `Fonts/FontPickerWindow.axaml` | 1.6 |
| A font file whose family is already available isn't added; the picker says the one already there is used (ADR 0019) | `FontCatalog.AddFile` | 1.6 |
| Fonts loaded from files are remembered by path. If the file is moved, deleted or damaged, its font quietly leaves the picker (with a line in the log) and comes back if the file does. There's no way to remove one from the picker | `FontCatalog`, `RememberedFontFiles` | 1.6, 2.4b |
| Warnings in dialogs are orange text | `AppWarningTextBrush` | 1.6 |

### Files (ADR 0021)

| Choice | Where | Step |
|---|---|---|
| The app starts with an empty, untitled 80 × 25 ASCII-only document | `Hosting/AppServices.cs`, `NewDocumentSettings.Default` | 1.7 |
| The window title is "art.asciiart - AskiiGraphiks Studio", or "Untitled - …" before the first save, with a `*` in front while there are unsaved changes | `Shell/WindowTitle.cs`, `WindowTitle*Format` strings | 1.7 |
| With unsaved changes, New, Open, Open Sample Document and closing the window (also Quit) first ask "Do you want to save the changes to “name”?": Save (the default, Enter), Don't Save, Cancel (Esc). Same button order on every OS. New and Open ask before their own dialogs | `Documents/SaveChangesWindow.axaml`, `DocumentFiles` | 1.7 |
| Save As offers two file types, "AskiiGraphiks document" (.asciiart) and "AskiiGraphiks document, compressed" (.asciiartz), with the document's own first. It suggests the current name (or "Untitled") and starts in the file's folder. A typed .asciiart or .asciiartz decides the variant; a name with no extension gets the chosen type's. On a Mac the dialog itself adds the chosen type's extension to any name, so there the type has to be chosen in the dialog | `AvaloniaDocumentDialogs`, `DocumentFile.ForSavePath` | 1.7, 1.8 |
| Save keeps the variant the file was opened in, even if its name says otherwise | `DocumentFiles` | 1.7 |
| Open shows one file type for both extensions, plus All files | `AvaloniaDocumentDialogs` | 1.7 |
| A file that can't be opened says why in one sentence: not a document, saved by a newer version (with its format number), damaged, or couldn't be read (with the system's reason). A failed save says the system's reason, and the changes stay unsaved | `OpenFailed*`, `SaveFailed*` strings | 1.7 |
| A document whose font isn't available opens in JetBrains Mono, says so once, and the status bar shows "Font Name (not available)" | `DocumentFiles`, `CanvasViewModel.FontText` | 1.7 |

### Output and macOS windows (ADRs 0022, 0023)

| Choice | Where | Step |
|---|---|---|
| Copy as Text copies the visible layers as plain text: every row the canvas's full width, empty cells as spaces, this OS's line breaks between rows and none after the last | `Editing/EditActions.cs`, `TextExporter` | 1.8 |
| Export as Text writes UTF-8 text with `\n` after every row, the last included. It suggests the document's name, starts in its folder, and adds `.txt` to a name without an extension. The document keeps its file, title and unsaved changes. No options yet (line breaks, trimming) | `DocumentFiles.ExportAsTextAsync` | 1.8 |
| Export as ANSI and Copy as ANSI work like their Text versions, with the colours as escape codes (ADR 0044). The save dialog says "Export as ANSI" and offers one file type, "ANSI art" (.ans). Both still work in a monochrome document, writing the art with no codes, as the owner chose | `DocumentFiles.ExportAsAnsiAsync`, `Editing/EditActions.cs`, `AnsiExporter` | 2b.4 |
| Access keys: Ex**p**ort as ANSI (E, A, N and S were taken in the File menu) and Copy as **A**NSI | `Strings.resx` | 2b.4 |
| Access keys: Cu**t**, **C**opy, **P**aste, and Copy as Te**x**t, moved from T, which Cut took as most apps have it | `Strings.resx` | 4.6 |
| On a Mac, closing the window (its close button, or File → Close) closes the document, after asking about unsaved changes, and the app keeps running. A click on the Dock icon then opens a window with a new empty 80 × 25 ASCII-only document | `Shell/MainWindowLifetime.cs` | 1.8 |
| On a Mac, the Dock icon's menu has New and Open. With no window open they open one first; cancelling their dialog leaves that window open with an empty document. With no window, Cmd+N and Cmd+O do nothing | `MenuLayout.DockMenu`, `MainWindowLifetime.RunInWindow` | 1.8 |
| On a Mac, the close button shows a dot while there are unsaved changes, and the title keeps its `*` as well | `Shell/MacOSDocumentEdited.cs` | 1.8 |

### Canvas

| Choice | Where | Step |
|---|---|---|
| 100% zoom means a 16-pixel font; zoom steps from 25% to 800% | `CanvasViewModel.DefaultFontSize`, `ZoomLevels.cs` | 1.4 |
| Colours: grey pasteboard, white or dark paper, black or light ink, faint grid lines, translucent blue hover, following light and dark mode | `AppCanvas*Brush` tokens | 1.4 |
| 64-pixel margin past the zone around the canvas (32 until 4.9b, round the canvas itself) | `AppCanvasMargin` token | 1.4, 4.9b |
| Grid off by default, and not drawn when cells are under 4 device pixels wide (so it depends on display scaling) | `CanvasViewModel`, `CanvasScenePainter.MinimumCellWidthForGrid` | 1.4 |
| Missing glyphs: an orange cell for "drawn with another font", a red cell and a hollow box for "no font has it" | `AppCanvasFallbackGlyphBrush`, `AppCanvasPlaceholderGlyphBrush`, `GlyphRasterizer` | 1.3, 1.4 |
| A wide glyph from the document's font is squeezed sideways to fit its cell; box-drawing and block characters are clipped instead | `GlyphRasterizer` | 1.4 |
| No canvas scrollbars for now (the owner may revise this; see the minimap idea below). Setting `ShowScrollBars` to true on the `CanvasView` in `MainWindow.axaml` brings them back, just inside the docked widgets. The wheel scrolls 50 pixels a notch | `CanvasView.axaml`, `CanvasControl` | 1.4, 2.1 |
| Hand pointer while panning with Space or the middle button | `CanvasControl` | 1.4 |
| A wheel gesture keeps the keys it started with: pressing Cmd during a touchpad glide doesn't zoom (ADR 0018) | `WheelGestureTracker` | 1.5 |
| The busy 500 × 500 sample document, opened from the Debug menu (it was the startup document until 1.7) | `Canvas/SampleDocument.cs` | 1.4, 1.7 |
| The colour sample, from Debug → Open Color Sample: the same rings in RGB, coloured text on the paper on the left and on backgrounds on the right, with a block of test cases near the top-left | `Canvas/ColorSampleDocument.cs` | 2b.2 |
| The ANSI test samples, from Debug → Open ANSI Test Sample and Open RGB Test Sample: a 70 × 19 document that fits an 80 × 24 terminal, with the 16 colours as text and backgrounds, the terminal's own colours beside them, background-only cells and box characters. The RGB one adds two rows round the colour wh| The density sample, from Debug → Open Density Sample: plain text in the current document's font, listing characters from lightest to darkest, which ones came from a fallback font, each one's darkness in percent, each ramp as shipped and as sorted for the font, and each ramp painted across 80 cells from intensity 0 to 1. It replaces the document, as the other samples do | `Ramps/DensitySampleDocument.cs` | 3.1 |
eel | `Canvas/AnsiTestSampleDocument.cs` | 2b.4 |
| Set colours look the same in light and dark mode, so black text is hard to see on dark paper and white text on white paper. Only unset colours follow the theme | `CellColorRendering` | 2b.2 |
| The missing-glyph flags cover a cell's background. The hover highlight, grid and caret keep their theme colours on any background, so the caret can be hard to see on a blue one | `CanvasScenePainter` | 2b.2 |

### Typing (the text tool, ADR 0017)

| Choice | Where | Step |
|---|---|---|
| The Hand tool is active at first, as the owner asked in 4.5 (until then the Text tool was). With the Text tool, Space types a space and Space + drag doesn't pan; with the Eraser, Space + drag pans | `CanvasViewModel`, each tool's `AllowsSpacePanning` | 1.5, 2.4, 4.5 |
| T picks Text and E picks the eraser used last, only while the canvas has the keyboard and no caret is placed. Esc removes the caret, so it's the way from typing to these keys. They aren't shown in the menus | `CanvasView`, `ToolGroup.ShortcutLetter` | 2.4, 3.3, 3.4 |
| The chosen tool stays chosen when New or Open replaces the document, and switching tools removes the caret | `CanvasViewModel.SelectTool` | 2.4 |
| The Eraser: one cell wide until 3.2 gave it sizes, erases as you drag, one stroke is one History step named Erase. Esc during a stroke takes it back and leaves no step. It leaves locked and hidden layers alone, with no message. No special pointer | `Core/Tools/Eraser/EraserTool.cs` | 2.4 |
| The space option is off for new layers. It can be changed on a locked or hidden layer, like visibility. Merge Down unticks it on the merged layer when that's what keeps the picture the same | `LayerProperties`, `MergeLayerDown` | 2.4 |
| The caret is a blue outline around its cell, 2 pixels thick, not blinking | `AppCanvasCaretBrush`, `AppCanvasCaretThickness` | 1.5 |
| Typing overwrites; nothing shifts sideways. At the right edge the caret stays in the last column | `TextTool` | 1.5 |
| Backspace after typing empties the cell before the caret and moves into it. After a click, an arrow key, Home or Enter, at the left edge, or after typing into the last column, it empties the caret's own cell first. Delete empties the caret's cell. Both leave empty cells, not spaces | `TextTool` | 1.5, 1.6 |
| Enter goes to the next row, under the start of the text you're typing. A click starts new text; moving with the keys and typing on the same rows (from its start to just past its end) continues it; typing anywhere else starts new text there | `TextTool.TextBlock` | 1.5, 1.6 |
| Home goes to the first column; End to just past the row's last character; Esc hides the caret | `TextTool` | 1.5 |
| Jumps: 3 cells with Ctrl+arrow (Option+arrow on a Mac), 10 cells with Ctrl+Shift+arrow (Cmd+Option+arrow). Ctrl+Home and Ctrl+End (Cmd+Up and Cmd+Down) go to the top and bottom of the column; on a Mac, Cmd+Left and Cmd+Right are Home and End. Shift+arrow and Alt+arrow do nothing (Shift is kept for selection, and a lone Alt opens the menu bar on Windows and Linux) | `Canvas/ToolKeymap.cs`, `TextTool.ShortJump`, `LongJump` | 1.6, 1.7 |
| The bottom of the column is the canvas's last row, even when the column is empty (End, in contrast, goes just past the row's text) | `TextTool` | 1.6 |
| One undo step per burst of typing; a 1-second pause (2 seconds until 4.1), or moving the caret, starts a new one | `TextTool.TypingPause` | 1.5, 4.1 |
| The canvas scrolls to keep the caret on screen | `CanvasControl` | 1.5 |
| Characters the document's character set doesn't allow are silently skipped | `TextTool` | 1.5 |
| ASCII Only is a check-mark item in the Document menu (the Edit menu in 1.5), and switching to it asks first when it would remove characters | `DocumentActions`, `AsciiOnlyConfirm*` strings | 1.5, 1.6 |
| The Hand tool shows the pan cursor for as long as it's chosen, not only while dragging. Avalonia has no open hand of its own (its Hand is the link pointer), so the pan cursor is the system's open hand on a Mac and the four-way move arrows elsewhere, for Space + drag too | `PlatformTraits.PanCursor`, `Canvas/CanvasControl.cs` | 2b.3a, 2b.3a follow-ups |
| From typing, one Esc goes straight to the Hand tool and the caret goes with it, rather than a first Esc removing the caret | `Canvas/CanvasView.axaml.cs` | 2b.3a |
| Colors toolbar (Brush Options until 3.2), as the owner sketched it: "FG:", a swatch button, a small dot, "BG:" and a swatch button. The chosen swatch looks pressed. Each swatch's tooltip names its colour (such as "FG: Red", or a hex code in RGB documents) and says what clicking, X and D do. It sits in the top-right corner by default, in the owner's layout from 3.2 | `Painting/ColorsToolbar.axaml`, `Shell/Docking/ShellDefaultLayout.cs` | 2b.3a follow-ups, 3.2 |
| A colour of None shows as an empty square with a red diagonal slash, top-left to bottom-right, on the Colors toolbar's swatches and the Swatches window's None button | `Painting/ColorSwatch.cs`, `AppColorNoneSlash*` tokens | 2b.3a follow-ups |
| Swatches window: a line saying which colour it changes, the 16 ANSI colours as small squares in rows that wrap, named in tooltips, and a None button. Monochrome documents show only a note | `Painting/SwatchesView.axaml` | 2b.3a |
| Color window: Avalonia's colour picker with its alpha, palette and accent parts hidden, under a line saying which colour it changes. Only RGB documents get the picker; the others show a note. While the colour is None it shows the last colour picked, white at first | `Painting/ColorPanelView.axaml` | 2b.3a |
| Color and Swatches aren't in the default layout. They open from the Window menu, where the docking system puts any window that has no place yet | `Shell/Docking/ShellDockingIds.cs` | 2b.3a |
| The Colors toolbar's swatches and the colour windows' buttons never take keyboard focus, so X and D keep working on the canvas after a click on them | the `Painting` views | 2b.3a |
| **D, which sets both colours to None, is temporary**: a stand-in until the owner designs the shortcuts. The Colors toolbar's swatch tooltips say so | `Canvas/CanvasViewModel.cs` (`ResetColorsLetter`), `ColorsToolbarSwatchTipFormat` | 2b.3a |
| Backspace and Delete with the text tool erase the glyph but keep the cell's background | `Core/Tools/Text/TextTool.cs` | 2b.3a |
| In an RGB document an ANSI swatch stays an ANSI colour, shows as its hex code on the Colors toolbar, and is typed as that RGB value | `Painting/PaintColorsViewModel.cs` | 2b.3a |
| The colour mode is three check-mark items in the Document menu after ASCII Only (the roadmap first said an Edit → Color menu). Switching asks first when it would convert or remove colours | `Documents/ColorModeActions.cs`, `ColorModeConfirm*` strings | 2b.3a |
| The New dialog's colour choice is three radio buttons under "Colors", Monochrome first and chosen | `Documents/NewDocumentWindow.axaml` | 2b.3a |
| Clicking a swatch on the Colors toolbar while the FG or BG Brush is chosen switches between those two brushes too, since it's one choice. With any other tool, the ramp Brush included, it only chooses the colour | `Painting/ColorBrushTargetSync.cs` | 2b.3b, 3.3 |
| The FG brush leaves cells without a glyph alone, and a colour of None takes the cell's text colour or background away | `Core/Tools/Brush/ColorBrushTool.cs` | 2b.3b |
| A Brush stroke is one undo step named "Paint" | `Strings.resx` (`UndoStepPaint`) | 2b.3b |
| Esc during a Brush stroke takes the stroke back; Esc while picking with Alt gives back the colour from before. On Windows, Alt+Esc is the system's (it sends the window to the back), so Alt is let go first, with the mouse button still held | `Core/Tools/Brush/ColorBrushTool.cs`, `BrushTool.cs`, `Core/Tools/Picking/CellPicker.cs` | 2b.3b |
| Dragging with Alt held keeps picking colours from the cells under the pointer | `Core/Tools/Picking/CellPicker.cs` | 2b.3b |
| Alt+click in a monochrome document does nothing, so the chosen colour isn't lost; painting there does nothing either | `Core/Tools/Picking/CellPicker.cs`, `Core/Tools/Brush/ColorBrushTool.cs`, `BrushTool.cs` | 2b.3b |
| No eyedropper pointer while Alt is held: the normal pointer stays | `Canvas/CanvasControl.cs` | 2b.3b |
| Alt+click picks colours up in the brushes, and since 5.6 the Eyedropper does too (ARCHITECTURE §8.7) | `Core/Tools/Picking/CellPicker.cs` | 2b.3b, 5.6 |

### Brush sizes (step 3.2, ADR 0047)

| Choice | Where | Step |
|---|---|---|
| Tool Options toolbar: for a number, its name, a slider and the value; for a choice, its name and a plain text toggle button per value. A tool with no options shows "No options". In a vertical toolbar the options stack downwards, but each one stays a row. The slider never takes keyboard focus, and has no tick marks or room kept for them | `ToolOptions/ToolOptionsToolbar.axaml` | 3.2 |
| The brush outline is drawn in the caret's colour and thickness, just inside the cells it goes around, and replaces the hover highlight while the Brush or Eraser is chosen. It follows the pointer off the canvas too, since a big brush can reach in from outside | `Canvas/Rendering/CanvasSceneBuilder.cs`, `CanvasScenePainter.cs` | 3.2 |
| An even size, which has no middle cell, leans towards the half of the cell the pointer is in | `Core/Tools/Footprints/BrushFootprint.cs` | 3.2 |
| Circles take the cells whose centres fall inside a slightly shrunk ellipse, so size 3 is a plus and sizes 4 and 5 have their corners cut | `Core/Tools/Footprints/BrushFootprint.cs` | 3.2 |
| A perceptual brush is `size` cells wide and as many cells tall as looks the same on screen (about half as many in most fonts), rounded and at least 1 | `Core/Tools/Footprints/BrushFootprint.cs` | 3.2 |
| A size changed with `[` or `]` in the middle of a stroke takes effect on the next stroke | `Core/Tools/Brush/BrushTool.cs`, `ColorBrushTool.cs`, `Eraser/EraserTool.cs` | 3.2 |
| Defaults the owner agreed: size 1, from 1 to 100, Circle, Perceptual; `[` and `]` change the size by 1. The brushes and the erasers each share their own size and shape (3.3, 3.4), and they aren't remembered between runs until 3.5 | `Core/Tools/Footprints/BrushTipOptions.cs` | 3.2 |
| The Window menu lists "Tool O_ptions Toolbar" and "C_olors Toolbar" after the other toolbars' items | `Strings.resx`, `Shell/Menus/MenuLayout.cs` | 3.2 |
| **Below a window about 1,750 px wide,** the default bottom row (View, Tools, Edit) doesn't fit beside the widgets, so View and Edit shrink and scroll. The owner will decide what to change | `Shell/Docking/ShellDefaultLayout.cs` | 3.2 |

### Tool groups and the ramp Brush (step 3.3, ADR 0049)

| Choice | Where | Step |
|---|---|---|
| The Tools toolbar has one plain text toggle per tool group, labelled with the group's name. The Brush group's button and the ramp Brush are both called "Brush" | `Shell/Toolbars/ToolbarLayout.cs`, `Strings.resx` (`ToolGroupBrush`, `ToolBrush`) | 3.3 |
| A group with more than one tool shows a sub-toolbar of plain text toggles, one per tool in the group's order, which is also the order of keys 1–9. A group with one tool has none, and in it key 1 chooses the tool it already has | `Canvas/ToolGroupSubToolbar.cs`, `Canvas/CanvasViewModel.cs` | 3.3 |
| Choosing a group brings back its last tool, until the app closes; at first it's the group's first tool | `Canvas/CanvasViewModel.cs` | 3.3 |
| Tool Options: a choice with more than two values is a dropdown, not a row of buttons, unless the option asks for buttons, as the selection tools' Mode does. Each item in the open list shows its name, then any detail in grey, such as a ramp's characters; the closed box shows only the name, since the Fine ramp's 70 characters would make the toolbar very wide. A value that can't be chosen yet is greyed out. Neither the dropdown nor its items take the keyboard, so the arrow keys can't move through an open list | `ToolOptions/ToolOptionItems.cs`, `ToolOptionsToolbar.axaml` | 3.3 |
| Tool Options: a percentage shows as "50%", and the value beside a slider has room for "100%" (`AppToolOptionsValueWidth` is 36) | `ToolOptions/ToolOptionItems.cs`, `Theme/Tokens.axaml` | 3.3 |
| Tool Options: when the tool can't work, a warning in orange text follows the options. For a ramp an ASCII document can't hold it reads "This ramp needs a Unicode document", and the ramp stays listed | `ToolOptionsToolbar.axaml`, `Strings.resx` (`ToolWarningRampDoesNotFit`) | 3.3 |
| Tool Options is as tall as the other toolbars: its choice buttons and dropdowns have the toolbar buttons' padding, the Fluent dropdown's minimum height is turned off, and "No options" is spaced like a button | `ToolOptionsToolbar.axaml` | 3.3 |
| The ramp Brush's defaults: the Standard ramp, Intensity 100%, Softness 50%, Blend. The three brushes share one size and shape; the erasers have their own. The ramp is shared with the Soft Eraser (3.4) | `Core/Tools/Brush/RampBrushOptions.cs`, `RampStrokes/RampOptions.cs`, `BrushTool.cs` | 3.3 |
| Blend mode lists Blend, then Replace and Darken greyed out, as the owner asked for a proof of concept | `Core/Tools/Brush/RampBrushOptions.cs` | 3.3 |
| The soft edge fades along an S-shaped curve (smoothstep), so there's no visible step where the fade starts | `Core/Tools/Footprints/BrushFalloff.cs` | 3.3 |
| In one stroke a cell blends once, with the strongest weight the brush gave it, so scrubbing doesn't keep darkening it. A second stroke pushes it further | `Core/Tools/Brush/BrushTool.cs` | 3.3 |
| A cell whose level doesn't change keeps its glyph, so a letter that isn't in the ramp survives a light pass, but it takes the colours. Every glyph the stroke reaches takes them in full, even at the faintest edge of a soft tip, since colours don't blend. An empty cell the brush leaves empty keeps its background | `Core/Tools/Brush/BrushTool.cs` | 3.3 |
| A glyph that measures exactly halfway between two levels counts as the lighter one | `Core/Ramps/Ramp.cs` | 3.3 |
| Esc during a ramp Brush stroke takes the stroke back, and Alt+click with the ramp Brush picks both colours; in a monochrome document it picks nothing | `Core/Tools/Brush/BrushTool.cs` | 3.3 |

### Erasers (step 3.4, ADR 0050)

| Choice | Where | Step |
|---|---|---|
| The Eraser group's sub-toolbar and keys 1–3: Eraser, Soft Eraser, BG Eraser. The group's button is called "Eraser", like its first tool, as the Brush group's is. E brings back the eraser used last | `Core/Tools/BuiltInToolGroups.cs`, `Strings.resx` (`ToolGroupEraser`, `ToolSoftEraser`, `ToolBackgroundEraser`) | 3.4 |
| The Soft Eraser's defaults: Strength 100%, Softness 50%. Its Softness is its own, not the Brush's. Tool Options shows Size, Shape, Proportions, Ramp, Strength, Softness | `Core/Tools/Eraser/SoftEraserOptions.cs`, `SoftEraserTool.cs` | 3.4 |
| Strength is how far one stroke takes the middle of the tip towards empty: 100% empties it, 50% halves its darkness. Every stroke lightens a glyph it reaches at least one level, unless Strength is 0, so a low Strength still clears. The owner chose this after testing 3.4, and will look at it again in M8 | `Core/Tools/RampStrokes/RampStroke.cs` | 3.4 |
| In one stroke a cell lightens once, so scrubbing doesn't keep lightening it. A second stroke lightens it further | `Core/Tools/RampStrokes/RampStroke.cs` | 3.4 |
| A lightened glyph keeps its text colour and background, and one lightened to nothing leaves its background. Empty cells aren't touched. A letter that isn't in the ramp counts as the level that measures nearest, so it turns into a lighter ramp character | `Core/Tools/Eraser/SoftEraserTool.cs` | 3.4 |
| With a ramp the document can't hold, the Soft Eraser erases nothing and shows the Brush's warning | `Core/Tools/RampStrokes/RampOptions.cs` | 3.4 |
| The BG Eraser has only Size, Shape and Proportions. In a monochrome document it stays listed, erases nothing, and Tool Options says "This document has no background colours" in orange | `Core/Tools/Eraser/EraserTool.cs`, `Strings.resx` (`ToolWarningNoBackgrounds`) | 3.4 |
| All three erasers name their History step "Erase", and Esc during a stroke takes it back | `Core/Tools/Eraser/` | 3.4 |

### Ramps window and remembered settings (step 3.5, ADR 0052)

| Choice | Where | Step |
|---|---|---|
| The Ramps window starts closed and opens from Window → Ramps. It's one column that scrolls: the list of ramps (at most 200 tall), each with its name and characters; buttons New, Duplicate, Delete, Sort by Darkness, Import…, Export…; the editor (Name, Characters, Lightest level, Preview); then Generate | `Ramps/RampsPanelView.axaml`, `Shell/Toolbars/ToolbarLayout.cs`, `AppRampsListMaxHeight`, `AppRampsPanelPadding` | 3.5 |
| Ramp characters show in a common monospaced font (Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono), not the document's font | `AppRampTextFontFamily` | 3.5 |
| The preview is the ramp painted from no ink to full, 48 characters wide on 3 rows. An empty lightest level shows as a space | `Ramps/RampsPanelViewModel.cs` | 3.5 |
| A built-in ramp shows read-only, with a note that it can be duplicated. Delete and Sort by Darkness are greyed out for it | `Ramps/RampsPanelView.axaml`, `Strings.resx` (`RampBuiltInNote`) | 3.5 |
| New starts with the Standard ramp's characters and is called "New ramp". A duplicate is called "<name> copy", and a generated ramp "Generated ramp". A taken name gets " 2", " 3" and so on. New, Duplicate, Import and Generate choose the ramp they add | `Ramps/RampsPanelViewModel.cs`, `Strings.resx` | 3.5 |
| Names are unique ignoring case and spaces around them, and the built-in names are taken. A name or characters that can't be used stay in the box with the reason below in orange, and the ramp keeps its last good version | `Ramps/RampsPanelViewModel.cs`, `Core/Ramps/RampLibrary.cs` | 3.5 |
| Deleting a ramp chooses the one that took its place in the list, or the one before when it was last | `Ramps/RampsPanelViewModel.cs` | 3.5 |
| Generate starts with the printable ASCII characters, without the space, and picks 10, from 1 to 100 | `Ramps/RampsPanelViewModel.cs`, `Core/Ramps/RampGenerator.cs` | 3.5 |
| Import lists every file it couldn't read in one message, with the reason. Export suggests the ramp's name as the file name | `Ramps/RampsPanelViewModel.cs`, `Ramps/AvaloniaRampFileDialogs.cs` | 3.5 |
| Tool Options' Ramp dropdown lists the user's ramps after the built-in ones, each with its characters | `Core/Tools/RampStrokes/UserRampChoices.cs` | 3.5 |
| Ramps are saved as soon as they change. Tool options, each group's last tool and the colours are saved when the window closes, so stopping the app from the IDE forgets that run's changes | `Ramps/RememberedRamps.cs`, `Canvas/RememberedToolState.cs` | 3.5 |

### Character Brush and Characters window (step 3.6, ADR 0053)

| Choice | Where | Step |
|---|---|---|
| The Characters window starts closed and opens from Window → Characters, or by clicking the character box in Tool Options. It's one column that scrolls: buttons Duplicate, Delete, Import…, Export…; the set dropdown; a note; the grid of characters; the editor (Name, Characters) for a user set; then "New set from these characters" with a text box and Add | `Characters/CharactersPanelView.axaml`, `Shell/Toolbars/ToolbarLayout.cs`, `AppCharactersPanelPadding` | 3.6 |
| There's no New button: Add is how a set is made, from the characters typed next to it. The new set is called "New set" (" 2", " 3" when taken) and chosen, and the box empties | `Characters/CharactersPanelViewModel.cs` | 3.6 |
| The dropdown lists Recent, then the user's sets (oldest first), then the built-in sets. The window opens on Recent when it has characters, and on Basic Latin otherwise | `Characters/CharactersPanelViewModel.cs` | 3.6 |
| Recent is the 16 characters the Character Brush painted with last, newest first. Choosing a character without painting doesn't add it | `Core/GlyphSets/RecentGlyphs.cs` | 3.6 |
| In typed characters, spaces and line breaks only separate them, and a repeat counts once. The Characters box keeps what was typed while the set gets the cleaned-up characters | `Core/GlyphSets/GlyphSet.cs`, `Characters/CharactersPanelViewModel.cs` | 3.6 |
| The grid shows characters as 32 × 32 buttons in the ramp font (`AppRampTextFontFamily`), not the document's font. The chosen character is highlighted blue. Hovering shows its code point, such as "U+0041" | `AppCharacterButtonSize`, `AppChosenCharacterBrush`, `Strings.resx` (`CharacterTooltipFormat`) | 3.6 |
| In an ASCII document, the characters it can't hold are greyed out and can't be clicked, with a note saying why | `Characters/CharactersPanelView.axaml`, `Strings.resx` (`CharacterSetUnavailableNote`) | 3.6 |
| A built-in set hides the characters no font on the computer can draw. If none can be drawn, a note says so | `Hosting/AppServices.cs`, `Strings.resx` (`CharacterSetNoneDrawable`) | 3.6 |
| Recent and built-in sets show read-only, with a note that they can be duplicated. Duplicate and Export copy what the set shows, so a built-in set's copy leaves out the hidden characters. A copy is called "<name> copy" | `Characters/CharactersPanelViewModel.cs`, `Strings.resx` | 3.6 |
| Delete asks first, then chooses the set that took its place. Import lists every file it couldn't read in one message; Export suggests the set's name as the file name | `Characters/CharactersPanelViewModel.cs` | 3.6 |
| Tool Options shows the Character Brush's character in a small button after the tip options; clicking it shows the Characters window | `ToolOptions/ToolOptionsToolbar.axaml` | 3.6 |
| The Character Brush's History step is "Paint", like the other brushes' | `Core/Tools/Brush/CharacterBrushTool.cs` | 3.6 |

### Pen pressure (step 3.7, ADR 0054)

| Choice | Where | Step |
|---|---|---|
| A pen's pressure scales how strongly the Brush and the Soft Eraser cover each cell, linearly, with no setting to turn it off. A mouse or touch presses fully. The other tools ignore pressure | `Core/Tools/RampStrokes/RampStroke.cs`, `Canvas/PointerPressure.cs` | 3.7 |
| Pressing harder without moving paints further where the pen is. The line from one pointer report to the next takes the newer report's pressure | `Core/Tools/RampStrokes/RampStroke.cs` | 3.7 |
| The pen's eraser end and side buttons do nothing special: the eraser end paints like the tip | `Canvas/CanvasControl.cs` | 3.7 |

### Selection (step 4.1, ADRs 0055, 0057, 0058)

| Choice | Where | Step |
|---|---|---|
| The selection outline: black dashes on white, 1 logical pixel thick, each dash and gap 4 pixels, along the inside of the outer cells, the same in light and dark mode | `AppCanvasSelection*` tokens, `Canvas/Rendering/CanvasScenePainter.cs` | 4.1 |
| The dashes run clockwise round the selection at 12 logical pixels a second, a device pixel at a time. They run whenever there's a selection, also while the app is in the background, and stop with none | `AppCanvasSelectionAntsSpeed`, `Canvas/CanvasControl.cs` | 4.1 |
| The outline is drawn over the grid and under the hover highlight, the caret and the brush outline | `Canvas/Rendering/CanvasScenePainter.cs` | 4.1 |
| A Select menu between Edit and Document, with Select All (Ctrl+A) and Deselect (Ctrl+D). Deselect is greyed out when nothing is selected | `Shell/Menus/MenuLayout.cs`, `Selection/SelectionActions.cs` | 4.1 |
| The Select group is on M, and its button sits after Hand on the Tools toolbar. Its sub-toolbar shows Rectangle Select, Ellipse Select, Lasso, Polygonal Lasso and Magic Wand, on keys 1 to 5, as text buttons. W picks the Magic Wand directly | `Core/Tools/BuiltInToolGroups.cs`, `Shell/Toolbars/ToolbarLayout.cs` | 4.1, 4.2, 4.3 |
| Rectangle Select: dragging shows the rectangle's outline in place of the selection until release. A click that doesn't reach another cell deselects (when replacing, from 4.2). Dragging back to the first cell selects that one cell. Starting off the canvas works; a drag wholly off it deselects | `Core/Tools/Selecting/RectangleSelectTool.cs` | 4.1 |
| Rectangle Select: Esc during a drag cancels it, and switching tools mid-drag cancels it too. The pointer is the normal arrow | `Core/Tools/Selecting/RectangleSelectTool.cs` | 4.1 |
| Step names: Rectangle Select, Select All, Deselect. Resizing the canvas keeps its one Resize Canvas step, which moves the selection too | `Strings.resx` | 4.1 |
| New and Open start with nothing selected | `Core/Editing/EditingSession.cs` | 4.1 |
| Ctrl+A, Ctrl+Z and Ctrl+Y (and Copy, Cut and Paste, when they come) go to a text box that has the keyboard, not the document, from the keys and from the menu. Edit → Undo is available while typing in a text box, even with nothing to undo in the document | `Shell/TextBoxes/TextBoxFirstCommand.cs` | 4.1 |
| Undo in a text box takes away a burst of typing at a time. A pause of 1 second, moving the caret, or switching between typing and deleting starts a new step. A paste is a step of its own, and typing over a selection starts a step that the typing after it carries on. Undo selects the characters it brings back. Each box keeps 1000 steps | `Shell/TextBoxes/TypingHistory.cs` | 4.1 |

### Selection tools and combine modes (step 4.2, ADR 0060)

| Choice | Where | Step |
|---|---|---|
| Tool Options shows the selection tools' **Mode** as four text buttons: Replace, Add, Subtract, Intersect. All four tools share it, and it's remembered between runs. A key held at the press picks another mode for that gesture only, and the buttons don't change | `Core/Tools/Selecting/SelectionToolOptions.cs` | 4.2 |
| Rectangle and Ellipse Select: Shift pressed during a drag makes the box look square on screen, and Alt draws it from the first cell outwards. They take effect as soon as the key goes down or up, without moving the pointer. A key held since the press doesn't shape the box until it's let go and pressed again. From the middle, a square keeps odd sides so it stays centred | `Core/Tools/Selecting/BoxSelectGesture.cs` | 4.2 |
| A click with Shift, Alt or a Mode other than Replace does nothing; only a Replace click deselects | `Core/Tools/Selecting/SelectionCombiner.cs` | 4.2 |
| Rectangle and Ellipse Select outline the selection they'd make, combined with the old one, while dragging. The lassos showed only their line until 4.2b, which previews theirs too | `Core/Tools/Selecting/*` | 4.2 |
| The lassos' line: a 1-pixel black line along a white one three times as wide, rounded, antialiased, drawn over everything else on the canvas. It isn't closed while drawing | `Canvas/Rendering/CanvasScenePainter.cs` | 4.2 |
| Lasso: a point is added each time the pointer moves a fifth of a cell. Releasing joins the end to the start. Esc during the drag cancels it | `Core/Tools/Selecting/LassoTool.cs` | 4.2 |
| Polygonal Lasso: a click adds a corner exactly where clicked, not snapped to a cell. It finishes on a click on the first corner's marker (once there are three corners; from 4.2b, before which it was the first corner's cell), a double-click or Enter. Backspace, or Undo since 5.5, removes the last corner, and removing the only one cancels. Esc or switching tools cancels. Space + drag pans between clicks. Finishing with fewer than three corners counts as a click | `Core/Tools/Selecting/PolygonalLassoTool.cs` | 4.2 |
| Step names: Ellipse Select, Lasso, Polygonal Lasso, whatever the mode | `Strings.resx` | 4.2 |
| All four tools use the normal arrow pointer | `Canvas/CanvasControl.cs` | 4.2 |
| On Windows and Linux, letting go of Alt pressed during a drag doesn't open the menu bar. Alt pressed between Polygonal Lasso clicks still does, since the tool doesn't use it there | `Canvas/AltClickMenuGuard.cs` | 4.2 |

### Selection overlay (step 4.2b, ADR 0061)

| Choice | Where | Step |
|---|---|---|
| Hatching over every cell that isn't selected, whatever the tool: stripes rising to the right, black and white side by side like a zebra's, each 8 logical pixels wide, with no gaps. In light mode the black is at 33% and the white at 4%, and in dark mode both are at 6% (the owner's values, set after 4.4's testing). In 4.4 both were at 15% in both modes, in 4.3 they were 12 pixels at 40%, and before that thin lines with gaps (a black line at 28% beside a white one at 35%). It moves to the top left at the outline's dash speed (0.6 times it before 4.2c). None while nothing is or was selected; while a gesture would leave nothing, it covers every cell not being deselected | `AppCanvasSelectionHatch*` tokens, `Canvas/Rendering/SelectionHatchBuilder.cs` | 4.2b, 4.2c, 4.3, 4.4, 4.5 |
| The hatching moves half a device pixel at a time along a row, smoothed, so it glides (an eighth of a pixel from 4.2c to 4.4, as the owner set after 4.4's testing, and a whole pixel before 4.2c). When it stops during Subtract or Intersect, it carries on from where it stopped afterwards | `AppCanvasSelectionHatchStepsPerPixel`, `Canvas/Rendering/SelectionMotion.cs`, `PausableClock.cs` | 4.2b, 4.2c, 4.5 |
| With the grid on, it shows at 40% under that hatching and at 70% under Subtract's and Intersect's. A grid line belongs to the cell to its right or below it | `AppCanvasGridUnder*` tokens, `SelectionHatchBuilder.BuildGridShade` | 4.2b |
| The hatching repeats from the canvas's corner and keeps its size on screen at every zoom, so it stays put on the art while it scrolls but doesn't line up with the cells | `Canvas/Rendering/CanvasScenePainter.cs` | 4.2b |
| The hatching leaves out the cell under the pointer, so the hover highlight shows over it with no stripes through it (before 4.4 the stripes showed through) | `Canvas/Rendering/CanvasScenePainter.cs` | 4.4 |
| Every selection tool previews exactly what letting go now would give. The Polygonal Lasso's preview counts the pointer as a corner, as a double-click there would, or leaves it out while the pointer is on the first corner's marker | `Core/Tools/Selecting/SelectionPreview.cs`, `PolygonalLassoTool.cs` | 4.2b |
| An undo or redo during a selection tool's gesture shows its effect at once, and the gesture carries on, combining with the selection the undo brought back. After Esc, an undo brings no preview back | `Core/Tools/Selecting/SelectionCombiner.cs` | 4.2c |
| Outlines in three strengths: lines that would stay run in full colour, the shape's other lines show at 35%, and the old selection's at 15% (14% before the owner's values after 4.4) | `Canvas/Rendering/SelectionDisplay.cs`, `AppCanvasSelectionFaintOpacity`, `AppCanvasSelectionVanishingOpacity` | 4.2b, 4.5 |
| Replace: the new outline running, over the old one at 15%. Add: the result's outline running, over the shape's lines inside it at 35% and the old selection's at 15% | `Canvas/Rendering/SelectionDisplay.cs` | 4.2b |
| Subtract: desaturated red dashes on dark red round the shape, running: #CC4444 in light mode (the owner's, after 4.4) and #FF9C96 in dark mode (#FF3B30 before 4.3); the cells it would deselect hatched the other way in red (#FF3B30) and dark red stripes at 40% (75% before 4.3), each stripe's colour itself at 87% in light mode (the owner's), moving to the bottom left at the dash speed; the old selection's outline at 35% where it stays and 15% where it goes | `AppCanvasSelectionSubtract*` tokens | 4.2b, 4.3, 4.5 |
| Intersect: somewhat desaturated light blue dashes on dark blue, #9999F2 in light mode (the owner's, after 4.4) and #9DC0F2 in dark mode (#2F8CFF before 4.3), at 35% round the shape and running round what stays; the cells it would deselect hatched the other way in blue (#2F8CFF) and dark blue stripes at 40% (75% before 4.3), each stripe's colour itself at 87% in light mode (the owner's), moving to the bottom left at the dash speed (0.6 times it before 4.2c); the old selection's outline at 15% | `AppCanvasSelectionIntersect*` tokens | 4.2b, 4.2c, 4.3, 4.5 |
| Only bright outlines run; the others stay still | `Canvas/Rendering/CanvasSceneBuilder.cs` | 4.2b |
| A Lasso or Polygonal Lasso with fewer than three points counts as a click: it deselects when replacing and otherwise changes nothing. Any other shape combines, even one with no cells. A gesture that leaves nothing selected shows in History as Deselect | `LassoTool.cs`, `PolygonalLassoTool.cs`, `SelectionCombiner.cs` | 4.2b |
| Both lassos: a closing line from the end of the line back to its start, black dashes 4 pixels long on a white line three times as wide, both at 35% (25% before the owner's values after 4.4). The lassos' own line stays black on white whatever the mode | `AppCanvasSelectionClosingLineOpacity`, `Canvas/Rendering/CanvasScenePainter.cs` | 4.2b |
| Polygonal Lasso: each corner after the first has a white dot ringed in black, with a radius of 3.5 logical pixels, at 85%. The first corner has a white disc of radius 8 with a black ring and dot; once there are three corners and the pointer is on it, it turns black with a white ring and dot, and the line snaps to its middle. A click anywhere on it finishes the shape | `AppCanvasCornerMarker*`, `AppCanvasFinishMarkerRadius` tokens | 4.2b |

### Magic Wand and selection commands (step 4.3, ADR 0063)

| Choice | Where | Step |
|---|---|---|
| Tool Options for the Magic Wand: the shared Mode buttons, then **Area** (Contiguous, Global) and **Sample** (Active Layer, Visible Layers) as two-button toggles, **Match** as a dropdown (Same Cell since 5.6, Same Glyph, Lightness, Text Color, Background Color) and **Tolerance** as a slider from 0 to 100%. Defaults: Contiguous, Active Layer, Same Glyph, 10%. Remembered between runs | `Core/Tools/Selecting/MagicWandOptions.cs`, `Core/Tools/Matching/CellMatchOptions.cs`, `Strings.resx` | 4.3, 5.6 |
| The press previews what the click would select at once; letting go selects it. Dragging sideways before letting go changes the tolerance by 1% for every 2 logical pixels from the press, right raising it and left lowering it, and the slider follows. Up and down do nothing. The drag moves the slider in Same Cell and Same Glyph too, where tolerance does nothing. Esc or switching tools cancels and puts the tolerance back | `Core/Tools/Selecting/MagicWandTool.cs`, `Core/Tools/Matching/CellMatchOptions.cs` (`PixelsPerToleranceStep`) | 4.3 |
| A click off the canvas counts as a click on nothing: it deselects when replacing and otherwise changes nothing. The pointer is the normal arrow | `MagicWandTool.cs` | 4.3 |
| Matching: a space and an empty cell count as the same blank. Lightness compares how much ink each glyph puts on its cell in the document's font, a blank having none. Text and background colours match when each of red, green and blue is within the tolerance (10% is about 26 of 255); an ANSI colour counts as its standard VGA colour; the default text colour and no background match only themselves; blank cells match only each other by text colour, and by Same Cell only those with the same background | `Core/Tools/Matching/CellMatchSample.cs` | 4.3, 5.6 |
| Contiguous joins cells along their sides, never only at a corner | `CellMatchSample.cs` | 4.3 |
| Grow and Shrink go one cell all round, corners included, with no dialog yet. Shrink keeps cells along the canvas's edges, so Select All then Shrink changes nothing. Both are greyed out while nothing is selected | `Core/Selection/SelectionMask.cs`, `Selection/SelectionActions.cs` | 4.3 |
| Select Cells with Glyphs takes the active layer's cells holding a character other than a space; Select Cells with Background Color takes those with a background. Both replace the selection, whatever the Mode | `Core/Selection/SelectionEdits.cs` | 4.3 |
| Menu names: Invert, Grow by 1 Cell, Shrink by 1 Cell, Select Cells with Glyphs, Select Cells with Background Color. Step names: Magic Wand, Invert Selection, Grow Selection, Shrink Selection, Select Cells with Glyphs, Select Cells with Background Color | `Strings.resx` | 4.3 |

### Clipping and Delete (step 4.4, ADR 0065)

| Choice | Where | Step |
|---|---|---|
| While anything is selected, the Brush, FG Brush, BG Brush, Character Brush, Eraser, Soft Eraser, BG Eraser and Text tool change only the selected cells; the brush outline still shows its full size. A stroke that touches no selected cell adds nothing to History | `Core/Editing/EditingSession.cs` (`EditCellsInSelection`), `Core/Commands/CellEditBuilder.cs` | 4.4 |
| Text tool: characters typed outside the selection aren't written, but the caret moves on as if they were. Backspace and Delete outside it erase nothing, and the caret still moves | `Core/Tools/Text/TextTool.cs` | 4.4 |
| Edit → Delete, under Copy as ANSI after a separator, empties the active layer's selected cells (character, text colour and background) and keeps the selection. One undo step named Delete, or none when the cells are empty already | `Selection/SelectionActions.cs`, `Core/Selection/SelectionContents.cs`, `Shell/Menus/MenuLayout.cs` | 4.4 |
| The Delete and Backspace keys do the same on the canvas with any tool, except while the Text tool's caret shows, where they edit the text as before. In text boxes they edit the box | `Canvas/CanvasView.axaml.cs` | 4.4 |
| Delete is greyed out, and the keys do nothing, while nothing is selected or the active layer is locked or hidden | `Selection/SelectionActions.cs` | 4.4 |

### Move tool (step 4.5, ADR 0066)

| Choice | Where | Step |
|---|---|---|
| The Move tool is on V, after Hand in the Tools menu and on the Tools toolbar. The button's label was "Move" until 5b.3a, and is now its group's, "Transform" | `Core/Tools/BuiltInToolGroups.cs`, `Strings.resx` (`ToolMove`) | 4.5 |
| Over the cells a drag would move (the selected ones, or anywhere on the canvas when nothing is selected) the pointer is the pan cursor's shape: the four-way arrows on Windows and Linux, the open hand on macOS. Elsewhere, and on a locked or hidden layer, it's the normal arrow | `MoveTool.CursorAt`, `Canvas/CanvasControl.cs` (`UpdateCursor`), `PlatformTraits.PanCursor` | 4.6 |
| Shift+arrow nudges by 10 cells. During a drag the arrow keys do nothing | `Core/Tools/Moving/MoveTool.cs` (`FarStep`), `Canvas/ToolKeymap.cs` | 4.5 |
| The step is called Move, for a copy too. A drag that ends where it began, or a click on a selected cell, makes no step. A click on an unselected cell is a Deselect step | `Strings.resx` (`UndoStepMove`), `Core/Tools/Moving/FloatingMove.cs`, `MoveTool.cs` | 4.5, 4.8 |
| Alt at the press copies, and always starts a new move, so each Alt-drag during a move leaves another copy behind | `MoveTool.cs` | 4.5 |
| Cells moved off the canvas come back if they're moved back on before the move ends, and are lost when it ends. Since 4.9 the outline follows them past the canvas and stays there (see below) | `FloatingMove.cs`, `Core/Selection/SelectionMask.cs` (`MovedWithin`) | 4.5, 4.9 |
| A save doesn't end a move, and nor does an undo or redo of its own steps. Enter, another tool, another active layer, or any other edit, undo or selection change does | `Core/Tools/Moving/CellMover.cs` | 4.5, 4.8 |
| On a locked or hidden layer the Move tool does nothing, and the arrow keys aren't used | `MoveTool.cs` | 4.5 |
| Not built: moving only the outline without the cells | | 4.5, 4.8 |
| The Tools toolbar's text buttons now need about 590 pixels, about 50 more than it gets in a window 1920 wide, so there it scrolls until the icon buttons arrive | `Shell/Toolbars/ToolbarLayout.cs` | 4.5 |

### Cut, Copy and Paste (step 4.6, ADR 0067)

| Choice | Where | Step |
|---|---|---|
| Edit → Cut, Copy and Paste sit between Redo and Copy as Text, with separators around them | `Shell/Menus/MenuLayout.cs` | 4.6 |
| Copy and Cut are greyed out with nothing selected. Copy works on a locked layer; on a hidden one all three are greyed out, and Cut and Paste are on a locked one too. Paste stays available with nothing usable on the clipboard and then does nothing | `Editing/ClipboardActions.cs` | 4.6 |
| The steps are called Cut and Paste. Typing pasted text at the Text caret is a Paste step of its own, not part of the typing around it | `Strings.resx` (`UndoStepCut`, `UndoStepPaste`) | 4.6 |
| A paste centres on the pointer, rounding to the nearer cell. With the pointer off the canvas view, or so far off the canvas that nothing pasted would land on it, it goes where it was copied from; text from another app, or a copy whose place lands nothing on this canvas, goes in the middle of the view | `Core/Clipboard/PastePlacement.cs` | 4.6 |
| A paste chooses the Move tool, even from the Hand tool or a brush, and stays on it afterwards | `ClipboardActions.PasteAsync` | 4.6 |
| Text from other apps: a tab moves to the next multiple of 8 columns, escape codes (ANSI colours included) and other control characters are dropped, and blank lines at the end are left out. Each side is cut to the biggest canvas (4096) | `Core/Clipboard/PastedText.cs` | 4.6 |
| At the Text caret, pasted text runs from the caret with each line starting under the first; what goes past the right or bottom edge is dropped, and the caret ends after the last character | `Core/Tools/Text/TextTool.cs` (`PasteText`) | 4.6 |
| Copy as Text and Copy as ANSI keep their names and shortcuts; with a selection they copy only its bounding rectangle | `Editing/EditActions.cs` | 4.6 |

### The PATS brush (step 4.7, ADR 0068)

| Choice | Where | Step |
|---|---|---|
| How much where the ink lies counts against how dark a glyph is: 4 to 1, part for part, tuned by eye on Fine and Standard | `Core/Ramps/RampShapeMatcher.cs` (`ShapeWeight`) | 4.7 |
| Where no glyph near the right darkness has its ink on the shape's side, the cell gets the one nearest in darkness, whichever side its ink is on; a glyph inked the wrong way counts as no worse than an even one | `Core/Ramps/RampShapeMatcher.cs` | 4.7 |
| Tips one or two cells tall (every cell an edge) paint as before, with no shaping, so the smallest tips don't get lighter | `Core/Tools/Footprints/BrushFalloff.cs` (`HasMiddle`) | 4.7 |
| The cell or cells under the tip's middle paint at the weight at their middle, so a small fully soft tip's middle still reaches the full intensity in one stroke | `Core/Tools/Footprints/BrushFalloff.cs` (`HoldsMiddle`) | 4.7 |
| A soft tip's other cells take their darkness from the tip's average weight over the cell, not the weight at its middle, so a fully soft 3-cell square now paints the middles of its sides darker and its corners lighter, where all eight edge cells were alike | `Core/Tools/RampStrokes/RampStroke.cs` | 4.7 |
| A cell's glyph must show at least a quarter of how the cell's target strays from its average, or the cell moves as a whole by the tip's weight at its middle instead, as before 4.7. So straight sides and cells the tip only grazes look as they did in 4.6, and a ramp of even glyphs paints as it did then | `Core/Ramps/RampShapeMatcher.cs` (`ClearShare`), `Core/Tools/RampStrokes/RampStroke.cs` | 4.10b |
| Edge cells are picked again with their neighbours twice after each move, in row order, which was enough for them to settle on 4.10a's sheets | `Core/Tools/RampStrokes/RampStroke.cs` (`NeighbourPasses`) | 4.10b |

### Move tool follow-ups (step 4.8, ADR 0069)

| Choice | Where | Step |
|---|---|---|
| Which way Shift keeps a drag, and how far Ctrl and Ctrl+Shift take it along a diagonal, is judged by how the drag looks on screen, not by counting cells. With Ctrl, a drag straight across or straight up or down is as near two diagonals, and takes the one to the right or down | `Core/Tools/Moving/MoveConstraint.cs` | 4.8 |
| On a diagonal that looks like 45°, rows are rounded first and the columns follow, so with cells half as wide as they're tall the cells move two columns per row exactly | `MoveConstraint.cs` | 4.8 |
| Alt+click on an unselected cell deselects too. On a locked or hidden layer a click does nothing, as the rest of the Move tool doesn't | `MoveTool.cs` | 4.8 |
| Dragging the whole layer selects it even when the layer is empty, so the outline shows where it went | `FloatingMove.cs` | 4.8 |
| The rename box keeps all four arrow keys, with Shift, Ctrl or Alt too, so none of them reaches the list | `Layers/LayerNameBox.cs` | 4.8 |

### Move steps (4.8's follow-ups, ADR 0070)

| Choice | Where | Step |
|---|---|---|
| A run of arrow presses ends when a press comes 0.4 s or more after the last arrow was let go, timed from the key-up so a held key stays one step | `Core/Tools/Moving/NudgeRun.cs` (`Pause`) | 4.8 |
| A turn starts a new run after three or more presses one way; after one or two it's taken as a slip and carries the run on | `NudgeRun.cs` (`PressesBeforeATurnCounts`) | 4.8 |
| Enter with no move under way still deselects in the Move tool. Undoing Enter's Deselect step brings the selection back, but the cells no longer float | `Core/Tools/Moving/MoveTool.cs`, `CellMover.cs` | 4.8 |
| Esc during a drag puts the cells back where that drag found them. Any other Esc picks the Hand tool and leaves the cells where they are, so a paste stays; undo takes it away | `MoveTool.cs` | 4.8 |
| An undo or redo during a drag or a run of presses ends it, keeping its step, and the rest of the drag does nothing | `MoveTool.cs`, `FloatingMove.cs` | 4.8 |

### Selections past the canvas edge (step 4.9, ADR 0071)

| Choice | Where | Step |
|---|---|---|
| The outline past the canvas is drawn at 50% of its strength, and the part a selection tool's gesture would drop at 15%. Hatching stays on the canvas | `Theme/Tokens.axaml` (`AppCanvasSelectionOffCanvasOpacity`, `AppCanvasSelectionDroppedOffCanvasOpacity`) | 4.9 |
| Past the canvas the outline's dashes run with the rest; the part a gesture would drop stands still | `Canvas/Rendering/CanvasSceneBuilder.cs` | 4.9 |
| The zone's rows above and below are 10 columns' width on screen, rounded, and at least 1 | `Core/Selection/SelectionZone.cs` | 4.9 |
| A shape wider or taller than the zone, such as a big paste, is all selected, and moves until its far side touches the zone (until 4.9b only the part inside the zone stayed selected) | `Core/Tools/Moving/FloatingMove.cs` (`Limit`) | 4.9, 4.9b |
| A Shift or Alt click with a selection tool, which otherwise leaves the selection alone, still drops the part past the canvas | `Core/Tools/Selecting/SelectionPreview.cs` | 4.9 |
| Grow, Shrink, Copy as Text and Copy as ANSI are greyed out too while nothing selected is on the canvas. Invert then selects the whole canvas | `Selection/SelectionActions.cs`, `Editing/EditActions.cs` | 4.9 |
| Resizing the canvas keeps the selected cells that land on the new canvas, including ones that were past the old one, and drops the rest | `Core/Selection/SelectionMask.cs` (`Resized`) | 4.9 |
| The Move tool's cursor shows over selected cells past the canvas too | `Canvas/CanvasControl.cs` | 4.9 |

### Moving past the zone, scrolling round it, and arrows in the selection tools (step 4.9b, ADRs 0072, 0073)

| Choice | Where | Step |
|---|---|---|
| A move goes as far as the selection's bounding box still shares an edge or a corner with the zone, so the whole selection, or a whole layer, can go off the canvas | `Core/Tools/Moving/FloatingMove.cs` (`Limit`) | 4.9b |
| Around a selection past the zone, the view can scroll as far again as the zone reaches past the canvas: 10 columns, and 10 columns' width on screen in rows | `Canvas/CanvasReach.cs` | 4.9b |
| While the canvas, its zone and any selection past it all fit in the window, the canvas stays centred, shifted only as far as it must be to show them | `Canvas/CanvasViewport.cs` (`OriginAlong`) | 4.9b |
| The view keeps still during a drag or click, while an arrow is held and for 0.4 s after the last one is let go, the same pause that ends a run of presses | `Canvas/CanvasControl.Reach.cs` | 4.9b |
| Then it glides out of space nothing needs any more in 0.15 s, easing out; scrolling, panning or zooming stops the glide where it is | `AppCanvasViewGlideMilliseconds` token, `Canvas/ViewGlide.cs` | 4.9b |
| In every selection tool, with something selected and no gesture under way, the arrows move the selected cells as the Move tool's do, staying in the tool; with nothing selected they do nothing | `Core/Tools/Selecting/SelectionArrows.cs` | 4.9b |
| During a selection tool's drag, while the Polygonal Lasso has corners down, or while the Magic Wand's button is held, the arrows do nothing | `Core/Tools/Selecting/SelectionArrows.cs` | 4.9b |
| In a selection tool Enter ends a move the arrows made and deselects; with no such move it does nothing | `Core/Tools/Selecting/SelectionArrows.cs` | 4.9b |
| Reduce motion is a setting in the settings file only (`"reduceMotion": "true"`), off by default, read at start-up; it stills the selection's dashes and hatching, the landing outline, the docking animations and fades, and the view's glide. The owner had asked only that motion be ready for such a setting, and kept it. A switch in a future Preferences window that takes effect at once would also need the docking metrics re-read | `Settings/ReducedMotion.cs` | 4.9b |

### A paste brings the view to fit it (steps 4.11, 4.11b, ADRs 0076, 0077)

| Choice | Where | Step |
|---|---|---|
| The room round a paste is the canvas margin, 64 logical pixels on every side, and "in view" means inside the part of the window toolbars and windows don't cover | `Canvas/ViewFit.cs`, `Canvas/CanvasControl.ZoomGlide.cs` | 4.11 |
| After a run of arrow presses that moved the selection, once the 0.4 s pause is over, a selection not fully in view is centred the same way, zooming out if it doesn't fit; this includes the whole layer the Move tool's arrows select when nothing was | `Canvas/CanvasControl.Reach.cs` (`SettleAfterArrows`) | 4.11b |
| The glide takes 0.25 s, easing out, a little longer than the view's 0.15 s settling glide since it zooms too; each zoom step takes as long as the next, and the spot in the middle of the view moves steadily | `AppCanvasZoomGlideMilliseconds` token, `Canvas/ZoomGlide.cs` | 4.11 |
| While it glides, the wheel doesn't zoom and Zoom In, Zoom Out and Actual Size are greyed out; scrolling, panning, a drag, a click or an arrow end the glide at once, at its end | `Canvas/CanvasControl.ZoomGlide.cs`, `Canvas/CanvasViewModel.cs` | 4.11 |
| Zooming out, glyphs are slightly blurred for the first few frames of the glide | `Canvas/Rendering/CanvasScenePainter.cs` | 4.11 |

### Line characters (step 5.1, ADR 0078)

| Choice | Where | Step |
|---|---|---|
| Standard switches from `-` to `\` or `/` halfway between their angles on screen, and from those to `\|` halfway again; a turn sharper than 45° is a `+` corner | `Core/Tools/Lines/LineGlyphPicker.cs`, `LinePathCells.cs` | 5.1 |
| Precise chooses from ``- _ . , ' ` " \| / \`` and measures the line as a stroke an eighth of a cell thick; a slope steeper than half a row per column is centred up and down by more the steeper it is | `Core/Tools/Lines/PreciseLineMatcher.cs`, `LinePathCells.cs` | 5.1 |

### The Line tool (step 5.2, ADR 0079)

| Choice | Where | Step |
|---|---|---|
| The Tools toolbar's button for the group says "Shapes", and the Tools menu lists Line after the erasers. With it, the bottom row of toolbars no longer fits a window 2048 logical pixels wide (2560 at 125%), so the Tools toolbar scrolls there until its text buttons become icons | `Shapes`/`ToolGroupShapes` and `ToolLine` in `Strings.resx`, `Shell/Toolbars/ToolbarLayout.cs`, `Shell/Menus/MenuLayout.cs` | 5.2 |
| The style names are "Standard", "Standard by step", "Precise" and "Single character", and Standard is the default | `ToolOptionLineStyle*` in `Strings.resx`, `Core/Tools/Lines/LineStyleOptions.cs` | 5.2 |
| Tool Options always shows the Character option for the Line tool, even when the style isn't Single character | `Core/Tools/Lines/LineTool.cs` | 5.2 |
| Choosing a character in the Characters window while the Line tool is active sets the style to Single character and keeps the Line tool | `Core/Tools/Lines/LineStyleOptions.cs` (`ChooseSingleCharacter`) | 5.2 |
| A line runs from the middle of the cell it starts in to the middle of the cell under the pointer; a click, or a drag back to the start cell, draws nothing | `Core/Tools/Lines/LineTool.cs` | 5.2 |
| Alt does nothing to a line, and a line drawn with no background chosen keeps each cell's background | `Core/Tools/Lines/LineTool.cs` | 5.2 |

### Rectangle and Ellipse (step 5.3, ADR 0080)

| Choice | Where | Step |
|---|---|---|
| Rectangle and Ellipse are on Shapes 3 and 4, after Line and Curve (on 2 and 3 until 5.5); the owner overhauls shortcuts in M8 | `Core/Tools/BuiltInToolGroups.cs` | 5.3 |
| Tool Options shows Style, Include joins (rectangle only, since 5.4), Fill, Rounded corners (rectangle only), then Character, which shows whether or not anything uses it | `Core/Tools/Shapes/BoxShapeTool.cs` | 5.3 |
| Fill's choices are "None", "Character" and "Background", None by default, in a dropdown since there are three | `ToolOptionShapeFill*` in `Strings.resx`, `Core/Tools/Shapes/ShapeOptions.cs` | 5.3 |
| Rounded corners, and any on-or-off option, is a button that stays down while it's on, as the choice buttons are, since the Fluent checkbox is taller than a button | `ToolOptions/ToolOptionsToolbar.axaml` | 5.3 |
| Shift and Alt shape the box whenever they're held, from the press on, and Ctrl does nothing | `Core/Tools/Shapes/BoxShapeTool.cs` | 5.3 |
| The pointer back in the first cell draws nothing, Shift or not, and a box one cell thin draws as a straight line | `Core/Tools/Shapes/BoxShapeTool.cs` | 5.3 |
| In Single character, rounded corners leave the four corner cells as they were | `Core/Tools/Shapes/BoxShapeTool.cs` | 5.3 |
| Filling with the background when no background colour is chosen takes the inside's backgrounds away, as the BG Brush does | `Core/Tools/Shapes/ShapeCells.cs` | 5.3 |
| Choosing a character in the Characters window with Rectangle or Ellipse makes the style Single character only when neither the style nor the fill uses the character already | `Core/Tools/Shapes/ShapeOptions.cs` | 5.3 |

### Box-drawing styles and joins (step 5.4, ADR 0081)

| Choice | Where | Step |
|---|---|---|
| The box styles are named "Box", "Heavy box" and "Double box", and come between Precise and Single character, in the Rectangle's Style only (5.4b) | `ToolOptionLineStyle*` in `Strings.resx`, `Core/Tools/Lines/LineStyleOptions.cs` | 5.4 |
| All three draw slopes with the light `╱` and `╲` | `Core/Tools/Lines/LineGlyphPicker.cs` | 5.4 |
| Rounded corners are `╭ ╮ ╰ ╯` in Box, and Heavy box and Double box keep square corners | `Core/Tools/Shapes/BoxShapeTool.cs` | 5.4 |
| "Include joins" is a button that stays down while it's on, after Style, shared by the Line and the Rectangle (5.4b) and off by default. It shows in Single character too, where it does nothing | `ToolOptionIncludeJoins` in `Strings.resx`, `Core/Tools/Lines/LineStyleOptions.cs` | 5.4 |
| A box style in an ASCII-only document draws in Standard, and Tool Options says "Box-drawing lines need a Unicode document, so they're drawn in Standard" | `ToolWarningBoxLinesNeedUnicode` in `Strings.resx`, `Core/Tools/Lines/LineStyleOptions.cs` | 5.4 |
| Lines join only the active layer's characters. Diagonals, dashed lines and other characters are drawn over, and joining never makes a rounded corner | `Core/Tools/Lines/LineJoins.cs` | 5.4 |
| Where no character has the joined arms together (double with heavy, say), every arm takes the new line's weight | `Core/Tools/Lines/LineJoins.cs` | 5.4 |
| The Rectangle's Style is its own, so a style chosen for the Line or the Ellipse doesn't carry to it, nor the other way | `Core/Tools/Shapes/ShapeOptions.cs` | 5.4b |
| The Line joins box-drawing lines with `+`, since it draws plain characters | `Core/Tools/Lines/LineJoins.cs` | 5.4b |
| A rectangle filled with a character covers the old lines inside it, so where they reach its outline they stop there (`┴`, `┤`) rather than crossing (`┼`) | `Core/Tools/Shapes/BoxShapeTool.cs` | 5.4b |

### The Curve tool (step 5.5, ADR 0083)

| Choice | Where | Step |
|---|---|---|
| A handle is a line from its anchor to a small square, in the tool line's colours, the square 3 logical pixels from its middle to its sides. The 0.9 and 0.2 opacities are the owner's | `Canvas/Rendering/CanvasScenePainter.cs`, `Theme/Tokens.axaml` | 5.5 |
| The tool is named "Curve", and the Tools menu lists it between Line and Rectangle | `ToolCurve` in `Strings.resx`, `Shell/Menus/MenuLayout.cs` | 5.5 |
| A clicked anchor is smooth, its handles a sixth of the way from the anchor before it to the one after, as a Catmull-Rom spline's are. The newest anchor's handles follow the piece to the pointer, so they show what a click would make | `Core/Tools/Curves/CurveShape.cs` | 5.5 |
| A drag pulls out handles once the pointer leaves the finishing marker's reach round where the press was, and the handle ends under the pointer | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| Ctrl keeps a new anchor to the diagonals that look like 45°, and Ctrl+Shift to one column per row, as for a line's end. Dragging an anchor isn't constrained | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| A press takes hold of an anchor's marker first, then a handle's end, then the rest of an anchor's cell, so a click never places a second anchor in an anchor's cell | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| Handles that shape nothing don't show: one at its anchor, and a smooth end anchor's handle past the end of the curve | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| The first anchor shows the finishing marker once the curve has two anchors, and a click on it then closes the curve. A curve of one anchor draws nothing | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| Once unlinked, a pair of handles stays unlinked. Dragging a smooth anchor's handle makes the anchor mirrored | `Core/Tools/Curves/CurveAnchor.cs` | 5.5 |
| The curve follows the Style, Include joins, the character and the colours as they change while it's drawn | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| Tool Options shows Style, Include joins and Character, as for the Line tool | `Core/Tools/Curves/CurveTool.cs` | 5.5 |
| While the Curve or the Polygonal Lasso is drawing, Undo is enabled even with an empty history, and Redo is greyed out | `Editing/EditActions.cs` | 5.5 |
| The curve's line shows over its characters in the lasso line's look, along the piece to the pointer too. Its constant 0.5 opacity is the owner's | `AppCanvasFadedPathOpacity` token, `Canvas/Rendering/CanvasScenePainter.cs` | 5.5b |
| Pressing Enter or switching tools with the pointer on the first anchor leaves the curve open, though it shows closed then | `Core/Tools/Curves/CurveTool.cs` | 5.5b |

### The Gradient tool (steps 5.8a and 5.8b, ADRs 0084 and 0085)

| Choice | Where | Step |
|---|---|---|
| A node is a ring in the tool line's colours, 6 logical pixels in radius, with a dot in it while the pointer is on it. The selected node is filled in | `AppCanvasNodeMarkerRadius` token, `Canvas/Rendering/CanvasScenePainter.cs` | 5.8a |
| The line looks like the Polygonal Lasso's and isn't faded over the characters | `Canvas/Rendering/CanvasScenePainter.cs` | 5.8a |
| The tool is named "Gradient", after Fill on the sub-toolbar and in the Tools menu | `ToolGradient` in `Strings.resx`, `Core/Tools/BuiltInToolGroups.cs` | 5.8a, 5.6 |
| The options are named "Text", "Text density", "FG color", "BG color", "Fade to" ("Art underneath" or "Empty"), "Ramp" and "Dither", in that order, and a node's are "Character", "Density", "FG color" and "BG color". Text and Dither start on, the other buttons off, and Fade to on "Art underneath" | `Strings.resx`, `Core/Tools/Gradients/GradientOptions.cs` | 5.8a, 5.8b |
| Options that do nothing are left out: Fade to without Text density, Text density and Ramp without Text, the colour options in monochrome documents, and Dither outside ANSI documents or without a colour option. With nothing turned on, Tool Options says "Turn on Text, FG color or BG color to draw a gradient" ("Turn on Text to draw a gradient" in monochrome documents) and nothing can be placed | `Core/Tools/Gradients/GradientOptions.cs` | 5.8a, 5.8b |
| The first gradient goes from the ramp's darkest character to its lightest, and with Text density from its darkest to nothing. The last gradient's ends are kept apart for the two, and forgotten when the app closes or a gradient is thrown away | `Core/Tools/Gradients/LastGradientEnds.cs` | 5.8a |
| After the first click, the gradient follows the pointer until the second, and does again once Undo has taken the second node away | `Core/Tools/Gradients/GradientTool.cs` | 5.8a |
| A drag that places both nodes is one undo step, two clicks are two, and each drag of the Density slider is one. Changing the tool's own options, such as the ramp, is no step | `Core/Tools/Gradients/GradientTool.cs` | 5.8a |
| End nodes go to cell middles, and Shift and Ctrl keep them in line as they do the Line tool's end. Middle nodes slide freely along the line and can pass each other | `Core/Tools/Gradients/GradientTool.cs` | 5.8a |
| A node is grabbed, and the line clicked, from up to 8 logical pixels away, as the Polygonal Lasso's finishing marker is | `AppCanvasFinishMarkerRadius` token | 5.8a |
| Delete removes the node under the pointer as Backspace does. Away from a node neither does anything, rather than empty the selected cells | `Core/Tools/Gradients/GradientTool.cs` | 5.8a |
| With one node placed, Enter, Esc, switching tools or choosing another layer takes it away. With two, choosing another layer finishes the gradient | `Core/Tools/Gradients/GradientTool.cs` | 5.8a |
| Two nodes whose characters are equally dark switch from one to the other halfway | `Core/Tools/Gradients/GradientSampler.cs` | 5.8a |
| Without "FG color" the gradient's characters take the FG colour, and without "BG color" the BG colour goes behind them, both following the colours as they change. With no BG colour, cells keep their own background | `Core/Tools/Gradients/GradientFill.cs` | 5.8a, 5.8b |
| With no node selected, clicking a character in the Characters window switches to the Character Brush, which finishes the gradient | `Characters/CharactersPanelViewModel.cs` | 5.8a |
| A node's characters go to Recent once the gradient is finished | `Core/Tools/Gradients/GradientTool.cs` | 5.8a |
| The first gradient's backgrounds go from the BG colour to the FG colour, the opposite way to its text, so the two don't start out the same. A colour of None counts as bright white for FG and black for BG there | `Core/Tools/Gradients/LastGradientEnds.cs` | 5.8b |
| The last gradient's colours are kept apart for text and backgrounds, only from gradients that used them, and forgotten when the app closes | `Core/Tools/Gradients/LastGradientEnds.cs` | 5.8b |
| A node's swatch looks like the Colors toolbar's, and pressed while the colour windows change it. Clicking it doesn't open those windows, and clicking it again lets go | `ToolOptions/ToolOptionsToolbar.axaml`, `ToolOptions/ToolOptionItems.cs` | 5.8b |
| While a node's swatch is chosen, the chosen FG or BG swatch looks pressed with a dark shade over it, and the Color and Swatches windows say "Changes BG color in Tool Options" | `AppColorSwatchShadeBrush` token, `PaintColorTargetOptionFormat` in `Strings.resx` | 5.8b |
| A node's swatch stays chosen when another node is selected. It's let go when Tool Options no longer shows it or FG or BG is clicked. X and D still swap and reset FG and BG | `Core/Tools/PaintColors.cs`, `Core/Tools/Gradients/GradientTool.cs` | 5.8b |
| One drag in the colour picker is one undo step, and so is each click on a swatch. Dither is no step, as the tool's other options aren't | `Painting/ColorPanelView.axaml.cs` | 5.8b |
| None at a node leaves the cells' own colours there, and gives the gradient's own characters the canvas's ink. The way to it is always dithered in RGB documents | `Core/Tools/Gradients/GradientColors.cs`, `Core/Tools/Gradients/GradientFill.cs` | 5.8b |
| With Text density, art that shows through keeps its own text colour, and the gradient's backgrounds still cover every cell | `Core/Tools/Gradients/GradientFill.cs` | 5.8b |
| A node added where two colours are dithered takes the nearer of the two | `Core/Tools/Gradients/GradientSampler.cs` | 5.8b |
| A midpoint is a small diamond in the tool line's colours, with sides of 7 logical pixels, filled in while the pointer is on it | `AppCanvasMidpointMarkerRadius` token, `Canvas/Rendering/CanvasScenePainter.cs` | 5.8b |
| Ctrl+click (Cmd+click) places the one midpoint between two nodes, or moves it there, and dragging on slides it in the same step. Without Ctrl it can be dragged. A right click, Backspace or Delete removes it. It stays 5% away from the nodes | `Core/Tools/Gradients/GradientTool.cs`, `Core/Tools/Gradients/MidpointCurve.cs` | 5.8b |
| Where a node and a midpoint overlap, the node is what's clicked, and Ctrl+click on a node just selects it. The selected node stays selected while a midpoint is placed or moved | `Core/Tools/Gradients/GradientTool.cs` | 5.8b |

### Fill and the Eyedropper (step 5.6, ADR 0088)

| Choice | Where | Step |
|---|---|---|
| The tools are named "Fill" and "Eyedropper". The Tools toolbar's button for Fill and Gradient says "Fill", and the Eyedropper's is last. Both are after the shapes in the Tools menu, with Gradient between them | `ToolFill`, `ToolGroupFill` and `ToolEyedropper` in `Strings.resx`, `MenuLayout.cs` | 5.6 |
| Tool Options for Fill: the buttons "Character", "FG color" and "BG color", then the character's box, which is also called "Character", then Area, Sample, Match and Tolerance as the Magic Wand has them, with the same defaults except Match, which is "Same Cell". Remembered between runs, apart from the Wand's | `Core/Tools/Filling/FillOptions.cs`, `Strings.resx` | 5.6 |
| Options that do nothing are left out for Fill: the colours in monochrome documents, the character's box without Character, and Tolerance with Same Cell and Same Glyph. The Wand still always shows Tolerance | `Core/Tools/Filling/FillOptions.cs` | 5.6 |
| With nothing turned on, Tool Options says "Turn on Character, FG color or BG color to fill" ("Turn on Character to fill" in monochrome documents) and a click fills nothing | `ToolWarningFillNothing` and `ToolWarningFillNeedsCharacter` in `Strings.resx` | 5.6 |
| FG color alone leaves empty cells empty. With FG at None, text takes the canvas's own ink, and with BG at None, backgrounds are taken away. A character put down without FG color keeps the text colour the cell had | `Core/Tools/Filling/FillLook.cs` | 5.6 |
| A fill's character goes to Recent. Choosing one in the Characters window keeps Fill and turns Character on. With the Eyedropper, it switches to the Character Brush | `Core/Tools/Filling/FillTool.cs` | 5.6 |
| A fill is one undo step named "Fill". A change from elsewhere during its drag, such as an undo, ends it where it is | `UndoStepFill` in `Strings.resx`, `Core/Tools/Filling/FillTool.cs` | 5.6 |
| The Eyedropper shows the picked character's box in Tool Options, and the picked colours show on the Colors toolbar. Nothing else says what was picked, and a picked character doesn't go to Recent until it's used | `Core/Tools/Picking/EyedropperTool.cs` | 5.6 |
| What the Eyedropper picks is settled at the press, so letting go of a key mid-drag changes nothing. Ctrl and Shift together pick both colours | `Core/Tools/Picking/EyedropperTool.cs` | 5.6 |
| A cell with no character gives nothing to a plain click or Alt+click. Ctrl+click and Shift+click there set the colour to None when the cell has none | `Core/Tools/Picking/CellPicker.cs` | 5.6 |
| Both tools have the normal arrow as their pointer | `Canvas/CanvasControl.cs` | 5.6 |

### The Table tool (step 5.7, ADR 0089)

| Choice | Where | Step |
|---|---|---|
| The tool is named "Table", last in the Shapes group (key 5) and after Ellipse in the Tools menu, and its undo step is named "Table" too | `ToolTable` and `UndoStepTable` in `Strings.resx`, `MenuLayout.cs` | 5.7 |
| The options are named "Style", "Dividers", "Columns", "Rows", "Include joins", "Fill", "Rounded corners" and "Character", in that order. Dividers starts on "Same as border". Columns and Rows are number boxes from 1 to 30, starting at 3 | `Core/Tools/Tables/TableOptions.cs`, `Strings.resx` | 5.7 |
| Options that do nothing are left out: Dividers outside the box styles and in ASCII-only documents, Include joins with Single character, Rounded corners with Heavy box and Double box, and Character unless the lines or the fill use it. The Rectangle still always shows all of its own | `Core/Tools/Tables/TableOptions.cs` | 5.7 |
| Dividers has a value of its own for each border style, so it's remembered apart for Box, Heavy box and Double box | `Core/Tools/Tables/TableOptions.cs` | 5.7 |
| Spaced evenly, what's left over makes the first columns or rows one cell wider each. Asking for more than fit gives as many as fit, and the box goes back to that number | `Core/Tools/Tables/TableLines.cs` | 5.7 |
| Changing Columns or Rows of a placed table also sets what the next table starts with. Adding or removing a divider on the canvas doesn't | `Core/Tools/Tables/TableTool.cs` | 5.7 |
| A placed table shows a ring at each corner, as a gradient's nodes do, with a dot in it while the pointer is on it. A line shows along the divider or edge under the pointer. While Cmd (Ctrl) is held, it's a faded one where a click would add a divider, or along the divider that a click would take away | `Core/Tools/Tables/TableTool.cs`, `Canvas/Rendering/CanvasScenePainter.cs` | 5.7 |
| A divider fits where it leaves at least one empty cell on both sides. Cmd+click (Ctrl+click) on an edge anywhere else does nothing | `Core/Tools/Tables/TableLines.cs` | 5.7 |
| Dragging an edge or a corner spreads the dividers as they were. A table can't be dragged smaller than one canvas cell in each of its own, and an edge can't cross the one opposite. Shift keeps a dragged corner looking square, and Alt does nothing there | `Core/Tools/Tables/TableTool.cs` | 5.7 |
| Where a divider meets the border, or just beside it when zoomed out, the pointer takes the divider. Where two dividers cross, it takes the nearer | `Core/Tools/Tables/Table.cs` | 5.7 |
| Dragging one of the table's cells, or from beside the table, moves all of it, as one step, partly off the canvas too. Shift keeps it to straight across or down, as with the Move tool | `Core/Tools/Tables/TableTool.cs` | 5.7b |
| A click beside the table finishes it when it's let go, as Enter does, also past the canvas's edges. It doesn't start a new table: the next drag does. A drag that ends where it began doesn't finish it, and nor does a click with Cmd (Ctrl) held | `Core/Tools/Tables/TableTool.cs` | 5.7b |
| While Cmd (Ctrl) is held, a press only adds or removes dividers and never holds anything, so missing a line can't move the table | `Core/Tools/Tables/TableAim.cs` | 5.7b |
| Delete removes the divider under the pointer as Backspace does. Away from one neither does anything, rather than empty the selected cells | `Core/Tools/Tables/TableTool.cs` | 5.7 |
| Changing the look (Style, Dividers, Fill, the colours and so on) redraws the table being edited and is no undo step. One press of a Columns or Rows button, one typed number and one scroll are a step each | `Core/Tools/Tables/TableTool.cs` | 5.7 |
| Choosing a character in the Characters window makes the Style "Single character" unless the fill already uses it, as with the Rectangle | `Core/Tools/Shapes/ShapeOptions.cs` | 5.7 |
| The pointer is the Move tool's hand over the table's cells and beside the table, the arrows with a bar over a divider, as between docked windows, and the arrows that resize a window over an edge or a corner. It stays that way during the drag, and is the normal arrow while Cmd (Ctrl) is held | `Core/Tools/Tables/TableAim.cs`, `Canvas/ToolCursors.cs` | 5.7b |
| On a Mac, the arrows over an edge or a corner, a floating window's too, are drawn by the app to look like the system's, since Avalonia has none there: two black arrowheads with a white outline, 24 × 24 | `Theme/ResizeCursors.cs`, `AppResizeCursor…` in `Tokens.axaml` | 5.7b |

### Number boxes (step 5.7b, ADR 0090)

| Choice | Where | Step |
|---|---|---|
| Columns and Rows show as a text box with up and down buttons, 110 wide, in the theme's own look. Every other number is still a slider | `ToolOptions/ToolOptionsToolbar.axaml`, `AppToolOptionsNumberBoxWidth` | 5.7b |
| A typed number counts on Return or on clicking elsewhere, not at each digit. Esc brings the old one back. Return and Esc give the keyboard back to the canvas. The up and down arrow keys change it by 1 while typing in it | `Shell/NumberBoxes/NumberBox.cs` | 5.7b |
| A scroll over the box changes it by 1 a notch, if it began on the box. One that began elsewhere never does, nor does the next while the pointer hasn't moved since. A pause of 250 ms ends a scroll, as with zooming | `Shell/NumberBoxes/WheelOwnership.cs` | 5.7b |

### The Line Brush (step 5.9, ADR 0091)

| Choice | Where | Step |
|---|---|---|
| The tool is named "Line Brush", last in the Brush group (key 5) and after Character Brush in the Tools menu. Its undo step is "Paint", like the other brushes' | `ToolLineBrush` in `Strings.resx`, `MenuLayout.cs`, `Core/Tools/Lines/LineBrushStroke.cs` | 5.9 |
| The options are named "Style", "Pixel perfect", "Include joins" and "Character", in that order. Style and Include joins are the Line tool's, with the same values, so there are no box styles. Pixel perfect starts on | `Core/Tools/Lines/LineBrushTool.cs` | 5.9 |
| The characters go by the way the line runs over two cells before and two after, so the last few can change while drawing | `Core/Tools/Lines/FreehandLine.cs` | 5.9 |
| On a slope, Pixel perfect keeps the cell that the line runs through more of, so the last cell can jump to the one above, below or beside it while drawing | `Core/Tools/Lines/FreehandLine.cs` | 5.9 |
| Without Pixel perfect, a square turn gets a `+`, as a rectangle's corners do. With it, the corner's cell is left out | `Core/Tools/Lines/FreehandLine.cs` | 5.9 |
| A click draws one cell, a `-` in Standard. Shift does nothing, as with the other brushes: straight lines are the Line tool's | `Core/Tools/Lines/LineBrushTool.cs` | 5.9 |
| Alt+click picks both colours, and the character too only in Single character, where it's used | `Core/Tools/Lines/LineBrushTool.cs` | 5.9 |
| Choosing a character in the Characters window makes the Style "Single character", as with the Line tool | `Core/Tools/Lines/LineStyleOptions.cs` | 5.9 |
| The pointer is the normal arrow, with the hovered cell highlighted, since there's no tip to outline | `Canvas/CanvasControl.cs` | 5.9 |

### Flip and turn (steps 5b.1 to 5b.2b, ADRs 0092 to 0095)

| Choice | Where | Step |
|---|---|---|
| The commands are named "Flip Left to Right", "Flip Upside Down", and "Rotate 90° Right" and "Left", each "Perceptually" and "Mathematically" (the owner's names), at the bottom of the Edit menu | `Strings.resx`, `MenuLayout.cs` | 5b.1, 5b.2b |
| The keys are Shift+H, V, R and L "for now" (the owner's pick), R and L for the turns that keep the look. The mathematical rotations have none. The menu doesn't show them, since the canvas handles them: as menu shortcuts, macOS would take them while the Text tool types a capital | `CanvasViewModel.TryUseShiftedLetter` | 5b.1 |
| The keys do nothing during a drag, while the Text tool's caret shows, or on a locked or hidden layer, where the menu items are greyed out | `CanvasView.axaml.cs`, `TransformActions.cs` | 5b.1 |
| Turning the whole canvas with nothing selected selects it, unless it still fits exactly. Its cells past the edges are lost once the move ends | `Core/Tools/Moving/FloatingMove.cs` | 5b.1 |
| Which characters are swapped for which | `Core/Transforms/GlyphTwins.cs` | 5b.1 |
| Upside down in ASCII, a run of underscores goes up a row only if the whole run has room, and a rectangular selection grows by that row | `Core/Tools/Moving/CellReorienter.cs` | 5b.1 |
| The steps are named "Flip Left to Right", "Flip Upside Down", and "Rotate Right" and "Left", each "Perceptually" and "Mathematically" | `Strings.resx` | 5b.1, 5b.2b |
| A flip or a turn goes on from the original cells in any tool, until something else changes the art or the selection | `Core/Tools/Moving/CellMover.cs` | 5b.2b |
| In a turn that keeps the look, text stays upright, steps aside for a line by up to half its width, and covers the lines where it has no room. Rows of text that touch stay together | `Core/Transforms/Redrawing/ArtRedrawer.cs` | 5b.2 |
| What counts as text, as lines and as shading in such a turn | `Core/Transforms/Redrawing/TextFinder.cs`, `ShadingFinder.cs`, `ArtParts.cs` | 5b.2, 5b.2b |
| Turned shading keeps to the characters it had, and picks them by how dark they are and which way they lean | `Core/Transforms/Redrawing/ShadingRedrawer.cs` | 5b.2b |

### Scaling with the Move tool (step 5b.3a, ADR 0096)

| Choice | Where | Step |
|---|---|---|
| The handles are small white squares with a black outline, filled in under the pointer. They always show with the Move tool, except on a locked or hidden layer. An edge too short on screen has none in its middle | `Canvas/Rendering/CanvasScenePainter.cs`, `Core/Tools/Moving/ScaleHandle.cs` | 5b.3a |
| A handle can be grabbed from a little way off, but inside the box only up to a quarter of the way in, so small art can still be dragged | `ScaleHandle.cs` | 5b.3a |
| With nothing selected the handles are on the canvas's edges, with a faint line round it. The same line shows round a selection that isn't a rectangle | `Core/Tools/Moving/MoveTool.cs` (`Overlay`) | 5b.3a |
| The pointer over a handle is the one for resizing a window by that edge or corner | `ScaleHandle.Cursor` | 5b.3a |
| Dragging a handle past the opposite side flips the art, as in Illustrator | `Core/Tools/Moving/ScaleDrag.cs` | 5b.3a |
| Option on a handle scales from the middle. It copies only on a drag of the art itself | `MoveTool.cs` | 5b.3a |
| A drag of a handle goes on from the original art in the same way as a flip or a turn, also after using another tool, until something else changes the art or the selection. A drag that moves the art doesn't | `Core/Tools/Moving/CellMover.cs` | 5b.3a |
| The option is a dropdown called Scaled Text, with Keep Size (the default) and Repeat Characters. It counts from the next drag that changes the size, and does nothing in art made smaller | `Core/Tools/Moving/MoveOptions.cs`, `Strings.resx` | 5b.3a |
| Text with no room in art made smaller is cut off at the end, a character at a time, and its last rows go first. The letters of a word written downwards are left out here and there instead, since each is redrawn on its own | `Core/Transforms/Redrawing/TextPlacer.cs` | 5b.3a |
| The step is called Scale | `Strings.resx` | 5b.3a |
| Rotate, Scale, Skew, Distort and Perspective are disabled buttons on the Transform sub-toolbar. They aren't in the Tools menu, and keys 2 to 6 do nothing | `Core/Tools/BuiltInToolGroups.cs`, `Canvas/ToolActions.cs` | 5b.3a |
| Art scaled past the canvas's edges is lost once the move ends, as with moves | `Core/Tools/Moving/FloatingMove.cs` | 5b.3a |

### Rotating with the Move tool (step 5b.3b, ADR 0097)

The owner set the knob's place, the keys, the tilted box, the two ways for text and the angle in the status bar.

| Choice | Where | Step |
|---|---|---|
| The knob is a small white disc with a black outline, on a short line, filled in under the pointer. It's as far from the box on screen at any zoom | `Canvas/Rendering/CanvasScenePainter.cs`, `Theme/Tokens.axaml` (`AppCanvasKnobRadius`), `Core/Tools/ToolInput.cs` (`ToolKnob`) | 5b.3b |
| The knob is on the art's own top side, so it's at the right after a turn to the right, and at the bottom after a flip upside down | `Core/Tools/Moving/TurnKnob.cs` | 5b.3b |
| The pointer over the knob is a hand, since no platform has one for rotating | `Canvas/ToolCursors.cs` | 5b.3b |
| The art turns about the box's middle, a whole degree at a time. Steps count from upright, not from where the drag began, and Cmd wins over Shift | `Core/Tools/Moving/TurnDrag.cs` | 5b.3b |
| Mathematically means as if cells were square, so 45° is one row for each column and the box looks slanted | `Core/Tools/Moving/BoxTurn.cs` | 5b.3b |
| Option on the knob makes the turn mathematical. With Shift or Cmd the angle stays the same, so the knob can be a little off the pointer. On its own, the knob stays under the pointer and the angle changes. It copies only on a drag of the art itself | `Core/Tools/Moving/MoveTool.cs` | 5b.3b |
| A tilted box shows as a faint line, and the selection's outline goes round it in steps of whole cells | `MoveTool.cs` (`Overlay`) | 5b.3b |
| The box is still tilted after using another tool and coming back, until something else changes the art or the selection | `Core/Tools/Moving/CellMover.cs` | 5b.3b |
| The status bar shows "Angle 30°" during the drag, clockwise from upright, from -179 to 180 | `Shell/StatusBarView.axaml`, `Strings.resx` (`StatusTurnFormat`) | 5b.3b |
| The option is a dropdown called Rotated Text, with Keep Upright (the default) and Follow Angle. It counts from the knob's next drag, and for Rotate 90° Perceptually with any tool in use, though only the Move tool shows it | `Core/Tools/Moving/MoveOptions.cs`, `Strings.resx` | 5b.3b |
| Text that follows the angle has one letter per column, or one per row where it's steep. It gets longer that way and can run over a box's sides | `Core/Transforms/Redrawing/SlantedText.cs` | 5b.3b |
| Words written downwards aren't recognised as text, so rotating them, or steep text from an earlier move, can double letters | `Core/Transforms/Redrawing/TextFinder.cs` | 5b.3b |
| The step is called Rotate | `Strings.resx` (`UndoStepRotate`) | 5b.3b |

## Ideas to revisit

The owner's ideas, parked until the stage they belong to.

- **What the Move tool's box is round with nothing selected** (raised in 5b.3a's planning; **for M8's settings window**): a setting to switch between the entire layer, as now, and only the art's bounds. `FloatingMove.ShapeToMove` is the one place that decides it.
- **Choosing what flips and turns swap** (raised in M5b planning): the user could leave out kinds of characters, such as brackets, or the dots and quotes. `TwinKinds` already splits them.
- **A fuller tool options screen, and an edge-shaping switch** (raised after 4.10a's testing; **for M8**, decided 2026-11-24): the Tool Options toolbar keeps only the options that need quick access, and the rest, such as the ramp, move to a fuller tool options screen. Once it's in, and after testing, the Brush could get an option there to turn edge shaping (PATS) off, for cases where whole-cell tones look better.

- **Drawing box-drawing characters ourselves** (raised after 5.4's testing, 2026-11-26; **for M8**): Roboto Mono has no box-drawing characters, and the fallback font's don't look right with it. Many terminals, Windows Terminal among them, draw U+2500 to U+257F themselves from each character's arms, so box lines look the same in every font. `LineJoins` already knows every character's arms.

- **The box-drawing warning as a notification** (raised in M5's planning, 2026-11-24; **for M8's notifications**): the owner first asked that "Include joins" in an ASCII-only document warn that every join is drawn as `+`. Since 5.4, a box style chosen there shows a warning on the Tool Options toolbar instead, since other styles join with `+` in any document (ADR 0081). Once there's a way of showing notifications, the warning could move there.

- **Precise lines' two halves alike** (raised after 5.1's testing, 2026-11-24; **after 5.2, in its own session**): the two halves of a Precise ellipse can pick characters that aren't mirror images, such as `'` on one side and `` ` `` on the other, or `,` against `.`. It comes from where the path is sampled in each cell and from the glyphs themselves not being mirror images. The owner will try the Line tool in the app and report what to tune.

- **Big text as a plugin** (raised in M5's planning, 2026-11-24; **for M9**): big text was left out of M5, since text from any online generator already pastes in. A plugin could add it: FIGlet's `.flf` and TOIlet's `.tlf` formats are well documented and users could load their own fonts, but only FIGlet's own small set of fonts is clearly licensed to bundle; the big online collections mostly state no licence.

- **More for tables** (left out of 5.7's planning, 2026-12-18; **no milestone yet**): cells merged across columns or rows, a shaded header row, and typing straight into a cell and moving to the next with Tab. The Text tool works in a finished table until then.

- **How arrow runs bring the selection into view** (raised when M4 closed, 2026-11-24; **the owner's UX call, no milestone yet**): the owner found some of 4.11b's behaviour undesirable, though working as built (ADR 0077), and will decide what it should do.

- **Faint brush edges keep their ink on the stroke's side** (raised after 4.10b's testing; **for M10**): on a faint soft edge, matching darkness outweighs where the ink sits, so the outermost row can pick a glyph inked away from the stroke, such as the Fine ramp's backtick along a stroke's top, leaving a gap of about a cell and a half below it. A fix would rule out glyphs inked away from the stroke on faint edges, in the whole-cell fallback too; a rough try closed the gap but left the two edges uneven the other way, so it needs tuning and a recheck of circles and squares. A finer ink grid wouldn't help (the owner agreed not to try one).
- **Slow spots seen while testing M5** (**for M10**): dragging a big Precise ellipse quickly on a 400 × 400 canvas ran at about 25 fps (5.3), and dragging a gradient's ends about on the tall sample document at about 22 fps, 12 at its 1% lows (5.8a). Both are on a fast computer.

- **Other ways of painting as optional plugins** (raised after 4.10b's testing; **for M9**): built-in plugins could add back older brush behaviours, such as 4.6's whole cells, or bring new ways of drawing, as a choice for users who want more control than the one brush.

- **Follow the system's reduce-motion setting** (raised in 4.9b's planning; **for the Preferences window**): the app's own switch could start from the operating system's (Windows' animation effects, macOS's Reduce motion), and get a checkbox under Accessibility. Whether Avalonia can read the system's on every platform is still to be checked.

- **Custom cursors** (raised after 4.5's testing; **for M8**): the owner wants cursors of their own that show what each tool will do. Avalonia can make a cursor from a bitmap on every platform. Until then the tools use the system's: Avalonia has no move cursor on a Mac (its four-way arrows are the crosshair there), and on Windows the four-way arrows are also the Hand tool's pan cursor.
- **Esc as a default-tool key** (raised in 4.5's planning; **for M8**): Esc picks the Hand tool today. It could become a "default tool" setting, so users bind it to the tool they please.
- **Tool groups by keybind** (raised in 4.3's planning): the owner may rework tool groups so that each tool has a key of its own instead of the number keys choosing within a group. W for the Magic Wand is the first such key (ADR 0063).
- **Grow and Shrink dialogs** (raised in 4.3's planning): choosing how many cells to grow or shrink by, and perhaps whether Shrink eats into the canvas's edges.
- **Canvas-first layout, like Sketchbook and Excalidraw** (raised in M2 planning): the canvas stays the main character. Controls are docks that look like small floating widgets, anchored to part of the screen with an offset, like a Unity UI element anchored to the right with a position offset. The canvas paints the whole window, so art shows around and between the widgets and slides under them when panned. Widgets take up space all the same: centering, zoom-to-fit and scroll limits count them, and they always get clicks and other input before the canvas. On Windows and Linux the menu bar (File, Edit, View, Window and so on) is a small built-in strip along the top, whose fonts and colours can be customized later. On a Mac it stays in the system menu bar. The status bar is a small strip along the bottom, which a settings entry might turn off or edit. Those two are the only fixed things. The exact behavior gets designed with the owner in a later milestone.
- **Toolbar customizer** (raised after 2.2's testing as a "layout builder", and reshaped on 2026-11-04): a window for searching tools and dragging them anywhere, adding to toolbars or making new ones. Planned for M8.
- **Frosted glass and progressive blur for widgets** (from the docking brief): planned for M8, after a trial, with plain translucency until then.
- **Windows dragged out to a second monitor, Illustrator's collapse to icons, Unity's Panel and Collapse modes** (from the docking brief): parked (`docs/architecture/docking.md` §10).
- **Minimap** (raised after 2.2's testing; **remind the owner when the work turns mostly to UI design**): an optional panel showing where the view is on a big canvas, as Aseprite has, for people using 4000 × 4000 canvases. It answers the one thing lost by having no scrollbars.
- **Decisions for the docking pass** (step 2.5): decided on 2026-11-04, in `docs/architecture/docking.md`. Windows dock at the sides only, toolbars have a small grip, and toolbars and windows never share a tab or pass each other's height.
- **Eraser ideas** (2.4): a cursor that shows it's the eraser, and brush sizes (M3).
- **Layers panel ideas** (raised in 2.3): dragging rows to reorder, and icons instead of checkboxes, as part of the owner's design.
- **Debug menu in release builds** (raised in 1.5): hidden by default in release builds, but a setting, probably on an "Advanced" tab of the settings window (M8), turns it on for curious users and contributors hunting bugs. Today the Debug menu exists only in Debug builds.
- **Draw mode and text mode** (raised in 1.5): two primary ways of working. Draw mode works like an image editor, painting with brushes; text mode is a tool for typing text. Space + drag pans in draw mode only.
- **Document options** (raised in 1.5): the New dialog (1.6) chooses Unicode or ASCII only; document options should switch it later, with a warning that switching to ASCII removes every other character. Until then it's Document → ASCII Only.
- **Blinking caret** (raised in 1.5): blink at the system's caret rate where the OS has one (on Windows, the Control Panel keyboard setting), else every 0.5 s. The rate becomes a setting later (M8).
- **Rebinding the caret keys and jump sizes** (raised in 1.5; the jumps were built in 1.6): part of the shortcut settings (M8).
- **Typing pause as a setting** (raised in 1.5): the 1-second pause that ends an undo step, in text boxes and the Text tool, could be an advanced setting (M8).
- **How missing glyphs are flagged** (1.3): the orange and red cells are placeholders.
- **Removing the space option** (raised in M2b planning): the owner may drop the per-layer "spaces are empty" option one day. Nothing but the glyph plane of compositing depends on it, so removing it stays small (ADR 0036).
- **A custom colour picker** (raised in M2b planning): 2b.3a uses Avalonia's ColorPicker, which has a fixed layout that doesn't grow with its window. The owner decided on 2026-11-15 that we'll build our own, for precise control over its layout and each part. It's planned for M8; Avalonia's stays until then, for testing.
- **Reference image layer** (raised in M2b planning): an image layer to work from, which the eyedropper (2b.3b) picks colours from the same way as from the canvas.
- **Right-click paints the BG colour** (raised in M2b planning): maybe, for the brush. Right-click does nothing yet.
- **The Select tool** (raised in 2b.3a's planning; decided in 4.1): the selection tools don't replace the Hand tool. The shape selection tools are on M and the Magic Wand on W; the Move tool took V in 4.5. At the owner's request the Hand tool has no letter rather than H, and Esc keeps switching to it (ADRs 0055, 0066).
- **How the selection looks** (4.1, 4.2b): the running dashed outline, the hatching, the mode colours and the Polygonal Lasso's markers are placeholders. Their look, the speed, and a tint over the selected cells are the owner's call.
- **Typing pause that follows typing speed** (raised after 4.1's testing): parked. A fixed 1-second pause is used for now (ADR 0058).
- **Color and plugins** (decided after 2.3's testing, ADR 0032): colour and ANSI are in, as milestone M2b. Plugins are in, as M9 (first M8b, ADR 0046), with a built-in Discord ANSI message plugin. Opacity isn't planned; wide (CJK) characters could be a plugin.
- **Tool Options toolbar** (raised in M3 planning): it's built from the active tool's options as data, so it isn't a plain container of tool buttons. It will probably be edited through a menu of its own rather than by dragging its contents, and tool settings should be exportable one day (like brush presets).
- **Blend modes for the Brush** (raised in M3 planning): Blend only for now. Replace and Darken only could come later, perhaps from a dropdown on Tool Options where they show greyed out until then.
- **Erasing text and backgrounds separately** (raised in M3 planning): the owner wants to erase a background without erasing the text first. 3.4 built separate erasers: soft and hard for text, and hard for backgrounds. A better way, such as a toggle on Tool Options, gets found in the UI Pass (M8). A soft background eraser was parked here on 2026-11-24 rather than built in M5: fading a background towards none is really a soft BG Brush, and taking backgrounds from a share of cells looks noisy.
- **How ramp strokes round** (raised after 3.4's testing; **decide in M8**): the Soft Eraser always lightens at least one level, so a low Strength still clears `.`, but 1% and 10% look alike. The Brush still rounds to the nearest level, so repeated soft strokes stop darkening their edge short of the intensity. The owner leans towards at least one level, and will decide for both tools in the UI Pass.
- **Pen pressure choices** (raised in M3 planning): 3.7 made pressure scale how strongly the Brush and the Soft Eraser cover cells (ADR 0054). Later the user chooses what it controls (size, strength) and perhaps a curve. Checked on a real tablet in M10.
- **The pen's eraser end** (raised in 3.7's planning): turning the pen over could erase, as it does in painting apps. Today it paints like the tip.
- **Shipped or measured ramp order** (raised after 3.1's testing): Standard keeps its classic `.:-=+*#%@`, though every bundled font measures `-` lighter than `:`. The user could switch a ramp between its shipped order and the order the font's measured darkness gives.
- **Ramps and brushes across the whole darkness range** (raised after 3.1's testing): letters and symbols ink at most about a quarter of a cell (`@` is about 25%), while blocks reach all of it. Other ramps or brushes could make use of that later.
- **Notice when a file changes outside the app** (raised in 1.7): a message when the open document's file is deleted or changed elsewhere, instead of locking the file (ADR 0024). It's on the roadmap for M10.
