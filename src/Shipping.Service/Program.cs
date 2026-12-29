using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using Shipping.Service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ShippingDbContext>(options => options
    .UseNpgsql(Required("Database"))
    .UseSnakeCaseNamingConvention());
builder.Services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory
{
    Uri = new Uri(Required("RabbitMq")),
    ClientProvidedName = "shipping-service",
    AutomaticRecoveryEnabled = false,
});
builder.Services
    .AddSingleton(TimeProvider.System)
    .AddScoped<OrderEventHandler>()
    .AddHostedService<OrderEventsConsumer>()
    .AddProblemDetails()
    .ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHealthChecks().AddDbContextCheck<ShippingDbContext>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapHealthChecks("/health");
app.MapGet("/shipments/{orderId:guid}", async (
    Guid orderId,
    ShippingDbContext context,
    CancellationToken cancellationToken) =>
    await context.Shipments.AsNoTracking().SingleOrDefaultAsync(
        shipment => shipment.OrderId == orderId,
        cancellationToken) is { } shipment
        ? Results.Ok(shipment)
        : Results.NotFound());

if (app.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ShippingDbContext>().Database.MigrateAsync();
}

await app.RunAsync();

string Required(string name) =>
    builder.Configuration.GetConnectionString(name)
    ?? throw new InvalidOperationException($"Connection string '{name}' is missing.");
