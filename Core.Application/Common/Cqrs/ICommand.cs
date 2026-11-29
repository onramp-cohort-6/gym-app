using MediatR;
using Core.Application.Common;

namespace Core.Application.Common.Cqrs;

public interface ICommand : IRequest<Result>
{
}
