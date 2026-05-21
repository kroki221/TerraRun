
using Microsoft.EntityFrameworkCore;
using TerraRun.Api.Data;
using TerraRun.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IGeoCellService, GeoCellService>();
builder.Services.AddScoped<ITournamentService, TournamentService>();
builder.Services.AddScoped<IGarminImportService, GarminImportService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c => 
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TerraRun API V1");
    c.RoutePrefix = "swagger";
});

app.MapControllers();

app.Run();