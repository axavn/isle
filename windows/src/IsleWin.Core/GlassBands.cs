namespace IsleWin.Core;

/// A horizontal band of the outline, in device pixels: rows `Top` to `Bottom`, from `Left` to `Right`.
public readonly record struct GlassBand(int Top, int Bottom, double Left, double Right);

/// Glass's blur can only be cut to rectangles (Windows draws the system blur, the host backdrop, for a whole
/// visual; a window region doesn't trim it). So the island's outline is drawn as a stack of bands: each pixel row's
/// span, with rows that span the same merged into one band. Straight walls are one band; only the curves (the
/// flares, the bottom corners, a closing taper) take a band per row.
public static class GlassBands
{
    /// The bands covering the closed `polygons` (device pixels) within `height` rows. Each row is sampled at its
    /// centre and spans from its leftmost to its rightmost crossing (the island's outline is one span per row).
    /// Rows within `tolerance` of the band above join it.
    public static List<GlassBand> Of(IReadOnlyList<IReadOnlyList<(double X, double Y)>> polygons, int height, double tolerance = 0.5)
    {
        var bands = new List<GlassBand>();
        int top = 0; double left = 0, right = 0; bool open = false;
        for (int y = 0; y < height; y++)
        {
            double cy = y + 0.5, lo = double.MaxValue, hi = double.MinValue;
            foreach (var poly in polygons)
            {
                int n = poly.Count;
                for (int i = 0; i < n; i++)
                {
                    var (ax, ay) = poly[i];
                    var (bx, by) = poly[(i + 1) % n];
                    if ((ay <= cy) == (by <= cy)) continue; // doesn't cross this row's centre
                    double x = ax + (cy - ay) / (by - ay) * (bx - ax);
                    if (x < lo) lo = x;
                    if (x > hi) hi = x;
                }
            }
            bool any = hi > lo;
            if (open && (!any || Math.Abs(lo - left) > tolerance || Math.Abs(hi - right) > tolerance))
            {
                bands.Add(new GlassBand(top, y, left, right));
                open = false;
            }
            if (any && !open) { top = y; left = lo; right = hi; open = true; }
        }
        if (open) bands.Add(new GlassBand(top, height, left, right));
        return bands;
    }
}
