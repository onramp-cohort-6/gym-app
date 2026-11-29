using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;

namespace Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;

public sealed class UploadAppIntegrationIconCommandValidator : AbstractValidator<UploadAppIntegrationIconCommand>
{
    public UploadAppIntegrationIconCommandValidator(IOptions<ImageProcessingOptions> options)
    {
        var policy = options.Value;

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id is required.");

        RuleFor(x => x.FileLength)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(policy.MaxFileSizeBytes)
            .WithMessage($"File must not exceed {policy.MaxFileSizeBytes / 1_048_576} MB.");

        RuleFor(x => x.ContentType)
            .NotEmpty().WithMessage("Content type is required.")
            .Must(ct => policy.AllowedMimeTypes.Contains(ct))
            .WithMessage($"Allowed types: {string.Join(", ", policy.AllowedMimeTypes)}.");
    }
}
