// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Editing;

namespace AskiiArt.Core.Tools.Shapes;

/// <summary>
/// What a tool draws in the document and keeps changing, over many drags, until the user finishes it, as a gradient
/// (ADR 0084) and a table (ADR 0089) are. It's real cells through a <see cref="LiveShape"/>, so the history has one step
/// for it however often it changes. It also says when something other than the tool gets in the way.
/// </summary>
internal sealed class LiveEdit(EditingSession session, string stepNameKey)
{
    private LiveShape? _shape;

    // The document's newest undo step as this left it, so a change from elsewhere can be told from its own.
    private IDocumentCommand? _newestStep;
    private bool _isDrawing;

    /// <summary>
    /// Raised when something else changed the history, such as a click in the History window. What's drawn can't be
    /// changed any more then, so the tool should <see cref="End"/> it. Saving changes no step, so it isn't raised.
    /// </summary>
    public event EventHandler? Interrupted;

    /// <summary>Raised when another layer becomes the active one. What's drawn stays on the layer it was drawn on.</summary>
    public event EventHandler? ActiveLayerChanged;

    /// <summary>Starts with nothing drawn, on the active layer.</summary>
    public void Start()
    {
        End();
        _shape = new LiveShape(session, stepNameKey);
        _newestStep = session.History.NewestStep;
        session.History.StateChanged += OnHistoryChanged;
        session.ActiveLayerChanged += OnActiveLayerChanged;
    }

    /// <summary>
    /// Takes back what was drawn last and draws with what <paramref name="createCommand"/> makes, which may be null for
    /// nothing. The command is made once the old drawing is gone, so it sees what's underneath, and the document says it
    /// changed once for both. Does nothing unless started.
    /// </summary>
    public void Draw(Func<CellEditCommand?> createCommand)
    {
        ArgumentNullException.ThrowIfNull(createCommand);
        if (_shape is not { } shape)
            return;

        _isDrawing = true;
        try
        {
            using (session.Document.BeginChanges())
            {
                shape.TakeBack();
                shape.Show(createCommand());
            }
        }
        finally
        {
            _isDrawing = false;
        }

        _newestStep = session.History.NewestStep;
    }

    /// <summary>Stops, leaving what was drawn last in the document as an ordinary undo step.</summary>
    public void End()
    {
        session.History.StateChanged -= OnHistoryChanged;
        session.ActiveLayerChanged -= OnActiveLayerChanged;
        _shape = null;
        _newestStep = null;
    }

    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        if (!_isDrawing && !ReferenceEquals(session.History.NewestStep, _newestStep))
            Interrupted?.Invoke(this, EventArgs.Empty);
    }

    private void OnActiveLayerChanged(object? sender, EventArgs e) =>
        ActiveLayerChanged?.Invoke(this, EventArgs.Empty);
}
