using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Queues;

public sealed class RabbitMqLogIngestionQueue : ILogIngestionQueue, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ILogger<RabbitMqLogIngestionQueue> logger;
    private readonly IConnection connection;
    private readonly IModel publishChannel;
    private readonly Channel<QueuedLogBatchDto> consumerBuffer;
    private readonly string queueName;
    private readonly ushort consumerPrefetchCount;
    private readonly object publishSync = new();

    private IModel? consumeChannel;
    private EventingBasicConsumer? consumer;
    private int consumerInitialized;
    private bool disposed;

    public RabbitMqLogIngestionQueue(
        IOptions<LogIngestionQueueOptions> options,
        IConfiguration configuration,
        ILogger<RabbitMqLogIngestionQueue> logger)
    {
        this.logger = logger;

        var settings = options.Value;
        queueName = settings.QueueName;
        consumerPrefetchCount = settings.ConsumerPrefetchCount;

        consumerBuffer = Channel.CreateBounded<QueuedLogBatchDto>(new BoundedChannelOptions(Math.Max(100, settings.Capacity))
        {
            SingleReader = false,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

        var rabbitConnectionString = configuration.GetConnectionString("RabbitMq")
            ?? throw new InvalidOperationException("Connection string 'RabbitMq' is not configured.");

        var connectionFactory = new ConnectionFactory
        {
            Uri = new Uri(rabbitConnectionString),
            DispatchConsumersAsync = false,
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true
        };

        connection = connectionFactory.CreateConnection();
        publishChannel = connection.CreateModel();

        publishChannel.QueueDeclare(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);
    }

    public ValueTask<Guid> EnqueueAsync(
        string source,
        IReadOnlyCollection<string> lines,
        LogIngestContextDto? context = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedSource = string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
        var sanitizedLines = lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Trim())
            .ToArray();

        var batchId = Guid.NewGuid();
        var payload = new RabbitMqBatchMessage(batchId, normalizedSource, sanitizedLines, context, DateTimeOffset.UtcNow);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOptions));

        lock (publishSync)
        {
            var properties = publishChannel.CreateBasicProperties();
            properties.Persistent = true;

            publishChannel.BasicPublish(
                exchange: string.Empty,
                routingKey: queueName,
                basicProperties: properties,
                body: body);
        }

        return ValueTask.FromResult(batchId);
    }

    public IAsyncEnumerable<QueuedLogBatchDto> DequeueAllAsync(CancellationToken cancellationToken = default)
    {
        EnsureConsumerInitialized();
        return consumerBuffer.Reader.ReadAllAsync(cancellationToken);
    }

    private void EnsureConsumerInitialized()
    {
        if (Interlocked.Exchange(ref consumerInitialized, 1) == 1)
        {
            return;
        }

        consumeChannel = connection.CreateModel();
        consumeChannel.QueueDeclare(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        if (consumerPrefetchCount > 0)
        {
            consumeChannel.BasicQos(0, consumerPrefetchCount, false);
        }

        consumer = new EventingBasicConsumer(consumeChannel);
        consumer.Received += OnMessageReceived;

        consumeChannel.BasicConsume(
            queue: queueName,
            autoAck: false,
            consumer: consumer);

        logger.LogInformation("RabbitMQ consumer initialized for queue {QueueName}", queueName);
    }

    private void OnMessageReceived(object? sender, BasicDeliverEventArgs eventArgs)
    {
        if (consumeChannel is null)
        {
            return;
        }

        try
        {
            var payload = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
            var message = JsonSerializer.Deserialize<RabbitMqBatchMessage>(payload, JsonOptions)
                ?? throw new InvalidOperationException("Failed to deserialize queue message");

            var batch = new QueuedLogBatchDto(
                message.BatchId,
                message.Source,
                message.Lines,
                message.Context,
                message.EnqueuedAt);

            if (!consumerBuffer.Writer.TryWrite(batch))
            {
                consumeChannel.BasicNack(eventArgs.DeliveryTag, false, true);
                return;
            }

            consumeChannel.BasicAck(eventArgs.DeliveryTag, false);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to process RabbitMQ message from {QueueName}", queueName);
            consumeChannel.BasicNack(eventArgs.DeliveryTag, false, true);
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        consumerBuffer.Writer.TryComplete();

        if (consumer is not null)
        {
            consumer.Received -= OnMessageReceived;
        }

        consumeChannel?.Dispose();
        publishChannel.Dispose();
        connection.Dispose();
    }

    private sealed record RabbitMqBatchMessage(
        Guid BatchId,
        string Source,
        IReadOnlyCollection<string> Lines,
        LogIngestContextDto? Context,
        DateTimeOffset EnqueuedAt);
}
