// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Transforms;

/// <summary>
/// The character that looks like another one flipped or turned (ADR 0092): <c>/</c> flipped is <c>\</c>, and
/// <c>-</c> turned is <c>|</c>. A character with no such twin stays as it is, and letters and digits never change,
/// though some look alike flipped. The one exception is a <c>v</c> that stands for an arrow, which whoever asks has to
/// know (see <see cref="Find"/>).
/// <para>
/// The characters are listed by how they behave, each list with its <see cref="TwinKinds"/>, so that swapping can be
/// limited to some kinds, and adding a character is adding it to a list.
/// </para>
/// </summary>
public sealed class GlyphTwins
{
    /// <summary>The character that points down as <c>^</c> points up, when it isn't a letter.</summary>
    public static readonly Rune DownwardV = new('v');

    // Each is four characters that point left, up, right and down, so a turn to the right goes on to the next.
    private static readonly (TwinKinds Kind, string Glyphs)[] _pointingToSides =
    [
        (TwinKinds.Arrows, "<^>v"), (TwinKinds.Arrows, "←↑→↓"), (TwinKinds.Arrows, "⇐⇑⇒⇓"),
        (TwinKinds.Arrows, "↞↟↠↡"), (TwinKinds.Arrows, "↤↥↦↧"), (TwinKinds.Arrows, "⇠⇡⇢⇣"),
        (TwinKinds.Arrows, "⇦⇧⇨⇩"), (TwinKinds.Arrows, "◀▲▶▼"), (TwinKinds.Arrows, "◁△▷▽"),
        (TwinKinds.Arrows, "◂▴▸▾"), (TwinKinds.Arrows, "◃▵▹▿"), (TwinKinds.Arrows, "◐◓◑◒"),
        (TwinKinds.Blocks, "▌▀▐▄"), (TwinKinds.Blocks, "▏▔▕▁")
    ];

    // Each is four characters that belong at the top left, top right, bottom right and bottom left.
    private static readonly (TwinKinds Kind, string Glyphs)[] _pointingToCorners =
    [
        (TwinKinds.Lines, "╭╮╯╰"), (TwinKinds.Blocks, "▘▝▗▖"), (TwinKinds.Blocks, "▛▜▟▙"),
        (TwinKinds.Arrows, "◤◥◢◣"), (TwinKinds.Arrows, "◸◹◿◺"), (TwinKinds.Arrows, "↖↗↘↙"),
        (TwinKinds.Arrows, "⇖⇗⇘⇙"), (TwinKinds.Arrows, "◜◝◞◟"), (TwinKinds.Arrows, "◰◳◲◱"),
        (TwinKinds.Arrows, "◴◷◶◵"), (TwinKinds.Brackets, "⌈⌉⌋⌊")
    ];

    // Pairs that lie along one axis and the other: only a turn swaps them.
    private static readonly (TwinKinds Kind, string Glyphs)[] _alongAxes =
    [
        (TwinKinds.Lines, "-|"), (TwinKinds.Lines, "┄┆"), (TwinKinds.Lines, "┅┇"), (TwinKinds.Lines, "┈┊"),
        (TwinKinds.Lines, "┉┋"), (TwinKinds.Lines, "╌╎"), (TwinKinds.Lines, "╍╏"), (TwinKinds.Arrows, "↔↕"),
        (TwinKinds.Arrows, "⇔⇕")
    ];

    // Pairs that lie along one diagonal and the other: either flip swaps them, and so does a turn.
    private static readonly (TwinKinds Kind, string Glyphs)[] _alongDiagonals =
    [
        (TwinKinds.Slashes, "/\\"), (TwinKinds.Slashes, "╱╲"), (TwinKinds.Blocks, "▚▞"), (TwinKinds.Arrows, "⤡⤢")
    ];

    // Pairs that open right and left. Nothing looks like them turned.
    private static readonly (TwinKinds Kind, string Glyphs)[] _openingSideways =
    [
        (TwinKinds.Brackets, "()"), (TwinKinds.Brackets, "[]"), (TwinKinds.Brackets, "{}"),
        (TwinKinds.Brackets, "«»"), (TwinKinds.Brackets, "‹›"), (TwinKinds.Brackets, "⟨⟩")
    ];

    // Pairs of a low mark and a high one, which a flip left to right leaves alone.
    private static readonly (TwinKinds Kind, string Glyphs)[] _lowAndHigh =
    [
        (TwinKinds.Dots, ".'"), (TwinKinds.Dots, ",`"), (TwinKinds.Underscores, "_‾")
    ];

    private const int FirstBoxCharacter = 0x2500;
    private const int LastBoxCharacter = 0x257F;
    private const int FirstBraille = 0x2800;
    private const int LastBraille = 0x28FF;

    private readonly Dictionary<Rune, Rune> _mirrored = [];
    private readonly Dictionary<Rune, Rune> _upsideDown = [];
    private readonly Dictionary<Rune, Rune> _turnedRight = [];

    /// <summary>The twins of the characters of <paramref name="kinds"/>. The rest stay as they are.</summary>
    public GlyphTwins(TwinKinds kinds)
    {
        Kinds = kinds;
        foreach (var glyphs in Of(kinds, _pointingToSides))
        {
            Swap(_mirrored, glyphs[0], glyphs[2]);
            Swap(_upsideDown, glyphs[1], glyphs[3]);
            TurnThrough(glyphs);
        }

        foreach (var glyphs in Of(kinds, _pointingToCorners))
        {
            Swap(_mirrored, glyphs[0], glyphs[1]);
            Swap(_mirrored, glyphs[2], glyphs[3]);
            Swap(_upsideDown, glyphs[0], glyphs[3]);
            Swap(_upsideDown, glyphs[1], glyphs[2]);
            TurnThrough(glyphs);
        }

        foreach (var glyphs in Of(kinds, _alongAxes))
            Swap(_turnedRight, glyphs[0], glyphs[1]);

        foreach (var glyphs in Of(kinds, _alongDiagonals))
        {
            Swap(_mirrored, glyphs[0], glyphs[1]);
            Swap(_upsideDown, glyphs[0], glyphs[1]);
            Swap(_turnedRight, glyphs[0], glyphs[1]);
        }

        foreach (var glyphs in Of(kinds, _openingSideways))
            Swap(_mirrored, glyphs[0], glyphs[1]);

        foreach (var glyphs in Of(kinds, _lowAndHigh))
            Swap(_upsideDown, glyphs[0], glyphs[1]);

        // A line along the bottom or the top of its cell runs along a side once it's turned.
        if (kinds.HasFlag(TwinKinds.Underscores))
        {
            _turnedRight[new Rune('_')] = new Rune('|');
            _turnedRight[new Rune('‾')] = new Rune('|');
        }

        if (kinds.HasFlag(TwinKinds.Lines))
            AddBoxCharacters();

        if (kinds.HasFlag(TwinKinds.Blocks))
            AddBraille();
    }

    /// <summary>The twins of every kind of character.</summary>
    public static GlyphTwins All { get; } = new(TwinKinds.All);

    /// <summary>The kinds of characters that are swapped.</summary>
    public TwinKinds Kinds { get; }

    /// <summary>
    /// What <paramref name="glyph"/> looks most like once it stands as <paramref name="orientation"/> says, among the
    /// characters <paramref name="characterSet"/> has, or <paramref name="glyph"/> itself when nothing does.
    /// </summary>
    /// <param name="glyph">The character.</param>
    /// <param name="orientation">How it's flipped and turned.</param>
    /// <param name="characterSet">What the document can hold.</param>
    /// <param name="isLetter">
    /// Whether a <c>v</c> is a letter, as in a word, so it stays, rather than an arrow pointing down.
    /// </param>
    public Rune Find(Rune glyph, CellOrientation orientation, CharacterSet characterSet, bool isLetter = false)
    {
        if (isLetter && glyph == DownwardV)
            return glyph;

        var twin = orientation.IsMirrored ? TwinIn(_mirrored, glyph) : glyph;
        if (orientation.IsUpsideDown)
        {
            twin = TwinIn(_upsideDown, TwinIn(_mirrored, twin));
        }
        else
        {
            for (var turn = 0; turn < orientation.QuarterTurns; turn++)
                twin = TwinIn(_turnedRight, twin);
        }

        return characterSet.Allows(twin) ? twin : glyph;
    }

    private static IEnumerable<string> Of(TwinKinds kinds, (TwinKinds Kind, string Glyphs)[] lists) =>
        lists.Where(list => kinds.HasFlag(list.Kind)).Select(list => list.Glyphs);

    private static Rune TwinIn(Dictionary<Rune, Rune> twins, Rune glyph) => twins.GetValueOrDefault(glyph, glyph);

    private static void Swap(Dictionary<Rune, Rune> twins, char first, char second)
    {
        twins[new Rune(first)] = new Rune(second);
        twins[new Rune(second)] = new Rune(first);
    }

    private void TurnThrough(string glyphs)
    {
        for (var index = 0; index < glyphs.Length; index++)
            _turnedRight[new Rune(glyphs[index])] = new Rune(glyphs[(index + 1) % glyphs.Length]);
    }

    // A box-drawing character made of arms becomes the one whose arms point the new ways, at the same weights. The
    // rounded corners have the same arms as the square ones, so they're in a list of their own above.
    private void AddBoxCharacters()
    {
        for (var value = FirstBoxCharacter; value <= LastBoxCharacter; value++)
        {
            var glyph = new Rune(value);
            if (_turnedRight.ContainsKey(glyph) || !LineJoins.TryGetArms(glyph, out var arms))
                continue;

            AddBoxTwin(_mirrored, glyph, arms with { Left = arms.Right, Right = arms.Left });
            AddBoxTwin(_upsideDown, glyph, arms with { Up = arms.Down, Down = arms.Up });
            AddBoxTwin(_turnedRight, glyph, new LineArms(arms.Left, arms.Up, arms.Right, arms.Down));
        }
    }

    private static void AddBoxTwin(Dictionary<Rune, Rune> twins, Rune glyph, LineArms arms)
    {
        if (LineJoins.BoxCharacterFor(arms) is { } twin)
            twins[glyph] = twin;
    }

    // Braille's dots trade places exactly when flipped, but 2 × 4 of them don't fit a cell turned by 90°.
    private void AddBraille()
    {
        for (var value = FirstBraille; value <= LastBraille; value++)
        {
            var dots = value - FirstBraille;
            _mirrored[new Rune(value)] = new Rune(FirstBraille + MovedDots(dots, "34501276"));
            _upsideDown[new Rune(value)] = new Rune(FirstBraille + MovedDots(dots, "62175403"));
        }
    }

    // Unicode numbers the dots down the left column and then the right, but adds the bottom two last: 0 1 2 6 and
    // 3 4 5 7. Each digit says which dot the one at its place goes to.
    private static int MovedDots(int dots, string destinations)
    {
        var moved = 0;
        for (var dot = 0; dot < destinations.Length; dot++)
        {
            if ((dots & (1 << dot)) != 0)
                moved |= 1 << (destinations[dot] - '0');
        }

        return moved;
    }
}
