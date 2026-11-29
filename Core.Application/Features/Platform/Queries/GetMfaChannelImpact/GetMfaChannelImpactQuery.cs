using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Queries.GetMfaChannelImpact;

/// <summary>Platform admin: how many users rely on a channel and how many would be stranded (no other usable channel, no unused recovery code) if it went away.</summary>
public sealed record GetMfaChannelImpactQuery(MfaChannel Channel) : IQuery<MfaChannelImpactDto>;

public sealed record MfaChannelImpactDto(string Channel, int Affected, int Stranded);
