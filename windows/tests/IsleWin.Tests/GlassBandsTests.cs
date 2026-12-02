using IsleWin.Core;
using Xunit;

namespace IsleWin.Tests;

/// Glass's blur is cut to the outline with bands: straight walls are one band, curves a band per row.
public class GlassBandsTests
{
    static IReadOnlyList<IReadOnlyList<(double X, double Y)>> One(params (double X, double Y)[] pts) => new[] { pts };

    [Fact]
    public void ARectangle_IsOneBand()
    {
        var bands = GlassBands.Of(One((10, 5), (110, 5), (110, 45), (10, 45)), 60);
        Assert.Equal(new[] { new GlassBand(5, 45, 10, 110) }, bands);
    }

    [Fact]
    public void NothingOutsideTheShape()
    {
        Assert.Empty(GlassBands.Of(One((10, 70), (110, 70), (110, 90), (10, 90)), 60));
        Assert.Empty(GlassBands.Of(Array.Empty<IReadOnlyList<(double, double)>>(), 60));
    }

    [Fact]
    public void ASlantedWall_TakesABandPerRow_AndStaysInside()
    {
        // walls closing in by a pixel a row, like a closing island's taper
        var bands = GlassBands.Of(One((0, 0), (100, 0), (60, 40), (40, 40)), 40);
        Assert.Equal(40, bands.Count);
        Assert.Equal(0.5, bands[0].Left, 6);
        Assert.Equal(99.5, bands[0].Right, 6);
        Assert.Equal(39.5, bands[^1].Left, 6);
        Assert.All(bands, b => Assert.Equal(1, b.Bottom - b.Top));
    }

    [Fact]
    public void SeveralFigures_SpanFromTheLeftmostToTheRightmost()
    {
        // a body and a flare beside it on the top rows, as the top-of-screen outline's flares are
        var polys = new IReadOnlyList<(double X, double Y)>[]
        {
            new[] { (20.0, 0.0), (80.0, 0.0), (80.0, 30.0), (20.0, 30.0) },
            new[] { (10.0, 0.0), (20.0, 0.0), (20.0, 4.0), (10.0, 4.0) },
        };
        var bands = GlassBands.Of(polys, 30);
        Assert.Equal(new[] { new GlassBand(0, 4, 10, 80), new GlassBand(4, 30, 20, 80) }, bands);
    }

    [Fact]
    public void RowsWithinTolerance_Merge()
    {
        // a wall that drifts by 0.2 px over its height stays one band
        var bands = GlassBands.Of(One((0, 0), (100, 0), (100.2, 20), (0, 20)), 20);
        Assert.Single(bands);
    }
}
