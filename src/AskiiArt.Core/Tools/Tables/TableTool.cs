// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.Shapes;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>
/// The Table tool (ADR 0089), the Shapes group's. A drag places a table in the box from the cell it starts in to the
/// cell under the pointer, which Shift and Alt shape as they do a rectangle's, with the chosen number of columns and
/// rows. Until it's finished, its dividers can be dragged, and its edges and corners, which resize it. A click on an
/// edge adds a divider there, a right click or Backspace on a divider takes it away, and choosing another number of
/// columns or rows spaces them evenly.
/// The table shows in the document as it's edited. Every change is a step of the tool's own, which Undo and Redo go
/// through. Enter makes it one undo step of the document, as switching tools does. Esc takes it away, and Undo brings
/// it back until something else changes, all as with a gradient (ADR 0084).
/// </summary>
public sealed class TableTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.shapes.table";

    private readonly EditingSession _session;
    private readonly PaintColors _colors;
    private readonly ToolSettings _settings;
    private readonly ToolOptionValues[] _allOptions;
    private readonly ToolOptionValues _editedOptions = new(TableOptions.EditedGroup);
    private readonly Func<double> _cellWidthToHeight;

    // The table after each step, or null for none, as before it's placed and after Esc.
    private readonly ToolSteps<Table?> _steps = new(null);

    // What the table draws in the document, from the press that places it until it's finished or something else changes.
    private readonly LiveEdit _live;
    private Drawing? _drawn;

    // The cell the drag that places the table started in, until it's let go.
    private CellPoint? _placingFrom;
    private Drag? _drag;

    // The edited table's option that the last step changed, while that's still going on, as while its slider is dragged.
    // The next change of it belongs to the same step.
    private ToolOption? _adjusted;
    private bool _isFillingEditedOptions;

    private CanvasPoint _pointer;
    private CellPoint _pointerCell;
    private ToolModifiers _modifiers;
    private ToolMarkerReach _reach;
    private Shown _shown;

    /// <summary>Creates the tool for <paramref name="context"/>'s session.</summary>
    public TableTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _session = context.Session;
        _colors = context.Colors;
        _settings = context.Settings;
        _cellWidthToHeight = context.CellWidthToHeight;
        _allOptions = [.. TableOptions.AllGroups.Select(context.Settings.For)];
        _live = new LiveEdit(_session, UndoStepNames.Table);

        ShownOptions = OptionsToShow();
        foreach (var options in _allOptions)
            options.Changed += OnOptionsChanged;

        _colors.Changed += OnOptionsChanged;
        _session.Document.Changed += OnDocumentChanged;
        _live.Interrupted += OnInterrupted;
        _live.ActiveLayerChanged += OnActiveLayerChanged;
        _editedOptions.Changed += OnEditedOptionsChanged;
        _editedOptions.AdjustmentEnded += OnAdjustmentEnded;
    }

    /// <summary>Raised when the markers or the line change, or whether Undo or Redo is the tool's.</summary>
    public event EventHandler? OverlayChanged;

    /// <summary>Raised when <see cref="ShownOptions"/> changes.</summary>
    public event EventHandler? ShownOptionsChanged;

    /// <summary>The tool's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } = new(Id, "ToolTable", "tool.shapes.table", "shapes");

    /// <summary>Registers the tool, as DI does.</summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new TableTool(context))
    {
        OptionGroups = TableOptions.AllGroups,
        WarningFor = TableOptions.WarningFor,
        CharacterChosen = settings => ShapeOptions.ChooseCharacter(TableOptions.Group, settings)
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans, between drags too.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: dragging draws.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the tool takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>True from the press that places a table until it's finished or taken away.</summary>
    public bool IsEditing => _placingFrom is not null || _steps.Current is not null;

    /// <summary>True while there's a step of the table's to take back, Esc's too.</summary>
    public bool TakesUndo => _steps.CanUndo;

    /// <summary>True while there's a step of the table's to do again.</summary>
    public bool TakesRedo => _steps.CanRedo;

    /// <summary>
    /// Once a table is placed, its corners' markers, with a line along what the pointer is on: along the divider or edge
    /// it would drag, or, faded, where a click would add a divider.
    /// </summary>
    public ToolOverlay Overlay { get; private set; } = ToolOverlay.None;

    /// <summary>
    /// The tool's options that count now (<see cref="TableOptions.ShownIn"/>). Once a table is placed, Columns and Rows
    /// are its own.
    /// </summary>
    public IReadOnlyList<ShownToolOption> ShownOptions { get; private set; }

    /// <summary>
    /// Starts placing a table, unless the active layer is locked or hidden, or the table would draw the Character
    /// Brush's character and the document can't hold it. Once one is placed, takes hold of what the pointer is on.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        Follow(input);
        if (_steps.Current is { } table)
        {
            if (GripUnderPointer(table) is { } grip)
                _drag = new Drag(grip, table, _pointerCell);
        }
        else if (_session.CanEditActiveLayer && CanDraw())
        {
            // A table that Esc took away, or that was undone to nothing, can't be brought back once another is started.
            Clear();
            _live.Start();
            _placingFrom = _pointerCell;
        }

        Refresh();
    }

    /// <summary>Fits the new table to the box the drag has made so far, or moves what's held.</summary>
    public void PointerMoved(ToolPointerInput input)
    {
        Follow(input);
        FollowDrag();
        Refresh();
    }

    /// <summary>
    /// Places the table, unless its box is too small for one, or lets go of what's held. An edge let go in the cell it was
    /// pressed in gets a divider there.
    /// </summary>
    public void PointerReleased(ToolPointerInput input)
    {
        Follow(input);
        if (_placingFrom is not null)
        {
            var placed = TableToPointer();
            _placingFrom = null;
            if (placed is not null)
                Push(placed);
            else
                Clear();
        }
        else if (_drag is { } drag)
        {
            FollowDrag();
            _drag = null;
            var changed = drag.Table;
            if (!drag.HasMoved && _pointerCell == drag.PressedCell)
                changed = drag.Pressed.AddDivider(drag.Grip, _pointerCell) ?? drag.Pressed;

            if (changed != drag.Pressed)
                Push(changed);
        }

        Refresh();
    }

    /// <summary>Takes away the divider under the pointer.</summary>
    public void SecondaryPressed(ToolPointerInput input)
    {
        Follow(input);
        RemoveUnderPointer();
    }

    /// <summary>Follows Shift and Alt at once during a drag, though the pointer hasn't moved.</summary>
    public void ModifiersChanged(ToolModifiers modifiers)
    {
        if (modifiers == _modifiers)
            return;

        _modifiers = modifiers;
        FollowDrag();
        Refresh();
    }

    /// <summary>
    /// While a table is edited, Enter finishes it, Esc takes it away, and Backspace or Delete takes away the divider
    /// under the pointer. With none there they do nothing, rather than empty the selected cells. Otherwise none of them
    /// is the tool's, so Esc switches to the Hand tool (ADR 0041).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (!IsEditing)
            return false;

        switch (key)
        {
            case ToolKey.Enter:
                Finish();
                return true;
            case ToolKey.Escape:
                TakeAway();
                return true;
            case ToolKey.Backspace:
            case ToolKey.Delete:
                RemoveUnderPointer();
                return true;
            default:
                return false;
        }
    }

    /// <summary>The tool takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Takes back the last step, or just lets go of what's being dragged, which goes back.</summary>
    public void Undo()
    {
        var isDragging = _drag is not null;
        LetGo();
        if (!isDragging && _steps.CanUndo)
            _steps.Undo();

        Refresh();
    }

    /// <summary>Does again the step that was taken back last.</summary>
    public void Redo()
    {
        LetGo();
        if (_steps.CanRedo)
            _steps.Redo();

        Refresh();
    }

    /// <summary>Finishes the table as it is, so switching tools keeps it.</summary>
    public void Deactivate()
    {
        Finish();
        foreach (var options in _allOptions)
            options.Changed -= OnOptionsChanged;

        _colors.Changed -= OnOptionsChanged;
        _session.Document.Changed -= OnDocumentChanged;
        _live.Interrupted -= OnInterrupted;
        _live.ActiveLayerChanged -= OnActiveLayerChanged;
        _editedOptions.Changed -= OnEditedOptionsChanged;
        _editedOptions.AdjustmentEnded -= OnAdjustmentEnded;
    }

    private void Follow(ToolPointerInput input)
    {
        _pointer = input.Position;
        _pointerCell = input.Cell;
        _modifiers = input.Modifiers;
        _reach = input.MarkerReach;
    }

    private bool CanDraw()
    {
        var character = _settings.For(CharacterBrushOptions.Group).Get(CharacterBrushOptions.Character);
        return !ShapeOptions.UsesTheCharacter(TableOptions.Group, _settings) ||
               _session.Document.CharacterSet.Allows(character);
    }

    // The table in the box from the cell the placing drag started in to the pointer's, or null while the pointer is in
    // that cell or the box is too small for a table.
    private Table? TableToPointer()
    {
        if (_placingFrom is not { } start || start == _pointerCell)
            return null;

        var box = DragBox.Between(start, _pointerCell, _modifiers.HasFlag(ToolModifiers.Shift),
            _modifiers.HasFlag(ToolModifiers.Alt), _cellWidthToHeight());
        var options = _settings.For(TableOptions.Group);
        return Table.In(box, options.Get(TableOptions.Columns), options.Get(TableOptions.Rows));
    }

    // What's held moves as many cells as the pointer has since the press.
    private void FollowDrag()
    {
        if (_drag is not { } drag)
            return;

        var across = drag.Grip.Column is null ? 0 : _pointerCell.X - drag.PressedCell.X;
        var down = drag.Grip.Row is null ? 0 : _pointerCell.Y - drag.PressedCell.Y;
        if (!drag.HasMoved && across == 0 && down == 0)
            return;

        drag.HasMoved = true;
        drag.Table = drag.Pressed.Move(drag.Grip, across, down);
        if (drag.Grip.IsCorner && _modifiers.HasFlag(ToolModifiers.Shift))
            drag.Table = LookingSquare(drag.Table, drag);
    }

    // The table with the held corner moved on until its box looks square on screen, as a drag from the opposite corner
    // would make it.
    private Table LookingSquare(Table table, Drag drag)
    {
        var box = table.Box;
        var isLeft = drag.Grip.Column == 0;
        var isTop = drag.Grip.Row == 0;
        var corner = CornerOf(box, isLeft, isTop);
        var opposite = CornerOf(box, !isLeft, !isTop);
        var square = DragBox.Between(opposite, corner, looksSquare: true, fromCentre: false, _cellWidthToHeight());
        var pressed = CornerOf(drag.Pressed.Box, isLeft, isTop);
        var target = CornerOf(square, isLeft, isTop);
        return drag.Pressed.Move(drag.Grip, target.X - pressed.X, target.Y - pressed.Y);
    }

    private static CellPoint CornerOf(CellRect box, bool isLeft, bool isTop) =>
        new(isLeft ? box.Left : box.Right - 1, isTop ? box.Top : box.Bottom - 1);

    private TableGrip? GripUnderPointer(Table table) => table.GripAt(_pointer, _reach, _cellWidthToHeight());

    private void RemoveUnderPointer()
    {
        if (_drag is not null || _steps.Current is not { } table)
            return;

        if (GripUnderPointer(table) is { } grip && table.IsDivider(grip))
            Push(table.RemoveDivider(grip));

        Refresh();
    }

    private void Push(Table table)
    {
        _adjusted = null;
        _steps.Push(table);
    }

    private void LetGo()
    {
        _placingFrom = null;
        _drag = null;
        _adjusted = null;
    }

    // Enter, and switching tools.
    private void Finish()
    {
        if (ShownTable() is not null && ShapeOptions.UsesTheCharacter(TableOptions.Group, _settings) && CanDraw())
        {
            var character = _settings.For(CharacterBrushOptions.Group).Get(CharacterBrushOptions.Character);
            _settings.RecentGlyphs.Use(character);
        }

        Clear();
    }

    // Esc. Undo brings a placed table back, so nothing is a step of its own. One still being placed is just dropped.
    private void TakeAway()
    {
        var wasPlaced = _steps.Current is not null;
        LetGo();
        if (wasPlaced)
            _steps.Push(null);

        Refresh();
        if (!wasPlaced)
            Clear();
    }

    // Ends the table and forgets its steps, leaving what it drew in the document.
    private void Clear()
    {
        _live.End();
        LetGo();
        _steps.Clear();
        _drawn = null;
        Refresh();
    }

    // The table as it shows now: where the placing drag has got to, or with what's held where it is.
    private Table? ShownTable() => _placingFrom is not null ? TableToPointer() : _drag?.Table ?? _steps.Current;

    // Brings everything that shows in line with the table as it is now.
    private void Refresh()
    {
        var table = ShownTable();
        Draw(table);
        FillEditedOptions(table);
        ShowOptions();
        ShowOverlay(table);
    }

    // Draws the table as it is now in place of what it drew last, unless nothing would change.
    private void Draw(Table? table)
    {
        Drawing? drawing = null;
        if (table is not null && CanDraw())
            drawing = new Drawing(table, TableOptions.LookIn(_session.Document, _settings, _colors));

        if (drawing == _drawn)
            return;

        _live.Draw(() => drawing is null ? null : CommandFor(drawing));
        _drawn = drawing;
    }

    private CellEditCommand? CommandFor(Drawing drawing)
    {
        var cells = new ShapeCells(_session, drawing.Look.Foreground, drawing.Look.Background);
        TablePainter.Paint(cells, drawing.Table, drawing.Look);
        return cells.Build(UndoStepNames.Table);
    }

    // Columns and Rows show the table's own. Filling them in changes nothing about the table.
    private void FillEditedOptions(Table? table)
    {
        if (table is null || _placingFrom is not null)
            return;

        _isFillingEditedOptions = true;
        try
        {
            _editedOptions.Set(TableOptions.EditedColumns, table.Columns.CellCount);
            _editedOptions.Set(TableOptions.EditedRows, table.Rows.CellCount);
        }
        finally
        {
            _isFillingEditedOptions = false;
        }
    }

    private void ShowOptions()
    {
        var options = OptionsToShow();
        if (options.SequenceEqual(ShownOptions))
            return;

        ShownOptions = options;
        ShownOptionsChanged?.Invoke(this, EventArgs.Empty);
    }

    private ShownToolOption[] OptionsToShow()
    {
        var edited = _steps.Current is null ? null : _editedOptions;
        return [.. TableOptions.ShownIn(_session.Document, _settings, edited)];
    }

    private void ShowOverlay(Table? table)
    {
        var placed = _placingFrom is null ? table : null;
        TableGrip? pointedAt = null;
        Table? withDivider = null;
        if (placed is not null)
        {
            pointedAt = _drag?.Grip ?? GripUnderPointer(placed);
            if (pointedAt is { } grip && _drag is not { HasMoved: true })
                withDivider = placed.AddDivider(grip, _pointerCell);
        }

        var addsAt = withDivider is null ? (CellPoint?)null : _pointerCell;
        var shown = new Shown(placed, pointedAt, addsAt, TakesUndo, TakesRedo);
        if (shown == _shown)
            return;

        _shown = shown;
        Overlay = OverlayOf(shown);
        OverlayChanged?.Invoke(this, EventArgs.Empty);
    }

    private static ToolOverlay OverlayOf(Shown shown)
    {
        if (shown.Table is not { } table)
            return ToolOverlay.None;

        var markers = new List<ToolMarker>();
        foreach (var column in (int[])[0, table.Columns.CellCount])
        {
            foreach (var row in (int[])[0, table.Rows.CellCount])
            {
                var isPointedAt = shown.PointedAt == new TableGrip(column, row);
                markers.Add(new ToolMarker(MiddleOf(table.Columns[column], table.Rows[row]),
                    isPointedAt ? ToolMarkerKind.NodeUnderPointer : ToolMarkerKind.Node));
            }
        }

        if (shown.PointedAt is not { IsCorner: false } grip)
            return new ToolOverlay(Caret: null, Markers: markers);

        return new ToolOverlay(Caret: null, Path: LineOf(table, grip, shown.AddsAt),
            IsPathFaded: shown.AddsAt is not null, Markers: markers);
    }

    // Along the line the grip holds, or where a click on that edge, at `addsAt`, would add a divider.
    private static CanvasPoint[] LineOf(Table table, TableGrip grip, CellPoint? addsAt)
    {
        var isUpright = grip.Column is not null;
        if (addsAt is not null)
            isUpright = !isUpright;

        if (isUpright)
        {
            var x = addsAt?.X ?? table.Columns[grip.Column!.Value];
            return [MiddleOf(x, table.Rows.First), MiddleOf(x, table.Rows.Last)];
        }

        var y = addsAt?.Y ?? table.Rows[grip.Row!.Value];
        return [MiddleOf(table.Columns.First, y), MiddleOf(table.Columns.Last, y)];
    }

    private static CanvasPoint MiddleOf(int x, int y) => new(x + 0.5, y + 0.5);

    private void OnOptionsChanged(object? sender, EventArgs e) => Refresh();

    // The character set says which options there are. Changing it is a step of the document's, which ends the table, so
    // there's nothing to redraw.
    private void OnDocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (e.SettingsChanged)
            ShowOptions();
    }

    // The user chose another number of columns or rows for the table, which the next table starts with too. When fewer
    // fit, it's as many as fit, for both.
    private void OnEditedOptionsChanged(object? sender, EventArgs e)
    {
        if (_isFillingEditedOptions || _drag is not null || _steps.Current is not { } table)
            return;

        var columns = _editedOptions.Get(TableOptions.EditedColumns);
        var rows = _editedOptions.Get(TableOptions.EditedRows);
        var nextTable = _settings.For(TableOptions.Group);
        if (columns != table.Columns.CellCount)
        {
            var changed = table.Columns.WithCells(columns);
            Adjust(TableOptions.EditedColumns, table with { Columns = changed });
            nextTable.Set(TableOptions.Columns, changed.CellCount);
        }
        else if (rows != table.Rows.CellCount)
        {
            var changed = table.Rows.WithCells(rows);
            Adjust(TableOptions.EditedRows, table with { Rows = changed });
            nextTable.Set(TableOptions.Rows, changed.CellCount);
        }

        Refresh();
    }

    // The changes that one drag makes to an option's slider are one step. One that changes nothing about the table, as
    // when no more columns fit, isn't a step, so the next change mustn't be taken for part of it.
    private void Adjust(ToolOption option, Table changed)
    {
        if (_adjusted == option)
        {
            _steps.Replace(changed);
        }
        else if (changed != _steps.Current)
        {
            _steps.Push(changed);
            _adjusted = option;
        }
    }

    private void OnAdjustmentEnded(object? sender, EventArgs e) => _adjusted = null;

    // Something other than the table changed the history, such as a click in the History window, so the table ends where
    // it is.
    private void OnInterrupted(object? sender, EventArgs e) => Clear();

    // The table stays on the layer it was drawn on, whose lines it joins.
    private void OnActiveLayerChanged(object? sender, EventArgs e) => Finish();

    // What the pointer holds: the table and the pointer's cell as they were when it was pressed, and the table with
    // what's held where it is now.
    private sealed class Drag(TableGrip grip, Table pressed, CellPoint pressedCell)
    {
        public TableGrip Grip { get; } = grip;

        public Table Pressed { get; } = pressed;

        public CellPoint PressedCell { get; } = pressedCell;

        public bool HasMoved { get; set; }

        public Table Table { get; set; } = pressed;
    }

    // What the document shows of the table now, so a pointer move that changes none of it draws nothing new.
    private sealed record Drawing(Table Table, TableLook Look);

    // What the overlay shows now, and whose Undo and Redo are. AddsAt is the cell a click would add a divider at.
    private readonly record struct Shown(
        Table? Table,
        TableGrip? PointedAt,
        CellPoint? AddsAt,
        bool TakesUndo,
        bool TakesRedo);
}
