using TerraRun.Api.Services;
using Xunit;

namespace TerraRun.Api.UnitTests;

public class GeoCellServiceTests
{
    [Fact]
    public void GetCellIndex_ShouldReturnStableIndex_ForSameCoordinates()
    {
        var service = new GeoCellService();

        var first = service.GetCellIndex(56.8389, 60.6057, resolution: 10);
        var second = service.GetCellIndex(56.8389, 60.6057, resolution: 10);

        Assert.False(string.IsNullOrWhiteSpace(first));
        Assert.Equal(first, second);
    }

    [Fact]
    public void GetBoundary_ShouldReturnPolygonVertices_ForValidIndex()
    {
        var service = new GeoCellService();
        var index = service.GetCellIndex(56.8389, 60.6057, resolution: 10);

        var boundary = service.GetBoundary(index);

        Assert.NotEmpty(boundary);
        Assert.All(boundary, point =>
        {
            Assert.InRange(point.Lat, -90, 90);
            Assert.InRange(point.Lon, -180, 180);
        });
    }
}
