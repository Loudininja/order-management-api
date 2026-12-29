using System.Net;
using System.Net.Http.Json;
using Orders.Api;
using Orders.Domain;

namespace IntegrationTests;

public sealed class OrderApiTests(SystemFixture system)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_placed_order_can_be_read_back()
    {
        var customerId = Guid.NewGuid();

        var id = await system.Orders.PlaceOrderAsync(customerId);

        var order = await system.Orders.GetOrderAsync(id);
        Assert.NotNull(order);
        Assert.Equal(customerId, order.CustomerId);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(214.30m, order.Total);
        Assert.Equal([179.80m, 34.50m], order.Items.Select(item => item.Total));
    }

    [Theory]
    [InlineData("""{"customerId":"0197a000-0000-7000-8000-0000000000ff","items":[]}""")]
    [InlineData("""{"customerId":"0197a000-0000-7000-8000-0000000000ff"}""")]
    [InlineData("""{"customerId":"0197a000-0000-7000-8000-0000000000ff","items":[{"productId":"0197a000-0000-7000-8000-0000000000aa","quantity":1}]}""")]
    [InlineData("""{"customerId":"0197a000-0000-7000-8000-0000000000ff","items":[{"productId":"0197a000-0000-7000-8000-000000000001","quantity":0}]}""")]
    [InlineData("not json")]
    public async Task An_invalid_order_is_rejected(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        var response = await system.Orders.PostAsync("/orders", content, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_unknown_order_is_not_found()
    {
        var response = await system.Orders.GetAsync($"/orders/{Guid.NewGuid()}", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await system.Orders.PayAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task An_order_is_paid_only_once_even_with_parallel_requests()
    {
        var id = await system.Orders.PlaceOrderAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => system.Orders.PayAsync(id)));

        Assert.Single(results, HttpStatusCode.NoContent);
        Assert.Equal(7, results.Count(status => status == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Orders_are_filtered_and_paged_from_newest_to_oldest()
    {
        var customerId = Guid.NewGuid();
        var first = await system.Orders.PlaceOrderAsync(customerId);
        await Task.Delay(5, Token);
        var second = await system.Orders.PlaceOrderAsync(customerId);
        await Task.Delay(5, Token);
        var third = await system.Orders.PlaceOrderAsync(customerId);
        await system.Orders.CancelAsync(second);

        var page = await system.Orders.ListOrdersAsync($"customerId={customerId}&pageSize=2");
        var cancelled = await system.Orders.ListOrdersAsync($"customerId={customerId}&status=Cancelled");

        Assert.Equal(3, page!.TotalItems);
        Assert.Equal([third, second], page.Items.Select(order => order.Id));
        Assert.Equal(second, Assert.Single(cancelled!.Items).Id);
        Assert.DoesNotContain(page.Items, order => order.Id == first);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("status=Unknown")]
    public async Task Invalid_filters_are_rejected(string query)
    {
        var response = await system.Orders.GetAsync($"/orders?{query}", Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/products")]
    [InlineData("/openapi/v1.json")]
    public async Task Support_endpoints_answer(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await system.Orders.GetAsync(path, Token)).StatusCode);
}
