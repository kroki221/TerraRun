using System.Text;
using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class GpxRouteParserTests
{
    [Fact]
    public async Task ParseAsync_ShouldReadTrackPointsFromGpx()
    {
        var gpx = """
                  <?xml version="1.0" encoding="UTF-8"?>
                  <gpx version="1.1" creator="TerraRun" xmlns="http://www.topografix.com/GPX/1/1">
                    <trk>
                      <name>Morning run</name>
                      <trkseg>
                        <trkpt lat="56.800001" lon="60.600001">
                          <time>2026-05-20T10:15:00Z</time>
                        </trkpt>
                        <trkpt lat="56.800500" lon="60.600500">
                          <time>2026-05-20T10:15:10Z</time>
                        </trkpt>
                      </trkseg>
                    </trk>
                  </gpx>
                  """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(gpx));
        var parser = new GpxRouteParser();

        var points = await parser.ParseAsync(stream);

        Assert.Equal(2, points.Count);
        Assert.Equal(56.800001, points[0].Latitude, precision: 6);
        Assert.Equal(60.600001, points[0].Longitude, precision: 6);
        Assert.Equal(DateTimeKind.Utc, points[0].TimestampUtc.Kind);
        Assert.Equal(new DateTime(2026, 5, 20, 10, 15, 0, DateTimeKind.Utc), points[0].TimestampUtc);
    }

    [Fact]
    public async Task ParseAsync_ShouldIgnoreTrackPointsWithoutCoordinates()
    {
        var gpx = """
                  <gpx>
                    <trk>
                      <trkseg>
                        <trkpt lat="56.8" lon="60.6" />
                        <trkpt lat="bad" lon="60.7" />
                        <trkpt />
                      </trkseg>
                    </trk>
                  </gpx>
                  """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(gpx));
        var parser = new GpxRouteParser();

        var points = await parser.ParseAsync(stream);

        Assert.Single(points);
        Assert.Equal(56.8, points[0].Latitude, precision: 1);
        Assert.Equal(60.6, points[0].Longitude, precision: 1);
    }

    [Fact]
    public async Task ParseAsync_ShouldReadRealGarminGpxFile()
    {
        var filePath = Path.Combine(AppContext.BaseDirectory, "activity_23002107313.gpx");
        await using var stream = File.OpenRead(filePath);
        var parser = new GpxRouteParser();

        var points = await parser.ParseAsync(stream);

        Assert.Equal(3927, points.Count);
        Assert.Equal(56.852711, points[0].Latitude, precision: 6);
        Assert.Equal(60.639952, points[0].Longitude, precision: 6);
        Assert.All(points, point =>
        {
            Assert.InRange(point.Latitude, -90, 90);
            Assert.InRange(point.Longitude, -180, 180);
        });
    }
}
