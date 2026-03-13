using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace AtmApi.IntegrationTests.Features;

[Collection("Integration")]
public class BalanceTests(IntegrationTestFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Balance_WithValidToken_Returns200()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/account/balance");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        body!.ContainsKey("balance").Should().BeTrue();
        body.ContainsKey("userName").Should().BeTrue();
        body.ContainsKey("accountNumber").Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Balance_WithoutToken_Returns401()
    {
        var response = await fixture.Client.GetAsync("/account/balance");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
