using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Media.Commands.RunMediaProcessing;

/// <summary>Body of the tracked <c>MediaProcessing</c> job (every minute): processes due images and videos and fails abandoned uploads. Returns how many were due.</summary>
public sealed record RunMediaProcessingCommand : ICommand<int>;
