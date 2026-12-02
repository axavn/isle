using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using IsleWin.Core;
using Windows.UI.Composition;
using ContainerVisual = Windows.UI.Composition.ContainerVisual;
using Windows.UI.Composition.Desktop;

namespace IsleWin;

/// Glass's blur, in a window of its own just under the island, as his Glass draws its material in a window of its
/// own (`IslandGlassWindow`). Windows' blur of what's behind a window (the host backdrop, Windows 11) is drawn with
/// Windows.UI.Composition; it ignores a window region, so the outline is traced with bands of it (`GlassBands`).
/// The window has no surface of its own (no redirection bitmap), so outside the bands it is see-through, and it is
/// layered and transparent to the mouse, so clicks go through it. The island draws the material's shade over it.
public sealed unsafe class GlassBackdrop : IDisposable
{
    const int WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000,
        WS_EX_TOPMOST = 0x8, WS_EX_NOREDIRECTIONBITMAP = 0x00200000;
    const uint WS_POPUP = 0x80000000, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40, SWP_NOMOVE = 0x2, SWP_NOSIZE = 0x1;
    const int DWMWA_USE_HOSTBACKDROPBRUSH = 17;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASSEX { public int cbSize, style; public IntPtr lpfnWndProc; public int cbClsExtra, cbWndExtra; public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string? lpszMenuName, lpszClassName; public IntPtr hIconSm; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct DQOptions { public int dwSize, threadType, apartmentType; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassExW(ref WNDCLASSEX c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(int ex, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string? n);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr m, string n);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    [DllImport("CoreMessaging.dll")] static extern int CreateDispatcherQueueController(DQOptions o, out IntPtr controller);

    static IntPtr _queue; // the UI thread's DispatcherQueue, which a Compositor needs; kept for the app's life
    static bool _registered;

    readonly IntPtr _hwnd, _island;
    readonly Compositor _comp;
    readonly DesktopWindowTarget _target;
    readonly ContainerVisual _root;
    readonly CompositionBrush _blur;
    readonly List<SpriteVisual> _bands = new();
    RECT _at;
    string _key = "";
    int _restack;

    /// The backdrop, or null where Windows has no host backdrop (before Windows 11): Glass is then its shade alone.
    public static GlassBackdrop? TryCreate(Window island)
    {
        try { return new GlassBackdrop(island); }
        catch (Exception e) { App.Log("Glass has no blur here: " + e.Message); return null; }
    }

    GlassBackdrop(Window island)
    {
        _island = new WindowInteropHelper(island).Handle;
        if (Windows.System.DispatcherQueue.GetForCurrentThread() == null && _queue == IntPtr.Zero)
            Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(new DQOptions { dwSize = 12, threadType = 2, apartmentType = 2 }, out _queue));
        _comp = new Compositor();

        var inst = GetModuleHandleW(null);
        if (!_registered)
        {
            var wc = new WNDCLASSEX
            {
                cbSize = Marshal.SizeOf<WNDCLASSEX>(), hInstance = inst, lpszClassName = "IsleGlass",
                lpfnWndProc = GetProcAddress(GetModuleHandleW("user32.dll"), "DefWindowProcW"),
            };
            RegisterClassExW(ref wc);
            _registered = true;
        }
        _hwnd = CreateWindowExW(WS_EX_NOREDIRECTIONBITMAP | WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST,
            "IsleGlass", "", WS_POPUP, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, inst, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero) throw new InvalidOperationException("no window");
        SetLayeredWindowAttributes(_hwnd, 0, 255, 2);
        int on = 1;
        int hr = DwmSetWindowAttribute(_hwnd, DWMWA_USE_HOSTBACKDROPBRUSH, ref on, 4);
        if (hr != 0) { DestroyWindow(_hwnd); Marshal.ThrowExceptionForHR(hr); }

        _target = DesktopWindowTarget.FromAbi(CreateTarget(_comp, _hwnd));
        _root = _comp.CreateContainerVisual();
        _root.IsVisible = false;
        _target.Root = _root;
        _blur = _comp.CreateHostBackdropBrush();
    }

    /// ICompositorDesktopInterop::CreateDesktopWindowTarget, the one way to put composition visuals in an HWND.
    static IntPtr CreateTarget(Compositor c, IntPtr hwnd)
    {
        IntPtr unk = WinRT.MarshalInspectable<Compositor>.FromManaged(c);
        try
        {
            var iid = new Guid("29E691FA-4567-4DCA-B319-D0F207EB6807");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(unk, in iid, out var interop));
            try
            {
                var create = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int, IntPtr*, int>)(*(IntPtr**)interop)[3];
                IntPtr target;
                Marshal.ThrowExceptionForHR(create(interop, hwnd, 0, &target));
                return target;
            }
            finally { Marshal.Release(interop); }
        }
        finally { Marshal.Release(unk); }
    }

    /// Blur inside `outline` (in the island window's coordinates), or nowhere. `key` names the outline, so an
    /// unchanged frame costs nothing.
    public void Update(Window island, Geometry? outline, string key)
    {
        if (outline == null)
        {
            if (_key.Length > 0) { _root.IsVisible = false; _key = ""; }
            return;
        }
        // the island's window, exactly, and just under it (other topmost windows, the taskbar, come and go)
        GetWindowRect(_island, out var r);
        bool moved = r.L != _at.L || r.T != _at.T || r.R != _at.R || r.B != _at.B;
        if (moved || _key.Length == 0 || ++_restack % 30 == 0)
        {
            SetWindowPos(_hwnd, _island, r.L, r.T, r.R - r.L, r.B - r.T, SWP_NOACTIVATE | SWP_SHOWWINDOW | (moved ? 0 : SWP_NOMOVE | SWP_NOSIZE));
            _at = r;
        }
        if (key == _key && !moved) return;
        _key = key;

        var toDevice = PresentationSource.FromVisual(island)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
        int w = r.R - r.L, h = r.B - r.T;
        var bands = GlassBands.Of(Polygons(outline, toDevice), h);
        while (_bands.Count < bands.Count)
        {
            var v = _comp.CreateSpriteVisual();
            v.Brush = _blur;
            v.Clip = _comp.CreateInsetClip();
            _root.Children.InsertAtTop(v);
            _bands.Add(v);
        }
        for (int i = 0; i < _bands.Count; i++)
        {
            var v = _bands[i];
            if (i >= bands.Count) { v.IsVisible = false; continue; }
            var b = bands[i];
            // each band is the whole window clipped to its rows, so the blur under it is the window's, unbroken
            v.Size = new Vector2(w, h);
            var clip = (InsetClip)v.Clip;
            clip.LeftInset = (float)Math.Max(0, b.Left);
            clip.RightInset = (float)Math.Max(0, w - b.Right);
            clip.TopInset = b.Top;
            clip.BottomInset = h - b.Bottom;
            v.IsVisible = true;
        }
        _root.IsVisible = true;
    }

    static List<IReadOnlyList<(double X, double Y)>> Polygons(Geometry outline, Matrix toDevice)
    {
        var polys = new List<IReadOnlyList<(double X, double Y)>>();
        foreach (var fig in outline.GetFlattenedPathGeometry(0.2, ToleranceType.Absolute).Figures)
        {
            var pts = new List<(double, double)>();
            void Add(Point p) { var d = toDevice.Transform(p); pts.Add((d.X, d.Y)); }
            Add(fig.StartPoint);
            foreach (var seg in fig.Segments)
            {
                if (seg is PolyLineSegment pl) foreach (var p in pl.Points) Add(p);
                else if (seg is LineSegment l) Add(l.Point);
            }
            if (pts.Count >= 3) polys.Add(pts);
        }
        return polys;
    }

    public void Dispose()
    {
        _target.Dispose();
        DestroyWindow(_hwnd);
    }
}
