using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Queries.GetSetupStatus;

/// <summary>Platform admin: has the first-run setup wizard been completed?</summary>
public sealed record GetSetupStatusQuery : IQuery<SetupStatusResponse>;

public sealed record SetupStatusResponse(bool Completed);
