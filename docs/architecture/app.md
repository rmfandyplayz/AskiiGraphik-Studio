<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
<!-- Written with Claude Code (Anthropic). -->

# The app: canvas, shell and settings

Part of the architecture docs. Section numbers are shared by all of them; [ARCHITECTURE.md](../ARCHITECTURE.md) says which file has which.

## 12. Rendering (the App's canvas control)

- **One custom control** draws the whole canvas. There are no per-cell controls and no `TextBlock`s.
- **Virtualized:** it draws only the cells that intersect the viewport, so cost scales with the number of visible cells, not with document size.
- **Dirty regions:** only the regions that changed are re-composited from their layers (§5.9). Avalonia always repaints a control as a whole, so each frame redraws the visible cells from the cached composite and the glyph atlas, which is cheap. A cache of pre-drawn tiles gets added only if measurements show it's needed.
- **Draw order:** composite (paper, cell backgrounds, glyphs in their colours) → grid lines (toggleable, fainter under selection hatching) → selection hatching (left off the hovered cell) and outlines (or what a selection tool's gesture would leave) → hover highlight, caret and brush outline → the tool's line, its closing line and its markers. Overlays never touch the document.
- **Zoom:** discrete steps (25% to 800%) where the cell size lands on whole device pixels, so no seams appear between cells. Zoom centers on the cursor.
- **Pan** with the mouse wheel, middle-drag or Space-drag (when the tool allows it, §8.1). Scrollbars exist but are off for now (ADR 0035). Wheel events are grouped into gestures, so a touchpad's glide never turns into a zoom (ADR 0018).
- **How far the view scrolls** (ADR 0072): over the canvas, the zone around it and any selection past that zone with as much room around it, plus a 64-pixel margin. It keeps the canvas centred while that fits. It keeps still while something may be moving (a gesture, an arrow held, and 0.4 s after), then glides back out of space nothing needs.
- **Following** (ADRs 0076, 0077): a paste not fully in view, and the selection after a run of arrow presses that moved it, bring the view to their centre.
  - It stays at the current zoom if they fit there with the margin round them, else it zooms out to the largest step at which they do, or to 25%. It never zooms in.
  - The view and the zoom go there at once and only the drawing glides, scaled and shifted by a `ViewTransform` each frame. Meanwhile the zoom is locked (`IsZoomLocked`), and scrolling, panning or a gesture end the glide.
- **HiDPI:** rendering must be crisp under Windows display scaling (125%, 150%, …) and on Retina displays. Test both.
- **Target:** smooth zoom, pan and brush strokes on a 500 × 500 canvas (§21).
- **Drawing approach:** a custom draw operation paints through a direct Skia lease, one batched `DrawAtlas` call per atlas page. It measured 1.2–4× faster than drawing atlas bitmaps through Avalonia's `DrawingContext` (ADR 0015).
  - **Colours:** each glyph carries its colour in that call, and the visible cells' backgrounds are one image with a pixel per cell, stretched over them without smoothing (ADR 0038).
  - **Selection hatching** is drawn the same way: a small tile of stripes, shifted by parts of a pixel as it moves (ADR 0062), shown through an image with a pixel per visible cell, in one draw. The grid is drawn through another such image that dims it under the hatching (ADR 0061).

## 14. App shell and UI decoupling

### 14.1 MVVM

Views are thin: AXAML plus minimal code-behind, where code-behind is needed for things like the canvas. View models hold state and call into Core. View models never reference Avalonia controls.

### 14.2 Actions

Every operation the user can invoke (Undo, Save, New Layer, Select Brush, Zoom In, …) is an **action**. An action has a stable id, a localized label key, an icon key, default shortcut(s), an enabled/checked state, and an execute method. Menus, toolbars, context menus, shortcuts and (later) a command palette all bind to **action ids**. That's what lets toolbars be rearranged and shortcuts be rebound without touching any logic.

Actions are different from document *commands* (§9): a command is an undoable change to the document, and an action may create one.

### 14.3 Shortcuts

Shortcuts are defined per action and are platform-aware: `Ctrl` on Windows and Linux corresponds to `Cmd` on macOS. Use Avalonia's platform hotkey configuration and never hardcode `Ctrl`. User rebinding comes later and is stored in settings. A shortcut that text boxes also edit with (Select All, Undo, Redo, Copy, Cut, Paste) goes to a text box that has the keyboard instead, from the key and from the menu (ADR 0057).

Menus are Avalonia native menus built from a menu layout of action ids: the system menu bar on macOS (with About in the application menu), and on Windows and Linux a menu bar in a plain strip along the top of the window (ADR 0007, ADR 0035).

### 14.4 Panels and docking

Each panel (layers, tool options, ramps, character picker, history, …) is a self-contained view and view model that doesn't know where it's hosted. The user calls these **windows**, and the code calls them panels, because `Window` is an Avalonia class. The shell has its own docking system (ADR 0035), and [docking.md](docking.md) is its spec. Steps 2.5c to 2.5f built toolbars, widgets, floating windows and docks, with dragging and resizing, and 2.5g finished the spec with the opening rules and polish.

The canvas is the main character. It paints everything between the menu bar and the status bar, which are plain strips, and `DockingHost` lies on top with no background: art shows around windows and toolbars and through them, and they always get input first. They still take up space: centering, zoom and scroll limits work within the **safe area** they leave free. The window has a minimum size, lowered to fit small screens.

The layout is plain data (`DockingLayout`), saved in settings. `LayoutSolver` turns it and the current sizes into rectangles, and `LayoutEdits` turns one layout into the next. All of that is in `AskiiArt.Docking`, with no UI, so its rules are tested without one. Windows and toolbars are registered by id (`ShellCatalog`).

### 14.5 Theming, icons and text

- **Design tokens:** colors, spacing, corner radii and font sizes are defined once, in a theme resource dictionary. Placeholder UI uses only these tokens, never literal colors or sizes, so the owner's design system can replace them. Light and dark themes come from swapping token sets.
- **Icons:** referenced by icon key through a single lookup. Placeholder icons can be simple shapes or text glyphs. The owner's icon set replaces the files, not the code.
- **User-visible strings:** every one lives in resource files (`.resx`) from day one and is accessed through strongly typed keys. There are no literal UI strings in AXAML or C#.

### 14.6 Placeholder UI policy

Claude Code may build any temporary UI it needs to exercise a feature. Keep it plain and functional, build it only from tokens, resource strings and actions, and make it obviously temporary. Don't spend effort polishing UI the owner will replace. Every placeholder choice is listed in `docs/TEMPORARY-UI.md`, the owner's checklist when designing. When the owner delivers a design, integrating it is its own roadmap step.

## 15. Settings and user data

- Settings are stored as versioned JSON in the platform's app-data folder (`%APPDATA%` on Windows, `~/Library/Application Support` on macOS, `$XDG_CONFIG_HOME` or `~/.config` on Linux). Resolve the folder with `Environment.GetFolderPath`; never hardcode paths (ADR 0026).
- Settings hold preferences, ramps and brush presets, the dock layout, shortcut bindings, recent files and the user font list. *Since 3.5 (ADR 0052):* the user's ramps are saved whenever they change, as are the user's character sets and the recent characters since 3.6 (ADR 0053). The tool options, each tool group's last tool and the FG and BG colours are saved when the window closes, as the layout is, and anything saved that no longer applies is ignored. *Since 4.9b (ADR 0072):* `"reduceMotion": "true"` stills all of the app's motion from the next start, by setting every motion token to zero; it has no UI until there's a Preferences window.
- Corrupt settings never stop the app from starting. Back up the bad file, load defaults, and tell the user.

## 20. Threading, errors and logging

- The document is changed **only on the UI thread**. Heavy work (image conversion, export, compression) runs as a background task. It reports progress, supports cancellation, and returns a result that the UI thread applies as a command.
- **Saving and text export are the exception so far:** reading the document has to happen on the UI thread, so turning it into JSON or text happens there, and only compressing and writing run in the background, with no progress or cancel (ADRs 0021, 0022). The owner tried this at 4096 × 4096 and text export felt instant. Revisit it with PNG export (M7), where rendering takes real time.
- **Fills, gradients and the Magic Wand** run on the UI thread too, since they follow a drag and are fast enough at 500 × 500 (§21, ADR 0088).
- No `async void` except in event handlers, and no fire-and-forget work without error handling.
- Unhandled exceptions are logged with context and shown to the user as a clear message, and the app tries to keep the document safe by offering to save a recovery copy. Exceptions are never swallowed silently. How each kind of exception is handled is in ADR 0008.
- Logs go to a rolling file in the per-machine (local, non-roaming) app-data folder, under `Logs` (ADR 0006). A Help → "Open log folder" menu item makes bug reports easy.

## 25. Platform differences

The same code runs on Windows, macOS and Linux, and what differs is in as few places as possible (ADR 0087).

- **Simple differences** are traits in `PlatformTraits` (App, `Hosting/`): where settings go, whether the app outlives its window, the system menu bar, the caret's keys, Ctrl or Cmd, the pan cursor, whether Avalonia has cursors for resizing. Each is named after what differs, not after the platform. `PlatformTraits.Current` is the running platform's, and a test can use any platform's.
- **Nothing else asks which OS this is.** Code takes the traits it needs.
- **Different behaviour,** rather than a different value, gets an interface or base class with an implementation per platform, chosen at startup through DI. Add one when something first needs it; nothing does yet.
- **Native calls** stay in small classes of their own, such as `MacOSDocumentEdited`, and check whether the feature is there rather than which OS it is.
- **OS versions** are checked only in `PlatformTraits` or where an implementation is chosen, with a comment naming the bug or the missing feature.
- **Core, Imaging and Docking** have no platform checks.
