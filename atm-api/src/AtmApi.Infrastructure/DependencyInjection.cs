using AtmApi.Application.Repositories;
using AtmApi.Application.Services;
using AtmApi.Infrastructure.Persistence;
using AtmApi.Infrastructure.Persistence.Repositories;
using AtmApi.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AtmApi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AtmDbContext>(opts =>
            opts.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        services.AddMemoryCache();

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AtmDbContext>());
        services.AddScoped<ICardRepository, CardRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ICacheService, MemoryCacheService>();

        return services;
    }
}
