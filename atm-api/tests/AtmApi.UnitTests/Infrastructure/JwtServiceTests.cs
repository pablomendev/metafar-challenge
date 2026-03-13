using AtmApi.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace AtmApi.UnitTests.Infrastructure;

[Trait("Category", "Unit")]
public class JwtServiceTests
{
    private readonly JwtService _sut;

    public JwtServiceTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "supersecret-key-at-least-32-chars-long!",
                ["Jwt:Issuer"] = "AtmApi",
                ["Jwt:Audience"] = "AtmApiUsers",
                ["Jwt:ExpirationMinutes"] = "60"
            })
            .Build();
        _sut = new JwtService(config);
    }

    [Fact]
    public void GenerateToken_ReturnsNonEmptyString()
    {
        var token = _sut.GenerateToken("4111111111111111");
        token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void GenerateToken_ProducesValidJwtFormat()
    {
        var token = _sut.GenerateToken("4111111111111111");
        token.Split('.').Should().HaveCount(3);
    }
}
