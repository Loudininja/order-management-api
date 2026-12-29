using Orders.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Shipping.Service;

public sealed class OrderEventsConsumer(
    IServiceScopeFactory scopes,
    IConnectionFactory connectionFactory,
    ILogger<OrderEventsConsumer> logger) : BackgroundService
{
    public const string Queue = "shipping.orders";
    public const string DeadLetterQueue = "shipping.orders.dead";
    private const int DeliveryLimit = 5;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeUntilClosedAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "The consumer stopped. Reconnecting in {Delay}", RetryDelay);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private static async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            OrderEvents.Exchange,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);
        await DeclareQueueAsync(channel, DeadLetterQueue, [], cancellationToken);
        await DeclareQueueAsync(
            channel,
            Queue,
            new Dictionary<string, object?>
            {
                ["x-delivery-limit"] = DeliveryLimit,
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = DeadLetterQueue,
            },
            cancellationToken);
        foreach (var type in new[] { OrderEvents.Paid, OrderEvents.Cancelled })
        {
            await channel.QueueBindAsync(Queue, OrderEvents.Exchange, type, cancellationToken: cancellationToken);
        }
    }

    private static Task DeclareQueueAsync(
        IChannel channel,
        string name,
        Dictionary<string, object?> arguments,
        CancellationToken cancellationToken) =>
        channel.QueueDeclareAsync(
            name,
            durable: true,
            exclusive: false,
            autoDelete: false,
            new Dictionary<string, object?>(arguments) { ["x-queue-type"] = "quorum" },
            cancellationToken: cancellationToken);

    private async Task ConsumeUntilClosedAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await DeclareTopologyAsync(channel, cancellationToken);
        await channel.BasicQosAsync(0, prefetchCount: 1, global: false, cancellationToken);

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.ChannelShutdownAsync += (_, shutdown) =>
        {
            closed.TrySetException(new InvalidOperationException($"Channel closed: {shutdown.ReplyText}"));
            return Task.CompletedTask;
        };
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => ProcessAsync(channel, delivery, cancellationToken);
        await channel.BasicConsumeAsync(Queue, autoAck: false, consumer, cancellationToken);
        await closed.Task.WaitAsync(cancellationToken);
    }

    private async Task ProcessAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Guid.TryParse(delivery.BasicProperties.MessageId, out var messageId))
            {
                throw new InvalidMessageException("The message has no valid id.");
            }

            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<OrderEventHandler>()
                .HandleAsync(messageId, delivery.RoutingKey, delivery.Body, cancellationToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
        }
        catch (InvalidMessageException exception)
        {
            logger.LogError(exception, "Invalid message sent to {Queue}", DeadLetterQueue);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Message failed. It returns to the queue in {Delay}", RetryDelay);
            await Task.Delay(RetryDelay, cancellationToken);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken);
        }
    }
}
