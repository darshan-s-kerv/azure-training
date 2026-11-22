using System.Text.Json;
using Azure.Messaging.ServiceBus;
using EmployeeOnBoarding.Contracts;
using EmployeeOnBoarding.Worker.Repositories;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EmployeeOnBoarding.Worker.Services;

public sealed class EmployeeEventsWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<EmployeeEventsWorker> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function(nameof(EmployeeEventsWorker))]
    public async Task ProcessMessageAsync(
        [ServiceBusTrigger("%ServiceBus:QueueName%", Connection = "ServiceBus:ConnectionString")]
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken)
    {
        var employeeChangedEvent = JsonSerializer.Deserialize<EmployeeChangedEvent>(
            message.Body,
            JsonOptions);

        if (employeeChangedEvent is null)
        {
            throw new InvalidOperationException(
                $"Service Bus message {message.MessageId} could not be deserialized.");
        }

        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

        var created = await repository.CreateIfNotExistsAsync(
            employeeChangedEvent,
            cancellationToken);

        if (created)
        {
            logger.LogInformation(
                "Processed {EventType} event {EventId} and created notification for employee {EmployeeId}",
                employeeChangedEvent.EventType,
                employeeChangedEvent.EventId,
                employeeChangedEvent.EmployeeId);
        }
        else
        {
            logger.LogWarning(
                "Skipped duplicate event {EventId}; notification already exists",
                employeeChangedEvent.EventId);
        }
    }
}
