namespace IsleWin.Core;

/// The glass backgrounds' numbers (his IslandGlass.swift and IslandPrism.swift): how the open's black gives way to
/// the glass, and Prism's cap. Drawn by IslandLook in the app.
public static class IslandGlass
{
    /// Black laid over the material in Glass.
    public const double GlassTint = 0.25;
    /// The open's blend: all black below 0.1 of the open, all glass from 0.6 (before the content fades in at 0.65).
    public const double BlendStart = 0.1, BlendEnd = 0.6;

    /// How much black still covers the glass at `progress` of the open (0 closed, 1 open), `lift` of the way off
    /// the notch (0 docked, 1 floating): off it nothing covers it, and the island is glass closed as well as open.
    public static double BlackCover(double progress, double lift)
    {
        double u = Math.Clamp((progress - BlendStart) / (BlendEnd - BlendStart), 0, 1);
        return (1 - u * u * (3 - 2 * u)) * (1 - Math.Clamp(lift, 0, 1));
    }

    /// Whether the glass needs drawing at all: once off the notch, else past `BlendStart` of the open.
    public static bool ShowsGlass(double progress, double lift) => lift > 0 || progress > BlendStart;

    /// Black `a` with black `b` drawn over it, as one alpha.
    public static double Over(double a, double b) => 1 - (1 - a) * (1 - b);

    // ---- Prism's cap ----
    /// The cap: whatever is lighter than grey 0.34 behind the lens is brought 82% of the way down to it, so white
    /// comes out at 0.459. Windows can't darken only what's lighter, so it is one even black that takes white to
    /// exactly that: the same over a bright window, darker than his over a dark one.
    public const double Cap = 0.34, CapStrength = 0.82;
    public static double CapBlack => 1 - (CapStrength * Cap + (1 - CapStrength));

}
