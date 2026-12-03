using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Queries.GetJob;

public sealed record GetJobQuery(string Key, DateTimeOffset? From = null, DateTimeOffset? To = null) : IQuery<JobDetailResponse>;
