using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace AtmApi.IntegrationTests.Features;

[Collection("Integration")]
public class LoginTests(IntegrationTestFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Login_ValidCredentials_Returns200WithToken()
    {
        var response = await fixture.Client.PostAsJsonAsync("/auth/login",
            new { cardNumber = "4111111111111111", pin = "1234" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body!["token"].Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Login_WrongPin_Returns401()
    {
        var response = await fixture.Client.PostAsJsonAsync("/auth/login",
            new { cardNumber = "4111111111111111", pin = "9999" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Login_BlockedCard_Returns403()
    {
        var response = await fixture.Client.PostAsJsonAsync("/auth/login",
            new { cardNumber = "5500005555555559", pin = "5678" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Login_UnknownCard_Returns404()
    {
        var response = await fixture.Client.PostAsJsonAsync("/auth/login",
            new { cardNumber = "0000000000000000", pin = "1234" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
