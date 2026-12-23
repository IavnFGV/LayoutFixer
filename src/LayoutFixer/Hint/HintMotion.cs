using System.IO;
using Palisadnik.Motion;
using Palisadnik.Motion.Data;

namespace LayoutFixer.Hint;

/// <summary>The yellow heart: a short upright line. Units of the window.</summary>
internal readonly record struct Heart(double X, double Y, double Half, double Width)
{
    internal static Heart Mix(Heart a, Heart b, double p) => new(RaySignShape.Mix(a.X, b.X, p), RaySignShape.Mix(a.Y, b.Y, p),
        RaySignShape.Mix(a.Half, b.Half, p), RaySignShape.Mix(a.Width, b.Width, p));
}

/// <param name="Written">The share of the word that is already corrected.</param>
internal readonly record struct HintFrame(string State, Heart Heart, double Written, bool AtRest);

/// <summary>
/// The heart flies out to the word, passes it as a text cursor and comes back; the petals stand still. The table is hero.json.
/// A new correction starts from the place where the heart is.
/// </summary>
internal sealed class HintMotion(RayMotion policy)
{
    internal static MotionHeroDefinition Table { get; } = Read();
    private readonly HeroMotion hero = new(Table, "дома", policy);
    private Func<double, Heart> cursor = _ => default;
    private Heart home, origin;

    /// <param name="cursor">Where the cursor is when this share of the word is done.</param>
    internal void Fix(Heart home, Func<double, Heart> cursor, double now, (double X, double Y) moved = default)
    {
        var fresh = hero.State == "дома";
        var frame = Frame(now);
        // The hint may stand in another place now, but the heart goes on from where it was on the screen.
        origin = fresh ? home : frame.Heart with { X = frame.Heart.X + moved.X, Y = frame.Heart.Y + moved.Y };
        (this.home, this.cursor) = (home, cursor);
        hero.Dispatch("W", "text.fixed", now);
    }

    /// <summary>Nothing to correct: the flower only stands there.</summary>
    internal void Stay(Heart home) => this.home = home;

    internal HintFrame Frame(double now)
    {
        // Without animation the work is done at once.
        while (!policy.Allows(RayRole.Morph) && hero.Dispatch("S", "motion.end", now)) { }
        hero.Advance(now);
        var p = hero.Progress(now);
        switch (hero.State)
        {
            case "летит":
                return new(hero.State, Heart.Mix(origin, cursor(0), MotionEase.At("flight", p)), 0, false);
            case "работает":
                var written = MotionEase.At("hero-run", p);
                return new(hero.State, cursor(written), written, false);
            case "возвращается":
                return new(hero.State, Heart.Mix(cursor(1), home, MotionEase.At("flight", p)), 1, false);
            default:
                return new(hero.State, home, 1, true);
        }
    }

    private static MotionHeroDefinition Read()
    {
        using var file = new StreamReader(typeof(HintMotion).Assembly.GetManifestResourceStream("hero.json")!);
        return MotionHeroDefinition.Parse(file.ReadToEnd());
    }
}
