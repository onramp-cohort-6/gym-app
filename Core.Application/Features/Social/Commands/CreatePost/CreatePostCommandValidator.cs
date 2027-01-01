using FluentValidation;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.CreatePost;

public sealed class CreatePostCommandValidator : AbstractValidator<CreatePostCommand>
{
    public const int CaptionMaxLength = 2000;

    public CreatePostCommandValidator()
    {
        RuleFor(x => x.Post.Type).IsInEnum().OverridePropertyName("Type");
        RuleFor(x => x.Post.MediaAssetId)
            .NotEmpty().WithMessage("A post, reel or story needs media.")
            .OverridePropertyName("MediaAssetId");
        RuleFor(x => x.Post.Caption)
            .Must(caption => caption is null || caption.Trim().Length <= CaptionMaxLength)
            .WithMessage($"A caption must be at most {CaptionMaxLength} characters.")
            .OverridePropertyName("Caption");
    }
}
