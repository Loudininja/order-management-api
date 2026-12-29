using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orders.Contracts;
using Orders.Infrastructure.Persistence;
using RabbitMQ.Client;

namespace Orders.Infrastructure.Messaging;

public sealed class OutboxPublisher(
    IServiceScopeFactory scopes,
    IConnectionFactory connectionFactory,
    TimeProvider clock,
    ILogger<OutboxPublisher> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan FailureDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishUntilFailureAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Outbox publishing failed. Retrying in {Delay}", FailureDelay);
                await Task.Delay(FailureDelay, stoppingToken);
            }
        }
    }

    private async Task PublishUntilFailureAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        await channel.ExchangeDeclareAsync(
            OrderEvents.Exchange,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        while (true)
        {
            if (await PublishBatchAsync(channel, cancellationToken) < BatchSize)
            {
                await Task.Delay(IdleDelay, cancellationToken);
            }
        }
    }

    private async Task<int> PublishBatchAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var messages = await context.OutboxMessages
            .FromSql(
                $"""
                SELECT * FROM outbox_messages
                WHERE published_at IS NULL
                ORDER BY sequence
                LIMIT {BatchSize}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            await channel.BasicPublishAsync(
                OrderEvents.Exchange,
                routingKey: message.Type,
                mandatory: true,
                new BasicProperties
                {
                    MessageId = message.MessageId.ToString(),
                    Type = message.Type,
                    ContentType = "application/json",
                    Persistent = true,
                },
                Encoding.UTF8.GetBytes(message.Content),
                cancellationToken);
            message.MarkAsPublished(clock.GetUtcNow());
            logger.LogInformation("Published {Type} with message id {MessageId}", message.Type, message.MessageId);
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return messages.Count;
    }
}
