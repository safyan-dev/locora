using Locora.Identity.API.Extensions;
using Locora.Identity.API.Middleware;
using Locora.Identity.Application;
using Locora.Identity.Infrastructure;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddLocoraLogging("identity");

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddLocoraJwtAuthentication(builder.Configuration);

builder.Services.AddLocoraHealthChecks(builder.Configuration);
builder.Services.AddLocoraObservability(builder.Configuration);
builder.Services.AddLocoraOpenApi();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapLocoraHealthChecks();

if (!app.Environment.IsDevelopment())
{
    // The development token endpoint must never be reachable outside local development.
    app.Logger.LogInformation("Development token issuing is disabled outside Development.");
}

app.Run();

namespace Locora.Identity.API
{
    /// <summary>Entry-point marker for integration testing.</summary>
    public sealed class IdentityApiMarker
    {
    }
}
