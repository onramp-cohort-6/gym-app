using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Queries.DescribeCron;

public sealed record DescribeCronQuery(string CronExpression, string TimeZoneId) : IQuery<DescribeCronResponse>;
