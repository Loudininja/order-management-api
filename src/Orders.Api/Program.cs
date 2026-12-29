using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Orders.Api;
using Orders.Application;
using Orders.Infrastructure;
using Orders.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddProblemDetails()
    .AddExceptionHandler<ExceptionHandler>()
    .AddValidation()
    .AddOpenApi()
    .ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHealthChecks().AddDbContextCheck<OrdersDbContext>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.MapScalarApiReference("/docs");
app.MapHealthChecks("/health");
app.MapProductEndpoints();
app.MapOrderEndpoints();

if (app.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Database.MigrateAsync();
}

await app.RunAsync();
