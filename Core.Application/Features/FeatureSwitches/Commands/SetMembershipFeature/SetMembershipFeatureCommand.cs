using Core.Application.Common.Cqrs;

namespace Core.Application.Features.FeatureSwitches.Commands.SetMembershipFeature;

/// <summary>
/// Organisation admin (or platform admin): switches one feature on or off for one member of the
/// organisation. Refused (409 <c>Feature.NotAvailable</c>) while the platform or the organisation
/// has the feature off.
/// </summary>
public sealed record SetMembershipFeatureCommand(Guid WorkspaceId, Guid UserId, string Key, bool Enabled) : ICommand;
