// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Hosting;
using AskiiArt.Core.Tools;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace AskiiArt.App.Canvas;

/// <summary>
/// The platform's cursor for each <see cref="ToolCursor"/>, made when it's first needed. Where Avalonia has no cursors
/// that resize something, they're drawn (ADR 0090).
/// </summary>
/// <param name="theme">Where the look of the drawn ones is found.</param>
/// <param name="platform">The platform they're for.</param>
internal sealed class ToolCursors(IResourceHost theme, PlatformTraits platform)
{
    private readonly Dictionary<ToolCursor, Cursor> _made = [];

    /// <summary>The cursor for <paramref name="cursor"/>, or null for the normal arrow.</summary>
    public Cursor? For(ToolCursor cursor)
    {
        if (cursor == ToolCursor.Normal)
            return null;

        if (!_made.TryGetValue(cursor, out var made))
        {
            made = Make(cursor);
            _made.Add(cursor, made);
        }

        return made;
    }

    /// <summary>Lets go of the cursors made so far. They're made again if they're needed again.</summary>
    public void Release()
    {
        foreach (var cursor in _made.Values)
            cursor.Dispose();

        _made.Clear();
    }

    private Cursor Make(ToolCursor cursor) => cursor switch
    {
        ToolCursor.Move => new Cursor(platform.PanCursor),
        ToolCursor.ColumnDivider => new Cursor(StandardCursorType.SizeWestEast),
        ToolCursor.RowDivider => new Cursor(StandardCursorType.SizeNorthSouth),
        ToolCursor.SideEdge => Resize(StandardCursorType.SizeWestEast, 0),
        ToolCursor.TopOrBottomEdge => Resize(StandardCursorType.SizeNorthSouth, 90),
        ToolCursor.FallingCorner => Resize(StandardCursorType.TopLeftCorner, 45),
        ToolCursor.RisingCorner => Resize(StandardCursorType.TopRightCorner, -45),
        _ => throw new ArgumentOutOfRangeException(nameof(cursor), cursor, "It has no cursor.")
    };

    private Cursor Resize(StandardCursorType standard, double degrees) =>
        platform.HasResizeCursors ? new Cursor(standard) : DrawArrows(degrees);

    // Avalonia takes a cursor's image as one pixel per point, so it's as sharp as that allows on a high-density screen.
    private Cursor DrawArrows(double degrees)
    {
        var arrows = Find<Geometry>("AppResizeCursorArrows");
        var fill = Find<IBrush>("AppResizeCursorFillBrush");
        var outline = new Pen(Find<IBrush>("AppResizeCursorOutlineBrush"), Find<double>("AppResizeCursorOutlineThickness"),
            lineJoin: PenLineJoin.Round);
        var size = Find<int>("AppResizeCursorSize");
        var middle = size / 2;

        using var image = new RenderTargetBitmap(new PixelSize(size, size));
        using (var context = image.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateRotation(Matrix.ToRadians(degrees)) *
                                     Matrix.CreateTranslation(middle, middle)))
        {
            context.DrawGeometry(null, outline, arrows);
            context.DrawGeometry(fill, null, arrows);
        }

        return new Cursor(image, new PixelPoint(middle, middle));
    }

    private T Find<T>(string key)
    {
        if (theme.TryFindResource(key, out var value) && value is T found)
            return found;

        throw new InvalidOperationException($"The theme has no {typeof(T).Name} named {key}.");
    }
}
