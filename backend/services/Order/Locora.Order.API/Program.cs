using Locora.BuildingBlocks.Messaging;
using Locora.Order.API.Extensions;
using Locora.Order.API.Middleware;
using Locora.Order.Application;
using Locora.Order.Infrastructure;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddLocoraLogging("orders");

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddLocoraSecurity(builder.Configuration);
builder.Services.AddMessagingPublishing(builder.Configuration);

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

app.Run();

namespace Locora.Order.API
{
    /// <summary>Entry-point marker for integration testing.</summary>
    public sealed class OrderApiMarker
    {
    }
}
