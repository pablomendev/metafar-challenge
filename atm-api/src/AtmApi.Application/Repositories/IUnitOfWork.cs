using System.Data;

namespace AtmApi.Application.Repositories;

public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<ITransactionScope> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken ct = default);
}
