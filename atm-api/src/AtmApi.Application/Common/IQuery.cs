using AtmApi.Domain.Common;
using MediatR;

namespace AtmApi.Application.Common;
public interface IQuery<TResult> : IRequest<Result<TResult>> { }
