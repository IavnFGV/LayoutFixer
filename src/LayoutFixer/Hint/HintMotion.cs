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
internal readonly record struct HintFrame(string State, Heart Heart, FlowerPose Pose, double Written, bool AtRest);

/// <summary>
/// The heart flies out to the word, passes it as a text cursor and comes back; the petals close meanwhile. The table is hero.json.
/// A new correction starts from the place where the heart is.
/// </summary>
internal sealed class HintMotion(RayMotion policy)
{
    internal static MotionHeroDefinition Table { get; } = Read();
    private readonly HeroMotion hero = new(Table, "дома", policy);
    private Func<double, Heart> home = _ => default, cursor = _ => default;
    private Heart origin;
    private double petals = 1, started;

    /// <param name="home">Where the heart is in the flower: in the bud it sits elsewhere.</param>
    /// <param name="cursor">Where the cursor is when this share of the word is done.</param>
    internal void Fix(Func<double, Heart> home, Func<double, Heart> cursor, double now, (double X, double Y) moved = default)
    {
        var fresh = hero.State == "дома";
        var frame = Frame(now);
        petals = fresh ? 1 : frame.Pose.Open;
        // The hint may stand in another place now, but the heart goes on from where it was on the screen.
        origin = fresh ? home(1) : frame.Heart with { X = frame.Heart.X + moved.X, Y = frame.Heart.Y + moved.Y };
        (this.home, this.cursor, started) = (home, cursor, now);
        hero.Dispatch("W", "text.fixed", now);
    }

    /// <summary>Nothing to correct: the flower only stands there.</summary>
    internal void Stay(Func<double, Heart> home) => this.home = home;

    internal HintFrame Frame(double now)
    {
        while (hero.State != "дома" && hero.Complete(now) && hero.Dispatch("S", "motion.end", hero.LastEnd)) { }
        var p = hero.Progress(now);
        var closing = Math.Max(0, petals - (now - started) / Timings.Get("flight").Seconds);
        switch (hero.State)
        {
            case "летит":
                return new(hero.State, Heart.Mix(origin, cursor(0), MotionEase.At("flight", p)), new(closing), 0, false);
            case "работает":
                var written = MotionEase.At("hero-run", p);
                return new(hero.State, cursor(written), new(closing), written, false);
            case "возвращается":
                return new(hero.State, Heart.Mix(cursor(1), home(0), MotionEase.At("flight", p)), new(0), 1, false);
            case "раскрывается":
                return new(hero.State, home(p), new(p), 1, false);
            default:
                var swing = p < 1 ? MotionEase.At("shake", p) * Math.PI / 180 : 0;
                return new(hero.State, home(1), new(1, swing), 1, p >= 1);
        }
    }

    private static MotionHeroDefinition Read()
    {
        using var file = new StreamReader(typeof(HintMotion).Assembly.GetManifestResourceStream("hero.json")!);
        return MotionHeroDefinition.Parse(file.ReadToEnd());
    }
}
