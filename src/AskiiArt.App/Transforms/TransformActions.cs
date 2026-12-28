// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Actions;
using AskiiArt.App.Canvas;
using AskiiArt.App.Documents;
using AskiiArt.App.Resources;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Transforms;
using CommunityToolkit.Mvvm.Input;

namespace AskiiArt.App.Transforms;

/// <summary>
/// The Edit menu's flips and turns of the active layer's selected cells, or of the whole layer when nothing is selected
/// (ADRs 0092, 0093). They're greyed out while the active layer is locked or hidden.
/// <para>
/// Their shortcuts are Shift with a letter, which types a capital in the Text tool and in text boxes, so the canvas
/// handles them, as it does the single letters (<see cref="CanvasViewModel.TryUseShiftedLetter"/>). An action's own
/// shortcuts would be taken by macOS's menu bar first.
/// </para>
/// </summary>
internal sealed class TransformActions(ActiveDocument activeDocument, CanvasViewModel canvas) : IActionProvider
{
    public IEnumerable<AppAction> CreateActions()
    {
        var flipHorizontally = CommandFor(Reorientation.FlipHorizontally);
        var flipVertically = CommandFor(Reorientation.FlipVertically);
        var rotateRightPerceptually = CommandFor(Reorientation.RotateRightPerceptually);
        var rotateLeftPerceptually = CommandFor(Reorientation.RotateLeftPerceptually);
        var rotateRightMathematically = CommandFor(Reorientation.RotateRightMathematically);
        var rotateLeftMathematically = CommandFor(Reorientation.RotateLeftMathematically);
        RelayCommand[] commands =
        [
            flipHorizontally, flipVertically, rotateRightPerceptually, rotateLeftPerceptually,
            rotateRightMathematically, rotateLeftMathematically
        ];

        // New brings a new session. The active layer decides whether the commands are available, and changes to the
        // document lock, unlock, hide and show it.
        var followedSession = activeDocument.Session;
        Follow(followedSession);
        activeDocument.SessionChanged += (_, _) =>
        {
            Unfollow(followedSession);
            followedSession = activeDocument.Session;
            Follow(followedSession);
            NotifyAll();
        };

        yield return new AppAction(TransformActionIds.FlipHorizontally, nameof(Strings.ActionFlipHorizontally),
            flipHorizontally, []);
        yield return new AppAction(TransformActionIds.FlipVertically, nameof(Strings.ActionFlipVertically),
            flipVertically, []);
        yield return new AppAction(TransformActionIds.RotateRightPerceptually,
            nameof(Strings.ActionRotateRightPerceptually), rotateRightPerceptually, []);
        yield return new AppAction(TransformActionIds.RotateLeftPerceptually,
            nameof(Strings.ActionRotateLeftPerceptually), rotateLeftPerceptually, []);
        yield return new AppAction(TransformActionIds.RotateRightMathematically,
            nameof(Strings.ActionRotateRightMathematically), rotateRightMathematically, []);
        yield return new AppAction(TransformActionIds.RotateLeftMathematically,
            nameof(Strings.ActionRotateLeftMathematically), rotateLeftMathematically, []);

        void Follow(EditingSession session)
        {
            session.ActiveLayerChanged += OnActiveLayerChanged;
            session.Document.Changed += OnDocumentChanged;
        }

        void Unfollow(EditingSession session)
        {
            session.ActiveLayerChanged -= OnActiveLayerChanged;
            session.Document.Changed -= OnDocumentChanged;
        }

        void OnActiveLayerChanged(object? sender, EventArgs e) => NotifyAll();

        void OnDocumentChanged(object? sender, DocumentChangedEventArgs e) => NotifyAll();

        void NotifyAll()
        {
            foreach (var command in commands)
                command.NotifyCanExecuteChanged();
        }
    }

    private RelayCommand CommandFor(Reorientation change) =>
        new(() => canvas.TryReorientCells(change), () => canvas.CanReorientCells);
}
