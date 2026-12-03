using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Queries.GetMyMfaStatus;

public sealed record GetMyMfaStatusQuery : IQuery<MfaStatusResponse>;

/// <summary>
/// The caller's own two-factor state, so the account page can show which methods are on without
/// guessing. <c>EnabledChannels</c> are the user's own switches (whether a channel is currently
/// usable at sign-in is the policy's business, <c>GET /me/policy</c>). <c>HasConfirmedPhoneNumber</c> and
/// <c>HasDevicePushToken</c> say whether SMS/WhatsApp or Push can be enabled at all (SMS and WhatsApp need a number confirmed by
/// an SMS code); <c>HasPhoneNumber</c> says only that a number exists, so the page can offer to confirm it.
/// </summary>
public sealed record MfaStatusResponse(
    IReadOnlyList<MfaChannel> EnabledChannels,
    MfaChannel PreferredChannel,
    int RecoveryCodesRemaining,
    bool HasPhoneNumber,
    bool HasDevicePushToken,
    bool HasEmail,
    bool HasConfirmedPhoneNumber = false);
