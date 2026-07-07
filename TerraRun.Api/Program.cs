
using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<GarminOptions>(builder.Configuration.GetSection("Garmin"));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IGeoCellService, GeoCellService>();
builder.Services.AddScoped<IRunAntiCheatService, RunAntiCheatService>();
builder.Services.AddScoped<ITournamentService, TournamentService>();
builder.Services.AddScoped<IGarminImportService, GarminImportService>();
builder.Services.AddScoped<IGpxRouteParser, GpxRouteParser>();
builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddHttpClient<IGarminApiClient, GarminApiClient>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    const int maxAttempts = 10;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            db.Database.Migrate();
            break;
        }
        catch when (attempt < maxAttempts)
        {
            Thread.Sleep(TimeSpan.FromSeconds(3));
        }
    }
}

app.UseSwagger();
app.UseSwaggerUI(c => 
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TerraRun API V1");
    c.RoutePrefix = "swagger";
});

if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_HTTPS_PORT")))
{
    app.UseHttpsRedirection();
}

app.MapControllers();

app.Run();
