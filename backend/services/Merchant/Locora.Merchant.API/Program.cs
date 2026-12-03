using Locora.BuildingBlocks.Messaging;
using Locora.Merchant.API.Extensions;
using Locora.Merchant.API.Middleware;
using Locora.Merchant.Application;
using Locora.Merchant.Infrastructure;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddLocoraLogging("merchants");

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

namespace Locora.Merchant.API
{
    /// <summary>Entry-point marker for integration testing.</summary>
    public sealed class MerchantApiMarker
    {
    }
}
