using System.Globalization;
using Serilog;

namespace Locora.Merchant.API.Extensions;

internal static class SerilogExtensions
{
    internal static void AddLocoraLogging(this WebApplicationBuilder builder, string serviceName) => builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
                                                                                                              .ReadFrom.Configuration(context.Configuration)
                                                                                                              .Enrich.FromLogContext()
                                                                                                              .Enrich.WithProperty("Service", serviceName)
                                                                                                              .Enrich.WithProperty("Application", "Locora")
                                                                                                              .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}",
        formatProvider: CultureInfo.InvariantCulture));
}
