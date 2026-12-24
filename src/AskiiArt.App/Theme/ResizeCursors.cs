// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Hosting;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace AskiiArt.App.Theme;

/// <summary>
/// The cursors over the edges and corners of something that can be resized, made when they're first needed. Where
/// Avalonia has none, they're drawn (ADR 0090).
/// </summary>
/// <param name="theme">Where the look of the drawn ones is found.</param>
/// <param name="platform">The platform they're for.</param>
internal sealed class ResizeCursors(IResourceHost theme, PlatformTraits platform)
{
    private readonly Dictionary<ResizeEdge, Cursor> _made = [];

    /// <summary>The cursor over <paramref name="edge"/>.</summary>
    public Cursor For(ResizeEdge edge)
    {
        if (!_made.TryGetValue(edge, out var made))
        {
            made = Make(edge);
            _made.Add(edge, made);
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

    private Cursor Make(ResizeEdge edge) => edge switch
    {
        ResizeEdge.Side => Make(StandardCursorType.SizeWestEast, 0),
        ResizeEdge.TopOrBottom => Make(StandardCursorType.SizeNorthSouth, 90),
        ResizeEdge.TopLeftCorner => Make(StandardCursorType.TopLeftCorner, 45),
        ResizeEdge.TopRightCorner => Make(StandardCursorType.TopRightCorner, -45),
        ResizeEdge.BottomLeftCorner => Make(StandardCursorType.BottomLeftCorner, -45),
        ResizeEdge.BottomRightCorner => Make(StandardCursorType.BottomRightCorner, 45),
        _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, "It has no cursor.")
    };

    private Cursor Make(StandardCursorType standard, double degrees) =>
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
