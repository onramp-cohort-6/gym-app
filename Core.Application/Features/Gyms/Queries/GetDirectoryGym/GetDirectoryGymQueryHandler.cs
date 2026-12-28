using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetDirectoryGym;

public sealed class GetDirectoryGymQueryHandler(IGymDirectoryRepository directory)
    : IRequestHandler<GetDirectoryGymQuery, Result<DirectoryGymDto>>
{
    public async Task<Result<DirectoryGymDto>> Handle(GetDirectoryGymQuery request, CancellationToken cancellationToken)
    {
        var gym = await directory.GetAsync(request.GymId, cancellationToken);
        return gym is null
            ? Result<DirectoryGymDto>.Failure(Error.NotFound("Directory.GymNotFound", "This gym is not in the directory."))
            : Result<DirectoryGymDto>.Success(gym with
            {
                OpeningHours = GymListingMapping.Ordered(gym.OpeningHours),
                Amenities = GymListingMapping.Ordered(gym.Amenities),
            });
    }
}
