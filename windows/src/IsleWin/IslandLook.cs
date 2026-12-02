using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using IsleWin.Core;

namespace IsleWin;

/// The panel backgrounds' drawing, from Isle's IslandPrism.swift and IslandFloat.swift (the glass blend's numbers are
/// IslandGlass, in Core).
/// What Windows can't draw, and so isn't here: the camera's notch glow, Prism's black over the camera and the
/// Bleed haze (he draws all three only on a display with a camera notch, which no Windows display has), and
/// Prism's bending and rim of light (Apple's Liquid Glass draws those; his macOS 14 and 15 builds have neither).
public static class IslandLook
{
    // ---- the edge off the notch (IslandFloat) ----
    public const double RimOpacity = 0.2, GlassRimOpacity = 0.12, RimWidth = 1;
    public const double ShadowOpacity = 0.42, ShadowRadius = 12, ShadowDrop = 5;

    // ---- Prism's shape (IslandPrism, without the ribbon, as he ships it: `showsRibbon` is false) ----
    /// The open panel is this much wider each side and taller at the bottom; the content keeps its room.
    public const double PrismSideLip = 12, PrismLip = 12;
    /// Its bottom corners on the notch (the others' 22), its top flare there (the others' 12), and its corners
    /// all round off the notch (`IslandFloat.prismCrownRadius`).
    public const double PrismBottomRadius = 32, PrismNotchFlare = 6, PrismCrownRadius = 32;

    // ---- Prism's shade ----
    public const double EdgeTint = 0.12, Scrim = 0.10, LipTint = 0.08;
    public const double Rim = 17, RimFeather = 6, HorizonFeather = 18;
    static Color Black(double a) => Color.FromArgb((byte)Math.Round(Math.Clamp(a, 0, 1) * 255), 0, 0, 0);

    /// Prism's fill for a panel `w` × `h` (lip included): the cap; `EdgeTint` from the top to the horizon (where
    /// the content's room ends and the lip begins), clearing to `LipTint` across it; the scrim behind the content,
    /// `Rim` inside the walls with a soft edge, down to the horizon; and the black cover of the open on top.
    public static Brush PrismFill(double w, double h, double cover, double x = 0, double y = 0)
    {
        w = Math.Max(w, 1); h = Math.Max(h, 1);
        double horizon = h - PrismLip, f = HorizonFeather / 2;
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            var whole = new Rect(0, 0, w, h);
            double top = IslandGlass.Over(IslandGlass.CapBlack, EdgeTint), lip = IslandGlass.Over(IslandGlass.CapBlack, LipTint);
            var shade = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(0, h) };
            shade.GradientStops.Add(new GradientStop(Black(top), 0));
            shade.GradientStops.Add(new GradientStop(Black(top), Math.Max(0, horizon - f)));
            shade.GradientStops.Add(new GradientStop(Black(lip), Math.Min(h, horizon + f)));
            shade.GradientStops.Add(new GradientStop(Black(lip), h));
            dc.DrawRectangle(shade, null, whole);

            // the scrim: soft at the walls, and gone across the horizon
            double r = Rim, rf = RimFeather / 2;
            if (w > 2 * r)
            {
                var across = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(w, 0) };
                across.GradientStops.Add(new GradientStop(Black(0), (r - rf) / w));
                across.GradientStops.Add(new GradientStop(Black(Scrim), (r + rf) / w));
                across.GradientStops.Add(new GradientStop(Black(Scrim), (w - r - rf) / w));
                across.GradientStops.Add(new GradientStop(Black(0), (w - r + rf) / w));
                var down = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(0, h) };
                down.GradientStops.Add(new GradientStop(Colors.Black, Math.Max(0, horizon - f)));
                down.GradientStops.Add(new GradientStop(Colors.Transparent, Math.Min(h, horizon + f)));
                dc.PushOpacityMask(down);
                dc.DrawRectangle(across, null, whole);
                dc.Pop();
            }
            if (cover > 0) dc.DrawRectangle(new SolidColorBrush(Black(cover)), null, whole);
        }
        var brush = new DrawingBrush(drawing)
        {
            Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top,
            ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w, h),
            ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(x, y, w, h), // where the panel is in its path
        };
        brush.Freeze();
        return brush;
    }

    // ---- Glass's material ----
    /// The material's own shade, standing in for macOS's dark HUD material: a dark grey at 55% over the blur.
    public static readonly Color Material = Color.FromRgb(0x1C, 0x1C, 0x1E);
    public const double MaterialAlpha = 0.55;

    static readonly Dictionary<int, Brush> _glass = new();

    /// Glass's fill over the blur, `black` being the black on top of the material (the open's cover with his tint):
    /// the material, then black over it, as one colour. Drawn by the island itself, so its edge is the outline's,
    /// smooth; the blur under it only has to reach that edge.
    public static Brush GlassFill(double black)
    {
        black = Math.Clamp(black, 0, 1);
        int key = (int)Math.Round(black * 1000);
        if (_glass.TryGetValue(key, out var cached)) return cached;
        double a = 1 - (1 - MaterialAlpha) * (1 - black);
        double k = MaterialAlpha * (1 - black) / a; // the material's share of the colour
        var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(a * 255),
            (byte)Math.Round(Material.R * k), (byte)Math.Round(Material.G * k), (byte)Math.Round(Material.B * k)));
        brush.Freeze();
        return _glass[key] = brush;
    }

    /// Windows' "Transparency effects" (Settings › Personalization › Colors), his Reduce Transparency: off, the
    /// island stays black whatever the background.
    public static bool TransparencyOn()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("EnableTransparency") is not int v || v != 0;
        }
        catch { return true; }
    }
}
