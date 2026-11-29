using MediatR;
using Core.Application.Common;

namespace Core.Application.Common.Cqrs;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>
{
}
