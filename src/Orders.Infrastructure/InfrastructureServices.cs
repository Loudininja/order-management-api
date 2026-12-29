using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orders.Application;
using Orders.Infrastructure.Messaging;
using Orders.Infrastructure.Persistence;
using RabbitMQ.Client;

namespace Orders.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<OrdersDbContext>(options => options
            .UseNpgsql(Required(configuration, "Database"))
            .UseSnakeCaseNamingConvention());
        services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory
        {
            Uri = new Uri(Required(configuration, "RabbitMq")),
            ClientProvidedName = "orders-api",
            AutomaticRecoveryEnabled = false,
        });
        return services
            .AddScoped<IOrderRepository, OrderRepository>()
            .AddScoped<IProductRepository, ProductRepository>()
            .AddScoped<IOrderQueries, OrderQueries>()
            .AddScoped<IProductQueries, ProductQueries>()
            .AddHostedService<OutboxPublisher>();
    }

    private static string Required(IConfiguration configuration, string name) =>
        configuration.GetConnectionString(name)
        ?? throw new InvalidOperationException($"Connection string '{name}' is missing.");
}
