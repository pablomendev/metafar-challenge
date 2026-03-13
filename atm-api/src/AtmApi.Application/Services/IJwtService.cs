namespace AtmApi.Application.Services;

public interface IJwtService
{
    string GenerateToken(string cardNumber);
}
