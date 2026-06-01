using TerraRun.Api.DTO;
using TerraRun.Api.Services;

namespace TerraRun.Api.UnitTests;

internal sealed class FakeGeoCellService : IGeoCellService
{
    public string GetCellIndex(double latitude, double longitude, int resolution = 10)
    {
        return $"cell-{Math.Round(latitude, 3)}-{Math.Round(longitude, 3)}-{resolution}";
    }

    public List<BoundaryPointDto> GetBoundary(string h3Index)
    {
        return
        [
            new BoundaryPointDto { Lat = 56.0, Lon = 60.0 },
            new BoundaryPointDto { Lat = 56.1, Lon = 60.1 },
            new BoundaryPointDto { Lat = 56.2, Lon = 60.0 }
        ];
    }
}
