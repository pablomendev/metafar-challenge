using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Respawn;
using Respawn.Graph;
using System.Net.Http.Json;

namespace AtmApi.IntegrationTests;

public class IntegrationTestFixture : IAsyncLifetime
{
    public HttpClient Client { get; private set; } = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private SqlConnection _dbConnection = null!;
    private Respawner _respawner = null!;

    public async Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Integration");
                builder.ConfigureAppConfiguration((_, config) =>
                    config.AddJsonFile("appsettings.Integration.json", optional: false));
            });

        Client = _factory.CreateClient();

        var connectionString = _factory.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString("DefaultConnection")!;

        _dbConnection = new SqlConnection(connectionString);
        await _dbConnection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_dbConnection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            SchemasToInclude = ["dbo"],
            TablesToIgnore = [new Table("__EFMigrationsHistory")]
        });
    }

    public async Task ResetDatabaseAsync()
    {
        await _respawner.ResetAsync(_dbConnection);
        await SeedDataAsync();
    }

    private async Task SeedDataAsync()
    {
        await using var cmd = _dbConnection.CreateCommand();
        cmd.CommandText = """
            SET IDENTITY_INSERT [Users] ON;
            INSERT INTO [Users] ([Id], [Name]) VALUES (1, 'Pablo Mendez');
            SET IDENTITY_INSERT [Users] OFF;

            SET IDENTITY_INSERT [Accounts] ON;
            INSERT INTO [Accounts] ([Id], [AccountNumber], [Balance], [LastWithdrawalDate], [UserId])
            VALUES (1, 1000000001, 5000.00, NULL, 1),
                   (2, 1000000002, 2500.00, NULL, 1);
            SET IDENTITY_INSERT [Accounts] OFF;

            SET IDENTITY_INSERT [Cards] ON;
            INSERT INTO [Cards] ([Id], [CardNumber], [PinHash], [IsBlocked], [FailedAttempts], [AccountId])
            VALUES (1, '4111111111111111', '$2a$11$mQnI0STg7RS22e.rPGwos.bHBJjq1Sou/znR5UvvsaQcZZAfDBk.e', 0, 0, 1),
                   (2, '5500005555555559', '$2a$11$9x.B4iRV6pCeQn2TvVlJXOerXq1KphTmnKeivcgtA1cOt5WXP1Nli', 1, 4, 2);
            SET IDENTITY_INSERT [Cards] OFF;

            SET IDENTITY_INSERT [Transactions] ON;
            INSERT INTO [Transactions] ([Id], [Amount], [Type], [Timestamp], [AccountId], [CardId])
            VALUES
                (1, 50, 0, '2026-01-02T10:00:00Z', 1, 1),
                (2, 100, 0, '2026-01-03T10:00:00Z', 1, 1),
                (3, 150, 0, '2026-01-04T10:00:00Z', 1, 1),
                (4, 200, 0, '2026-01-05T10:00:00Z', 1, 1),
                (5, 250, 0, '2026-01-06T10:00:00Z', 1, 1),
                (6, 300, 0, '2026-01-07T10:00:00Z', 1, 1),
                (7, 350, 0, '2026-01-08T10:00:00Z', 1, 1),
                (8, 400, 0, '2026-01-09T10:00:00Z', 1, 1),
                (9, 450, 0, '2026-01-10T10:00:00Z', 1, 1),
                (10, 500, 0, '2026-01-11T10:00:00Z', 1, 1),
                (11, 550, 0, '2026-01-12T10:00:00Z', 1, 1),
                (12, 600, 0, '2026-01-13T10:00:00Z', 1, 1),
                (13, 650, 0, '2026-01-14T10:00:00Z', 1, 1),
                (14, 700, 0, '2026-01-15T10:00:00Z', 1, 1),
                (15, 750, 0, '2026-01-16T10:00:00Z', 1, 1),
                (16, 50, 0, '2026-01-02T10:00:00Z', 2, 2),
                (17, 100, 0, '2026-01-03T10:00:00Z', 2, 2),
                (18, 150, 0, '2026-01-04T10:00:00Z', 2, 2),
                (19, 200, 0, '2026-01-05T10:00:00Z', 2, 2),
                (20, 250, 0, '2026-01-06T10:00:00Z', 2, 2),
                (21, 300, 0, '2026-01-07T10:00:00Z', 2, 2),
                (22, 350, 0, '2026-01-08T10:00:00Z', 2, 2),
                (23, 400, 0, '2026-01-09T10:00:00Z', 2, 2),
                (24, 450, 0, '2026-01-10T10:00:00Z', 2, 2),
                (25, 500, 0, '2026-01-11T10:00:00Z', 2, 2),
                (26, 550, 0, '2026-01-12T10:00:00Z', 2, 2),
                (27, 600, 0, '2026-01-13T10:00:00Z', 2, 2),
                (28, 650, 0, '2026-01-14T10:00:00Z', 2, 2),
                (29, 700, 0, '2026-01-15T10:00:00Z', 2, 2),
                (30, 750, 0, '2026-01-16T10:00:00Z', 2, 2);
            SET IDENTITY_INSERT [Transactions] OFF;
            """;
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbConnection.DisposeAsync();
        await _factory.DisposeAsync();
    }

    public async Task<string> GetTokenAsync(string cardNumber = "4111111111111111", string pin = "1234")
    {
        var response = await Client.PostAsJsonAsync("/auth/login", new { cardNumber, pin });
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>();
        return body!.Token;
    }

    public HttpClient CreateAuthenticatedClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public record TokenResponse(string Token);
