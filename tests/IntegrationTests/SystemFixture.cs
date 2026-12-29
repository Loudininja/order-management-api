using IntegrationTests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Orders.Api;
using RabbitMQ.Client;
using Shipping.Service;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

[assembly: AssemblyFixture(typeof(SystemFixture))]

namespace IntegrationTests;

public sealed class SystemFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-alpine").Build();
    private WebApplicationFactory<PlaceOrderRequest>? _ordersApi;
    private WebApplicationFactory<Shipment>? _shippingService;

    public HttpClient Orders { get; private set; } = null!;

    public HttpClient Shipping { get; private set; } = null!;

    public string OrdersDatabase => Database("orders");

    public string ShippingDatabase => Database("shipping");

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
        _ordersApi = Start<PlaceOrderRequest>(OrdersDatabase);
        _shippingService = Start<Shipment>(ShippingDatabase);
        Orders = _ordersApi.CreateClient();
        Shipping = _shippingService.CreateClient();
    }

    public Task<IConnection> ConnectToRabbitMqAsync(CancellationToken cancellationToken) =>
        new ConnectionFactory { Uri = new Uri(_rabbitMq.GetConnectionString()) }
            .CreateConnectionAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_ordersApi is not null)
        {
            await _ordersApi.DisposeAsync();
        }

        if (_shippingService is not null)
        {
            await _shippingService.DisposeAsync();
        }

        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    private string Database(string name) =>
        new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString()) { Database = name }.ConnectionString;

    private WebApplicationFactory<T> Start<T>(string database)
        where T : class =>
        new WebApplicationFactory<T>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Database", database)
            .UseSetting("ConnectionStrings:RabbitMq", _rabbitMq.GetConnectionString())
            .UseSetting("MigrateOnStartup", "true"));
}
