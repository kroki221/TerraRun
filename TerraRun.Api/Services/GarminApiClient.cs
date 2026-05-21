using TerraRun.Api.Data;
using TerraRun.Api.DTO;

namespace TerraRun.Api.Services;

public interface IGarminApiClient{ Task<List<GarminRoutePointDto>> DownloadActivityRouteAsync(int  userId, string activityId); }

public class GarminApiClient : IGarminApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ApplicationDbContext _context;

    public GarminApiClient(HttpClient httpClient, ApplicationDbContext context)
    {
        _httpClient = httpClient;
        _context = context;
    }
    
    public async Task<List<GarminRoutePointDto>> DownloadActivityRouteAsync(int userId, string activityId)
    {
        throw new NotImplementedException();
    }
}