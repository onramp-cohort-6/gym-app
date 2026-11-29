using Core.Application.Common.Cqrs;

namespace Core.Application.Features.FeatureSwitches.Commands.SetWorkspaceFeature;

/// <summary>Platform admin: switches one feature on or off for one organisation.</summary>
public sealed record SetWorkspaceFeatureCommand(Guid WorkspaceId, string Key, bool Enabled) : ICommand;
