using System.Globalization;
using System.Xml.Linq;
using TerraRun.Api.DTO;

namespace TerraRun.Api.Services;

public interface IGpxRouteParser
{
    Task<List<GarminRoutePointDto>> ParseAsync(Stream stream, CancellationToken cancellationToken = default);
}

public class GpxRouteParser : IGpxRouteParser
{
    public async Task<List<GarminRoutePointDto>> ParseAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var document = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
        var points = new List<GarminRoutePointDto>();
        var fallbackTime = DateTime.UtcNow;

        foreach (var pointElement in document.Descendants().Where(e => e.Name.LocalName == "trkpt"))
        {
            var latText = pointElement.Attribute("lat")?.Value;
            var lonText = pointElement.Attribute("lon")?.Value;

            if (!double.TryParse(latText, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) ||
                !double.TryParse(lonText, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
            {
                continue;
            }

            var timeText = pointElement.Elements().FirstOrDefault(e => e.Name.LocalName == "time")?.Value;
            var timestamp = TryParseTimestamp(timeText) ?? fallbackTime.AddSeconds(points.Count);

            points.Add(new GarminRoutePointDto
            {
                Latitude = latitude,
                Longitude = longitude,
                TimestampUtc = timestamp
            });
        }

        return points;
    }

    private static DateTime? TryParseTimestamp(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var timestamp))
        {
            return null;
        }

        return timestamp.UtcDateTime;
    }
}
