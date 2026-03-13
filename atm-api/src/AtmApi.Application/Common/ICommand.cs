using AtmApi.Domain.Common;
using MediatR;

namespace AtmApi.Application.Common;
public interface ICommand<TResult> : IRequest<Result<TResult>> { }
