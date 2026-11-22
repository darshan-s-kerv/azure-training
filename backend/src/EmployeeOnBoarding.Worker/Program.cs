using EmployeeOnBoarding.Worker.Infrastructure;
using EmployeeOnBoarding.Worker.Repositories;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext(), writeToProviders: true)
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        var sqlConnectionString = context.Configuration.GetConnectionString("SqlDatabase");
        if (string.IsNullOrWhiteSpace(sqlConnectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:SqlDatabase is required. Configure it with user secrets or Function App settings.");
        }

        services.AddSingleton<ISqlConnectionFactory>(new SqlConnectionFactory(sqlConnectionString));
        services.AddScoped<INotificationRepository, NotificationRepository>();
    })
    .Build();

await host.RunAsync();
