namespace Core.Application.Common.Interfaces;

/// <summary>One published template of the Resend account (the alias is what a send addresses it by).</summary>
public sealed record ResendTemplateInfo(string Id, string? Alias, string? Name);

/// <summary>The account templates, or why they could not be listed (never throws: a sending-only key cannot list).</summary>
public sealed record ResendTemplateList(IReadOnlyList<ResendTemplateInfo> Templates, string? Error);

/// <summary>Lists the templates published in the Resend account behind the configured API key.</summary>
public interface IResendTemplateCatalog
{
    Task<ResendTemplateList> ListAsync(CancellationToken cancellationToken = default);
}
