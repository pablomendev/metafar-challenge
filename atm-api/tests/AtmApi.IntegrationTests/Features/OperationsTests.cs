using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace AtmApi.IntegrationTests.Features;

[Collection("Integration")]
public class OperationsTests(IntegrationTestFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Operations_FirstPage_Returns10Items()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/account/operations?page=1&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<OperationsBody>();
        body!.Data.Should().HaveCount(10);
        body.TotalCount.Should().Be(15);
        body.HasNext.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Operations_SecondPage_ReturnsRemainingItems()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/account/operations?page=2&pageSize=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<OperationsBody>();
        body!.Data.Should().HaveCount(5);
        body.HasNext.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Operations_WithoutToken_Returns401()
    {
        var response = await fixture.Client.GetAsync("/account/operations");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Operations_PageZero_Returns400()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/account/operations?page=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Operations_PageSizeZero_Returns400()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/account/operations?pageSize=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

public record OperationItemBody(decimal Amount, string Type, DateTime Timestamp);
public record OperationsBody(
    List<OperationItemBody> Data,
    int Page,
    int PageSize,
    int TotalCount,
    bool HasNext);
