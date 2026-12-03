using System.Globalization;
using Locora.ApiGateway.Extensions;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "locora-gateway")
    .Enrich.WithProperty("Application", "Locora")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}",
        formatProvider: CultureInfo.InvariantCulture));

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddGatewayCors(builder.Configuration);
builder.Services.AddGatewayRateLimiting();
builder.Services.AddGatewayObservability(builder.Configuration);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseCors(CorsExtensions.PolicyName);
app.UseRateLimiter();

app.MapHealthChecks("/health");
app.MapReverseProxy();
app.MapFallback(() => Results.Problem(
    statusCode: StatusCodes.Status404NotFound,
    title: "route_not_found",
    detail: "No gateway route matches the requested path."));

app.Run();
