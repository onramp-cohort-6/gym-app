using MediatR;
using Core.Application.Common;

namespace Core.Application.Common.Cqrs;

public interface ICommand<TResponse> : IRequest<Result<TResponse>>
{
}
