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

/// Glass's material: a click-through window under the island that never takes focus, blurring what's behind it,
/// shaped to the panel's outline each frame it changes. His Glass draws its material the same way, in a window of
/// its own under the island (`IslandGlassWindow`); his is the system's dark HUD material, this is Windows' acrylic
/// blur with a dark tint standing in for it (forced dark, as his is).
public sealed class GlassBackdrop : Window
{
    const int GWL_EXSTYLE = -20, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80, WS_EX_TRANSPARENT = 0x20;
    const uint SWP_NOMOVE = 0x2, SWP_NOSIZE = 0x1, SWP_NOACTIVATE = 0x10;
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
    [DllImport("gdi32.dll")] static extern IntPtr CreatePolygonRgn(POINT[] pts, int n, int mode);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
    [DllImport("gdi32.dll")] static extern int CombineRgn(IntPtr dst, IntPtr a, IntPtr b, int mode);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h, ref WindowCompositionData d);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct AccentPolicy { public int State, Flags; public uint Gradient; public int Animation; }
    [StructLayout(LayoutKind.Sequential)] struct WindowCompositionData { public int Attribute; public IntPtr Data; public int Size; }
    const int WCA_ACCENT_POLICY = 19, ACCENT_ENABLE_ACRYLICBLURBEHIND = 4, ALTERNATE = 1, RGN_OR = 2;

    /// The material's own tint (ABGR): a dark grey at 55%, standing in for macOS's dark HUD material, under the
    /// island's own 25% black.
    const uint Tint = 0x8C1E1C1C;

    IntPtr _hwnd, _island;
    string _key = "";
    bool _shown;
    int _restack;

    public GlassBackdrop(Window island)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize;
        Focusable = false; IsHitTestVisible = false;
        Width = island.Width; Height = island.Height; Left = island.Left; Top = island.Top;
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _island = new WindowInteropHelper(island).Handle;
            SetWindowLong(_hwnd, GWL_EXSTYLE, GetWindowLong(_hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT);
            var accent = new AccentPolicy { State = ACCENT_ENABLE_ACRYLICBLURBEHIND, Flags = 2, Gradient = Tint };
            int size = Marshal.SizeOf(accent);
            var p = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(accent, p, false);
                var data = new WindowCompositionData { Attribute = WCA_ACCENT_POLICY, Data = p, Size = size };
                SetWindowCompositionAttribute(_hwnd, ref data);
            }
            finally { Marshal.FreeHGlobal(p); }
            SetWindowRgn(_hwnd, CreateRectRgn(0, 0, 0, 0), true);
        };
    }

    /// Show the material inside `outline` (in the island window's coordinates), or none. `key` names the outline,
    /// so an unchanged frame costs nothing.
    public void Update(Window island, Geometry? outline, string key)
    {
        if (Left != island.Left) Left = island.Left;
        if (Top != island.Top) Top = island.Top;
        if (Width != island.Width) Width = island.Width;
        if (Height != island.Height) Height = island.Height;
        if (!_shown) { Show(); _shown = true; }
        if (_hwnd == IntPtr.Zero) return;
        if (outline == null) key = "";
        // other topmost windows (the taskbar) come and go: keep this one right under the island
        if (outline != null && (++_restack % 30 == 0 || _key.Length == 0))
            SetWindowPos(_hwnd, _island, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        if (key == _key) return;
        _key = key;
        SetWindowRgn(_hwnd, outline == null ? CreateRectRgn(0, 0, 0, 0) : Region(outline), true);
    }

    IntPtr Region(Geometry outline)
    {
        var m = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
        var flat = outline.GetFlattenedPathGeometry(0.25, ToleranceType.Absolute);
        IntPtr all = CreateRectRgn(0, 0, 0, 0);
        foreach (var fig in flat.Figures)
        {
            var pts = new List<POINT> { Px(fig.StartPoint, m) };
            foreach (var seg in fig.Segments)
            {
                if (seg is PolyLineSegment pl) foreach (var p in pl.Points) pts.Add(Px(p, m));
                else if (seg is LineSegment l) pts.Add(Px(l.Point, m));
            }
            if (pts.Count < 3) continue;
            var rgn = CreatePolygonRgn(pts.ToArray(), pts.Count, ALTERNATE);
            CombineRgn(all, all, rgn, RGN_OR);
            DeleteObject(rgn);
        }
        return all;
    }

    static POINT Px(Point p, Matrix m) { var d = m.Transform(p); return new POINT { X = (int)Math.Round(d.X), Y = (int)Math.Round(d.Y) }; }
}
