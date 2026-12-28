using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Public.Queries.GetPublicContact;

/// <summary>The contact details of this installation. Public: anyone may read them.</summary>
public sealed record GetPublicContactQuery : IQuery<PublicContactResponse>;

/// <param name="WhatsApp">Digits only, ready for a wa.me link; null when not set.</param>
/// <param name="Email">Null when not set.</param>
public sealed record PublicContactResponse(string? WhatsApp, string? Email);
