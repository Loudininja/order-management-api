using Microsoft.Extensions.DependencyInjection;
using Orders.Application.Orders;

namespace Orders.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddScoped<PlaceOrderHandler>()
            .AddScoped<PayOrderHandler>()
            .AddScoped<CancelOrderHandler>();
}
