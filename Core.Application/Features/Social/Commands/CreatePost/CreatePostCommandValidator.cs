using FluentValidation;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.CreatePost;

public sealed class CreatePostCommandValidator : AbstractValidator<CreatePostCommand>
{
    public const int CaptionMaxLength = 2000;

    public CreatePostCommandValidator()
    {
        // Reels (#239) and stories (#241) are not built yet.
        RuleFor(x => x.Post.Type)
            .Equal(PostType.Post).WithMessage("Only posts can be created for now.")
            .OverridePropertyName("Type");
        RuleFor(x => x.Post.MediaAssetId)
            .NotEmpty().WithMessage("A post needs an image.")
            .OverridePropertyName("MediaAssetId");
        RuleFor(x => x.Post.Caption)
            .Must(caption => caption is null || caption.Trim().Length <= CaptionMaxLength)
            .WithMessage($"A caption must be at most {CaptionMaxLength} characters.")
            .OverridePropertyName("Caption");
    }
}
