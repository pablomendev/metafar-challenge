using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace AtmApi.IntegrationTests.Features;

[Collection("Integration")]
public class WithdrawTests(IntegrationTestFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Withdraw_ValidAmount_Returns200WithSummary()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.PostAsJsonAsync("/account/withdraw", new { amount = 100m });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        body!.ContainsKey("newBalance").Should().BeTrue();
        body.ContainsKey("amount").Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Withdraw_InsufficientFunds_Returns400()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.PostAsJsonAsync("/account/withdraw", new { amount = 999999m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body!["errorCode"].Should().Be("Atm.InsufficientFunds");
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Withdraw_ZeroAmount_Returns400()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.PostAsJsonAsync("/account/withdraw", new { amount = 0m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Withdraw_WithoutToken_Returns401()
    {
        var response = await fixture.Client.PostAsJsonAsync("/account/withdraw", new { amount = 100m });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Withdraw_NegativeAmount_Returns400()
    {
        var token = await fixture.GetTokenAsync();
        var client = fixture.CreateAuthenticatedClient(token);

        var response = await client.PostAsJsonAsync("/account/withdraw", new { amount = -100m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait("Category", "Integration.Api")]
    public async Task Withdraw_ConcurrentRequests_MaintainsDataIntegrity()
    {
        var token = await fixture.GetTokenAsync();
        var authClient = fixture.CreateAuthenticatedClient(token);
        var amount = 100m;

        // Get initial balance
        var balanceBefore = await authClient.GetFromJsonAsync<BalanceSnapshot>("/account/balance");

        // Fire multiple concurrent withdrawal requests
        var tasks = Enumerable.Range(0, 5)
            .Select(_ => fixture.CreateAuthenticatedClient(token)
                .PostAsJsonAsync("/account/withdraw", new { amount }))
            .ToArray();
        var responses = await Task.WhenAll(tasks);

        var codes = responses.Select(r => r.StatusCode).ToArray();
        var successCount = codes.Count(c => c == HttpStatusCode.OK);
        var conflictCount = codes.Count(c => c == HttpStatusCode.Conflict);

        // At least one must succeed
        successCount.Should().BeGreaterThanOrEqualTo(1);

        // Every response must be either 200 (success) or 409 (concurrency conflict)
        codes.Should().OnlyContain(c => c == HttpStatusCode.OK || c == HttpStatusCode.Conflict);

        // The final balance must reflect exactly the number of successful withdrawals
        var balanceAfter = await authClient.GetFromJsonAsync<BalanceSnapshot>("/account/balance");
        balanceAfter!.Balance.Should().Be(balanceBefore!.Balance - (successCount * amount));
    }

    private record BalanceSnapshot(string UserName, long AccountNumber, decimal Balance, DateTime? LastWithdrawalDate);
}
