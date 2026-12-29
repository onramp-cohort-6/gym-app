using MediatR;
using Core.Application.Common;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Queries.GetDirectoryOptions;

public sealed class GetDirectoryOptionsQueryHandler : IRequestHandler<GetDirectoryOptionsQuery, Result<DirectoryOptionsDto>>
{
    public Task<Result<DirectoryOptionsDto>> Handle(GetDirectoryOptionsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Result<DirectoryOptionsDto>.Success(new DirectoryOptionsDto(
            DirectoryCatalog.Cities.Select(ToDto).ToList(), DirectoryCatalog.Amenities.Select(ToDto).ToList())));

    private static DirectoryOptionDto ToDto(DirectoryOption option) => new(option.Code, option.NameEn, option.NameAr);
}
