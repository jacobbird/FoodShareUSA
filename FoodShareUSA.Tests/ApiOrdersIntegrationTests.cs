using System.Net;
using System.Net.Http.Json;
using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FoodShareUSA.Tests;

public sealed class ApiOrdersIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public ApiOrdersIntegrationTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task PostOrders_ReturnsCreatedLocationAndPersistedOrder()
    {
        var userId = Guid.NewGuid();
        var request = new CreateOrderRequest(
            userId,
            [
                new CreateOrderItemRequest(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Community Kitchen",
                    "Family Meal",
                    12.50m,
                    2),
                new CreateOrderItemRequest(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Community Kitchen",
                    "Fruit Box",
                    4m,
                    1)
            ]);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Matches(@"^/api/orders/[0-9a-fA-F-]+$", response.Headers.Location!.OriginalString);

        var created = await response.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(created);
        Assert.Equal(userId, created.UserId);
        Assert.Equal(2, created.Items.Count);
        Assert.Equal(29m, created.TotalPrice);
        Assert.Equal(PaymentStatuses.Pending, created.PaymentStatus);

        using var getResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var persisted = await getResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(persisted);
        Assert.Equal(created.Id, persisted.Id);
        Assert.Equal(created.TotalPrice, persisted.TotalPrice);
    }

    [Fact]
    public async Task PostOrders_WithInvalidItem_ReturnsBadRequest()
    {
        var request = new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Community Kitchen",
                "Invalid Meal",
                5m,
                0)]);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_WithCustomerIdAndMinimalItems_ReturnsCreatedOrder()
    {
        var customerId = 1234;
        var menuItemId = Guid.NewGuid();
        var request = new
        {
            CustomerId = customerId,
            Items = new[]
            {
                new
                {
                    MenuItemId = menuItemId,
                    Name = "Produce Box",
                    Quantity = 2,
                    UnitPrice = 8.75m
                }
            }
        };

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Order>();

        Assert.NotNull(created);
        Assert.Equal(customerId, created.CustomerId);
        Assert.Single(created.Items);
        Assert.Equal(menuItemId, created.Items[0].MenuItemId);
        Assert.Equal("Produce Box", created.Items[0].Name);
        Assert.Equal(2, created.Items[0].Quantity);
        Assert.Equal(17.50m, created.TotalPrice);
    }
}
