using Core.Application.Common.Cqrs;

namespace Core.Application.Features.FeatureSwitches.Commands.SetPlatformFeature;

/// <summary>Platform admin: switches one feature on or off for the whole platform.</summary>
public sealed record SetPlatformFeatureCommand(string Key, bool Enabled) : ICommand;
