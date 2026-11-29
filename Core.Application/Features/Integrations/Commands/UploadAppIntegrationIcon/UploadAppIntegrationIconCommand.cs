using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;

public sealed record UploadAppIntegrationIconCommand(
    Guid Id,
    Stream FileStream,
    string ContentType,
    long FileLength) : ICommand<string>;
