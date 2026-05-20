// ====================================================
// ABSTRACT FACTORY — Cloud provider abstraction
// Create storage, queue, and cache objects for a
// specific cloud provider as a consistent family
// ====================================================
public interface ICloudFactory
{
    IBlobStorage  CreateStorage();
    IMessageQueue CreateQueue(string queueName);
    IDistributedCache CreateCache();
}

// Azure family
public sealed class AzureCloudFactory : ICloudFactory
{
    private readonly AzureConfig _config;
    public AzureCloudFactory(AzureConfig config) => _config = config;

    public IBlobStorage      CreateStorage()                 => new AzureBlobStorage(_config.StorageConnection);
    public IMessageQueue     CreateQueue(string queueName)   => new AzureServiceBusQueue(_config.ServiceBusConnection, queueName);
    public IDistributedCache CreateCache()                   => new AzureRedisCacheAdapter(_config.RedisConnection);
}

// AWS family
public sealed class AwsCloudFactory : ICloudFactory
{
    private readonly AwsConfig _config;
    public AwsCloudFactory(AwsConfig config) => _config = config;

    public IBlobStorage      CreateStorage()                 => new S3BlobStorage(_config.S3Region, _config.BucketName);
    public IMessageQueue     CreateQueue(string queueName)   => new SqsMessageQueue(_config.SqsRegion, queueName);
    public IDistributedCache CreateCache()                   => new ElastiCacheAdapter(_config.ElastiCacheEndpoint);
}

// ====================================================
// CONSUMER — works with the factory, not concrete types
// ====================================================
public sealed class OrderProcessingService
{
    private readonly IBlobStorage     _storage;
    private readonly IMessageQueue    _queue;
    private readonly IDistributedCache _cache;

    public OrderProcessingService(ICloudFactory factory)
    {
        _storage = factory.CreateStorage();
        _queue   = factory.CreateQueue("orders");
        _cache   = factory.CreateCache();
    }

    // Works identically on Azure or AWS — no if/else anywhere
    public async Task ProcessOrderAsync(Order order)
    {
        await _cache.SetAsync($"order:{order.Id}", order);
        await _queue.PublishAsync(new OrderCreatedMessage(order.Id));
        await _storage.UploadAsync($"orders/{order.Id}.json", order);
    }
}

// ====================================================
// REGISTRATION — swap entire cloud provider in config
// ====================================================
var cloudProvider = builder.Configuration["CloudProvider"];
if (cloudProvider == "Azure")
    builder.Services.AddSingleton<ICloudFactory, AzureCloudFactory>();
else
    builder.Services.AddSingleton<ICloudFactory, AwsCloudFactory>();