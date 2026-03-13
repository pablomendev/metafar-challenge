using System.Data;
using AtmApi.Application.Repositories;
using AtmApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AtmApi.Infrastructure.Persistence;

public class AtmDbContext(DbContextOptions<AtmDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    public async Task<ITransactionScope> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken ct)
    {
        var tx = await Database.BeginTransactionAsync(isolationLevel, ct);
        return new EfTransactionScope(tx);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AtmDbContext).Assembly);

    private sealed class EfTransactionScope(IDbContextTransaction inner) : ITransactionScope
    {
        public Task CommitAsync(CancellationToken ct) => inner.CommitAsync(ct);
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
