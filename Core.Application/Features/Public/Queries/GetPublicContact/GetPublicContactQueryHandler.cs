using System.Text.RegularExpressions;
using MediatR;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Options;

namespace Core.Application.Features.Public.Queries.GetPublicContact;

public sealed partial class GetPublicContactQueryHandler(IOptions<ContactOptions> options)
    : IRequestHandler<GetPublicContactQuery, Result<PublicContactResponse>>
{
    public Task<Result<PublicContactResponse>> Handle(GetPublicContactQuery request, CancellationToken cancellationToken)
    {
        var contact = options.Value;

        // A value that is not clearly a number or an address is left out, never shown as written.
        var number = Separators().Replace(contact.WhatsApp ?? string.Empty, string.Empty);
        var email = contact.Email?.Trim() ?? string.Empty;

        return Task.FromResult(Result<PublicContactResponse>.Success(new PublicContactResponse(
            PhoneDigits().IsMatch(number) ? number : null,
            EmailAddress().IsMatch(email) ? email : null)));
    }

    [GeneratedRegex(@"[\s\-()]|^\s*\+")]
    private static partial Regex Separators();

    [GeneratedRegex("^[0-9]{7,15}$")]
    private static partial Regex PhoneDigits();

    [GeneratedRegex(@"^[^\s@?&]+@[^\s@?&]+\.[^\s@?&]+$")]
    private static partial Regex EmailAddress();
}
