using FluentValidation;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.CreatePost;

public sealed class CreatePostCommandValidator : AbstractValidator<CreatePostCommand>
{
    public const int CaptionMaxLength = 2000;

    public CreatePostCommandValidator()
    {
        // Reels (#239) are not built yet.
        RuleFor(x => x.Post.Type)
            .Must(type => type is PostType.Post or PostType.Story).WithMessage("Only posts and stories can be created for now.")
            .OverridePropertyName("Type");
        RuleFor(x => x.Post.MediaAssetId)
            .NotEmpty().WithMessage("A post or story needs media.")
            .OverridePropertyName("MediaAssetId");
        RuleFor(x => x.Post.Caption)
            .Must(caption => caption is null || caption.Trim().Length <= CaptionMaxLength)
            .WithMessage($"A caption must be at most {CaptionMaxLength} characters.")
            .OverridePropertyName("Caption");
    }
}
