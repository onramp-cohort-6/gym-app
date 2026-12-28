using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Domain.Media;

namespace Core.Application.Features.Media.Commands.CreateMediaUpload;

public sealed class CreateMediaUploadCommandValidator : AbstractValidator<CreateMediaUploadCommand>
{
    public CreateMediaUploadCommandValidator(IOptions<MediaOptions> options)
    {
        var media = options.Value;
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.SizeBytes).GreaterThan(0);
        When(x => x.Kind == MediaKind.Image, () =>
        {
            RuleFor(x => x.MimeType).NotEmpty().Must(t => media.AllowedImageTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage("The file type is not allowed. Use JPEG, PNG or WebP.");
            RuleFor(x => x.SizeBytes).LessThanOrEqualTo(media.MaxImageBytes).WithMessage($"The image must be at most {media.MaxImageBytes} bytes.");
            RuleFor(x => x.Width).InclusiveBetween(1, media.MaxImageWidth);
            RuleFor(x => x.Height).InclusiveBetween(1, media.MaxImageHeight);
        });
        When(x => x.Kind == MediaKind.Video, () =>
        {
            RuleFor(x => x.MimeType).NotEmpty().Must(t => media.AllowedVideoTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage("The file type is not allowed. Use MP4 or QuickTime.");
            RuleFor(x => x.SizeBytes).LessThanOrEqualTo(media.MaxVideoBytes).WithMessage($"The video must be at most {media.MaxVideoBytes} bytes.");
            RuleFor(x => x.Width).InclusiveBetween(1, media.MaxVideoWidth);
            RuleFor(x => x.Height).InclusiveBetween(1, media.MaxVideoHeight);
            // Over the maximum is refused by the handler, with its own code (Media.VideoTooLong).
            RuleFor(x => x.DurationSeconds).NotNull().GreaterThan(0);
        });
    }
}
