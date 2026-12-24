// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Docking.Dragging;
using AskiiArt.Docking.Layouts;
using AskiiArt.Docking.Solving;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AskiiArt.App.Shell.Docking;

/// <summary>A window's view has just been made.</summary>
internal sealed class WindowFrameCreatedEventArgs(string windowId, WindowFrame frame) : EventArgs
{
    public string WindowId { get; } = windowId;

    public WindowFrame Frame { get; } = frame;
}

/// <summary>A handle that resizes a side's windows has just been made.</summary>
internal sealed class StackResizeHandleCreatedEventArgs(StackResizeHandleId id, Control handle) : EventArgs
{
    public StackResizeHandleId Id { get; } = id;

    public Control Handle { get; } = handle;
}

internal sealed partial class DockingHost
{
    private sealed class WindowDragDisplay(string windowId, LayoutSize heldSize, LayoutInsets safeArea,
        WindowPlaceholderView marker, WindowPlaceholderView tabMarker, LandingOutline tabOutline,
        WindowLandingPreview landing)
    {
        public string WindowId { get; } = windowId;

        public LayoutSize HeldSize { get; } = heldSize;

        public LayoutInsets SafeAreaAtStart { get; } = safeArea;

        /// <summary>The thin strip showing roughly where the window would go.</summary>
        public WindowPlaceholderView Marker { get; } = marker;

        /// <summary>The "+" tab, lent to the tab strip of the dock window it would join as a tab.</summary>
        public WindowPlaceholderView TabMarker { get; } = tabMarker;

        /// <summary>The dashed outline around the dock window it would join as a tab.</summary>
        public LandingOutline TabOutline { get; } = tabOutline;

        public WindowLandingPreview Landing { get; } = landing;

        public List<(DropZoneView View, WindowDropZone Zone)> Zones { get; } = [];

        public WindowDragPreview? Preview { get; set; }

        /// <summary>The tab strip showing the "+" tab, while one is.</summary>
        public DockTabStrip? IncomingTabStrip { get; set; }
    }

    private readonly Dictionary<StackResizeHandleId, StackResizeHandleView> _stackResizeHandles = [];
    private WindowDragDisplay? _windowDrag;
    private LayoutInsets? _safeAreaDuringResize;

    /// <summary>Raised when a window's view is made, which can happen again if it's closed and reopened.</summary>
    public event EventHandler<WindowFrameCreatedEventArgs>? WindowFrameCreated;

    /// <summary>Raised when a handle for resizing a side's windows is made.</summary>
    public event EventHandler<StackResizeHandleCreatedEventArgs>? StackResizeHandleCreated;

    /// <summary>
    /// Lets the window follow the pointer, and shows the strips along the sides' edges. No window shows its buttons until
    /// the drag ends, because windows moving under the pointer would make them flicker.
    /// </summary>
    /// <param name="windowId">The window being dragged.</param>
    /// <param name="windowDrag">What the drag can do.</param>
    public void BeginWindowDrag(string windowId, WindowDrag windowDrag)
    {
        var marker = new WindowPlaceholderView(_metrics!) { ZIndex = DropZoneLayer, IsVisible = false };
        var tabOutline = new LandingOutline(_metrics!) { ZIndex = DropZoneLayer, IsVisible = false, IsHitTestVisible = false };
        var landing = new WindowLandingPreview(_metrics!) { ZIndex = LandingLayer, IsVisible = false };
        Children.Add(marker);
        Children.Add(tabOutline);
        Children.Add(landing);

        var drag = new WindowDragDisplay(windowId, windowDrag.HeldSize, SafeArea, marker,
            new WindowPlaceholderView(_metrics!), tabOutline, landing);
        foreach (var zone in windowDrag.Zones.Where(IsShown))
        {
            var view = new DropZoneView(_metrics!.MotionDuration, _metrics.DropZoneDimmedOpacity) { ZIndex = DropZoneLayer };
            drag.Zones.Add((view, zone));
            Children.Add(view);
        }

        _windowDrag = drag;
        _windows[windowId].ZIndex = DraggedLayer;
        SetWindowButtonsHidden(true);
    }

    /// <summary>Moves the dragged window, and shows what a drop would do.</summary>
    /// <param name="preview">What a drop would do, and where the window is held.</param>
    public void MoveWindowDrag(WindowDragPreview preview)
    {
        if (_windowDrag is not { } drag)
            return;

        drag.Preview = preview;
        drag.Landing.IsVisible = preview.Landing is not null;
        drag.Marker.IsVisible = preview.Room is not null;
        drag.TabOutline.IsVisible = preview.IncomingTab is not null;
        ShowIncomingTab(drag, preview.IncomingTab);

        foreach (var (view, zone) in drag.Zones)
            view.IsOutlined = preview.Zone == zone;

        _windows[drag.WindowId].IsAnchoring = preview.Zone is not null;
        Show(preview.Layout, _catalog!, _metrics!, animate: true);
    }

    /// <summary>Takes away the placeholder and strips. The next <see cref="Show"/> says where everything goes.</summary>
    public void EndWindowDrag()
    {
        if (_windowDrag is not { } drag)
            return;

        foreach (var (view, _) in drag.Zones)
            FadeOutAndRemove(view);

        ShowIncomingTab(drag, null);
        FadeOutAndRemove(drag.Marker);
        Children.Remove(drag.TabOutline);
        FadeOutAndRemove(drag.Landing);
        _windows[drag.WindowId].IsAnchoring = false;
        _windowDrag = null;
        SetWindowButtonsHidden(false);
    }

    /// <summary>
    /// Holds the canvas still while the user resizes something, until <see cref="EndWindowResize"/>. No window shows its
    /// buttons meanwhile, as during a drag.
    /// </summary>
    public void BeginWindowResize()
    {
        _safeAreaDuringResize = SafeArea;
        SetWindowButtonsHidden(true);
    }

    /// <summary>Shows what a resize would do, with no sliding, so that nothing trails behind the pointer.</summary>
    public void ShowWindowResize(DockingLayout layout) => Show(layout, _catalog!, _metrics!);

    /// <summary>Lets the canvas move again.</summary>
    public void EndWindowResize()
    {
        _safeAreaDuringResize = null;
        SetWindowButtonsHidden(false);
    }

    private static string WindowMotion(string windowId) => "window:" + windowId;

    // The zones along edges, which would be hard to find otherwise. A lone window's side looks empty while it's held, so
    // its edge strip shows as an empty side's does.
    private static bool IsShown(WindowDropZone zone) => zone.Kind is WindowDropKind.EmptySide or WindowDropKind.SideEdge
        or WindowDropKind.OwnPlace;

    // In the tab strip of the dock window it would join, which is the frame showing in that group. Only one strip shows
    // it at a time.
    private void ShowIncomingTab(WindowDragDisplay drag, IncomingTab? incoming)
    {
        var strip = incoming is not null && _windows.TryGetValue(incoming.ShowingWindowId, out var frame) ? frame.Tabs : null;
        if (drag.IncomingTabStrip is { } shown && shown != strip)
            shown.HideIncomingTab();

        drag.IncomingTabStrip = strip;
        if (incoming is not null && strip is not null && _catalog!.Windows.TryGetValue(drag.WindowId, out var entry))
            strip.ShowIncomingTab(incoming.Index, entry.Title, drag.TabMarker);
    }

    private void SetWindowButtonsHidden(bool areHidden)
    {
        foreach (var frame in _windows.Values)
            frame.AreButtonsHidden = areHidden;
    }

    private void ShowWindows(DockingLayout layout, ShellCatalog catalog)
    {
        var windowIds = layout.OpenWindowIds().Where(catalog.Windows.ContainsKey).ToHashSet(StringComparer.Ordinal);

        foreach (var windowId in _windows.Keys.Where(id => !windowIds.Contains(id)))
            _motions.Forget(WindowMotion(windowId));

        RemoveAllExcept(_windows, windowIds);

        foreach (var windowId in windowIds.Where(id => !_windows.ContainsKey(id)))
            AddWindowFrame(windowId, catalog.Windows[windowId]);

        var shownTabStrips = _windows.Values
            .Where(frame => frame is { IsDocked: true, IsVisible: true })
            .Select(frame => new ShownTabStrip(frame.Tabs.WindowIds, frame.Tabs.ScrollOffset))
            .ToList();

        foreach (var (windowId, frame) in _windows)
        {
            frame.IsFloating = false;
            frame.IsDocked = false;
            frame.ZIndex = windowId == _windowDrag?.WindowId ? DraggedLayer : WindowLayer;
        }

        ShowDockTabs(layout, catalog, shownTabStrips);

        for (var index = 0; index < layout.FloatingWindows.Count; index++)
        {
            if (!_windows.TryGetValue(layout.FloatingWindows[index].WindowId, out var frame))
                continue;

            frame.IsFloating = true;
            if (layout.FloatingWindows[index].WindowId != _windowDrag?.WindowId)
                frame.ZIndex = FloatingWindowLayer + index;
        }

        ShowStackResizeHandles(layout);
    }

    // Every window in a dock group has the group's tabs. A held window looks like a floating one, as a tab torn off
    // would, whatever it would be if it landed. The strip that shows next starts where the group's strip was, so
    // showing another tab doesn't make the tabs jump.
    private void ShowDockTabs(DockingLayout layout, ShellCatalog catalog, IReadOnlyList<ShownTabStrip> shownTabStrips)
    {
        var groups = layout.Sides
            .Where(side => side.Kind == SideKind.Dock)
            .SelectMany(side => side.Columns)
            .SelectMany(column => column.Groups);

        foreach (var group in groups)
        {
            List<DockTab> tabs =
            [
                .. group.WindowIds.Where(catalog.Windows.ContainsKey).Select(id => new DockTab(id, catalog.Windows[id].Title)),
            ];

            var scrolledTo = ScrollOffsetBefore(group, shownTabStrips);
            foreach (var tab in tabs)
            {
                if (!_windows.TryGetValue(tab.WindowId, out var frame))
                    continue;

                frame.IsDocked = tab.WindowId != _windowDrag?.WindowId;
                frame.Tabs.SetTabs(tabs, group.Selected, scrolledTo);
            }
        }
    }

    // The strip that showed most of the group's tabs, or of two that showed as many, the one that showed fewer others.
    private static double? ScrollOffsetBefore(WindowGroup group, IReadOnlyList<ShownTabStrip> shownTabStrips) =>
        shownTabStrips
            .Select(strip => (strip, Shared: strip.WindowIds.Count(group.WindowIds.Contains)))
            .Where(candidate => candidate.Shared > 0)
            .OrderByDescending(candidate => candidate.Shared)
            .ThenBy(candidate => candidate.strip.WindowIds.Count)
            .Select(candidate => (double?)candidate.strip.ScrollOffset)
            .FirstOrDefault();

    // A dock window's tab strip as it was before the layout changed.
    private sealed record ShownTabStrip(IReadOnlyList<string> WindowIds, double ScrollOffset);

    // From the frames showing, because a hidden frame's tabs haven't been laid out. A tab not laid out yet is left out,
    // and its group's tabs are then taken to share the strip.
    private Dictionary<string, double> MeasuredTabLengths()
    {
        var lengths = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var frame in _windows.Values.Where(frame => frame is { IsDocked: true, IsVisible: true }))
        {
            foreach (var (windowId, length) in frame.Tabs.TabLengths.Where(tab => tab.Value > 0))
                lengths[windowId] = length;
        }

        return lengths;
    }

    private Dictionary<string, double> MeasuredTabStripOffsets()
    {
        var offsets = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var frame in _windows.Values.Where(frame => frame is { IsDocked: true, IsVisible: true }))
        {
            var offset = frame.TabStripOffset;
            foreach (var windowId in frame.Tabs.WindowIds)
                offsets[windowId] = offset;
        }

        return offsets;
    }

    private void AddWindowFrame(string windowId, ShellWindowEntry entry)
    {
        var frame = new WindowFrame { Title = entry.Title, Body = entry.CreateView(), ZIndex = WindowLayer };
        frame.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = _metrics!.MotionDuration }];
        frame.SetCloseCommand(entry.CloseCommand, windowId);
        frame.SetResizeCursors(_resizeCursors);
        frame.Tabs.WheelStep = _metrics.ToolbarWheelStep;
        frame.Tabs.FadeLength = _metrics.ToolbarFadeLength;

        frame.Tabs.TabMenuRequested += (_, e) => OpenTabMenu(e.WindowId, e.Tab);

        if (entry.CreateMenu?.Invoke() is { } menu)
        {
            frame.TitleMenu = menu;

            // From here, because a window's own Close item takes the window out of the app window. A tab's place is only
            // for that opening, and right-clicking the title row opens it at the pointer again.
            menu.Closed += (_, _) =>
            {
                menu.PlacementTarget = null;
                RaiseEvent(new RoutedEventArgs(PanelEvents.DoneTypingEvent));
            };
        }

        _windows.Add(windowId, frame);
        Children.Add(frame);
        WindowFrameCreated?.Invoke(this, new WindowFrameCreatedEventArgs(windowId, frame));
    }

    // A tab's own window's menu, placed at the tab, because the window's own title row is hidden unless its tab is the
    // selected one.
    private void OpenTabMenu(string windowId, Control tab)
    {
        if (_windows.TryGetValue(windowId, out var owner))
            owner.OpenMenu(tab);
    }

    private void ShowStackResizeHandles(DockingLayout layout)
    {
        var ids = StackResizeHandles.IdsIn(layout).ToHashSet();
        RemoveAllExcept(_stackResizeHandles, ids);

        foreach (var id in ids.Where(id => !_stackResizeHandles.ContainsKey(id)))
        {
            var handle = new StackResizeHandleView(id) { ZIndex = StackResizeHandleLayer };
            _stackResizeHandles.Add(id, handle);
            Children.Add(handle);
            StackResizeHandleCreated?.Invoke(this, new StackResizeHandleCreatedEventArgs(id, handle));
        }
    }

    private void MeasureWindows(SolvedLayout solved, Size availableSize)
    {
        foreach (var group in solved.WindowGroups)
        {
            foreach (var windowId in group.WindowIds)
                MeasureWindow(windowId, group.Bounds, group.IsTitleOnly);
        }

        foreach (var window in solved.FloatingWindows)
            MeasureWindow(window.WindowId, window.Bounds, window.IsTitleOnly);

        foreach (var handle in _stackResizeHandles.Values)
            handle.Measure(availableSize);

        if (_windowDrag is not { } drag)
            return;

        // A dragged window keeps its size and its contents, whatever it would get if it landed.
        _windows[drag.WindowId].Measure(new Size(drag.HeldSize.Width, drag.HeldSize.Height));
        drag.Marker.Measure(SizeOf(_solved?.DropMarker));
        drag.TabOutline.Measure(SizeOf(drag.Preview?.IncomingTab?.GroupBounds));
        drag.Landing.Measure(SizeOf(drag.Preview?.Landing));
        foreach (var (view, zone) in drag.Zones)
            view.Measure(SizeOf(zone.Bounds));
    }

    private void MeasureWindow(string windowId, LayoutRect bounds, bool isTitleOnly)
    {
        if (windowId == _windowDrag?.WindowId || !_windows.TryGetValue(windowId, out var frame))
            return;

        frame.IsTitleOnly = isTitleOnly;
        frame.Measure(new Size(bounds.Width, bounds.Height));
    }

    private void ArrangeWindows(SolvedLayout solved, ShellLayoutMetrics metrics)
    {
        foreach (var group in solved.WindowGroups)
        {
            // Only the selected tab's window shows, and the others wait in the same place.
            foreach (var windowId in group.WindowIds)
            {
                if (!_windows.TryGetValue(windowId, out var frame))
                    continue;

                frame.IsVisible = windowId == group.Selected || windowId == _windowDrag?.WindowId;
                ArrangeWindow(windowId, frame, group.Bounds, metrics);
            }
        }

        foreach (var window in solved.FloatingWindows)
        {
            if (!_windows.TryGetValue(window.WindowId, out var frame))
                continue;

            frame.IsVisible = true;
            ArrangeWindow(window.WindowId, frame, window.Bounds, metrics);
        }

        foreach (var handle in StackResizeHandles.For(solved, metrics.Docking))
        {
            if (_stackResizeHandles.TryGetValue(handle.Id, out var view))
                view.Arrange(ToRect(handle.Bounds));
        }

        if (_windowDrag is { Preview: not null } drag)
            ArrangeWindowDrag(drag, drag.Preview);
    }

    private void ArrangeWindow(string windowId, WindowFrame frame, LayoutRect bounds, ShellLayoutMetrics metrics)
    {
        if (windowId == _windowDrag?.WindowId)
            return;

        var motion = WindowMotion(windowId);
        frame.Arrange(ToRect(_motions.Advance(motion, bounds, Now, metrics.MotionDuration, Slides(motion))));
    }

    // The window follows the pointer even past the app window's edge, as a toolbar does, and the landing preview shows
    // where a drop would float it back to.
    private void ArrangeWindowDrag(WindowDragDisplay drag, WindowDragPreview preview)
    {
        _motions.Place(WindowMotion(drag.WindowId), preview.Held);
        _windows[drag.WindowId].Arrange(ToRect(preview.Held));

        foreach (var (view, zone) in drag.Zones)
            view.Arrange(ToRect(zone.Bounds));

        drag.Landing.Arrange(ToRect(preview.Landing ?? default));

        // Where the solver left room for it, straight there, without sliding, since a strip can turn from across to down
        // between one zone and the next. The windows around it slide.
        drag.Marker.Arrange(ToRect(_solved?.DropMarker ?? default));
        drag.TabOutline.Arrange(ToRect(preview.IncomingTab?.GroupBounds ?? default));
    }
}
