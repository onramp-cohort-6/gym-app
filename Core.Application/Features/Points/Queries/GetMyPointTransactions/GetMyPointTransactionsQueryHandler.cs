using System.Buffers.Text;
using System.Globalization;
using System.Text;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Points;
using ContractReason = Core.Application.Features.Points.Contracts.PointReason;
using DomainReason = Core.Domain.Points.PointReason;

namespace Core.Application.Features.Points.Queries.GetMyPointTransactions;

public sealed class GetMyPointTransactionsQueryHandler(
    ICallerContextService callerContextService,
    IPointsQueryRepository points) : IRequestHandler<GetMyPointTransactionsQuery, Result<CursorPage<PointTransactionDto>>>
{
    public async Task<Result<CursorPage<PointTransactionDto>>> Handle(GetMyPointTransactionsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CursorPage<PointTransactionDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        (DateTimeOffset OccurredAt, Guid Id)? after = null;
        if (!string.IsNullOrEmpty(request.Cursor))
        {
            after = DecodeCursor(request.Cursor);
            if (after is null)
                return Result<CursorPage<PointTransactionDto>>.Failure(Error.Validation("Cursor.Invalid", "The cursor is not valid."));
        }

        var take = CursorPage<PointTransactionDto>.ClampTake(request.Take);
        bool? earned = request.Direction is null ? null : request.Direction == PointDirection.Earned;

        // One extra row tells whether there is a next page.
        var rows = await points.GetTransactionsAsync(caller.UserId, earned, after, take + 1, cancellationToken);
        var page = rows.Take(take).ToList();
        var nextCursor = rows.Count > take ? Encode(page[^1].Transaction.OccurredAt, page[^1].Transaction.Id) : null;

        return Result<CursorPage<PointTransactionDto>>.Success(new CursorPage<PointTransactionDto>(page.Select(r => ToDto(r.Transaction, r.RuleCode)).ToList(), nextCursor));
    }

    /// <summary>Title and detail are English text made here from what the row says (reason, rule, staff note); the apps show them as given.</summary>
    internal static PointTransactionDto ToDto(PointTransaction t, string? ruleCode)
    {
        var (title, detail) = Describe(t, ruleCode);
        return new PointTransactionDto(t.Id, t.OccurredAt, t.Points, Map(t.Reason), title, detail, t.OriginalPoints, t.Multiplier);
    }

    private static (string Title, string? Detail) Describe(PointTransaction t, string? ruleCode) => t.Reason switch
    {
        DomainReason.ShopSpend => ("Shop reservation", t.Note),
        DomainReason.ShopRefund => ("Reservation cancelled", t.Note ?? "Points returned"),
        DomainReason.StaffAward => (t.Points >= 0 ? "Points from your gym" : "Points taken by your gym", t.Note),
        DomainReason.ChallengeBonus => ("Challenge bonus", t.Note),
        _ => (RuleTitle(ruleCode), t.Note),
    };

    private static string RuleTitle(string? ruleCode) => ruleCode switch
    {
        PointRuleCodes.CheckIn => "Check-in",
        PointRuleCodes.Streak3 => "3rd visit this week",
        PointRuleCodes.Streak4 => "4th visit this week",
        PointRuleCodes.Streak5 => "5th visit this week",
        PointRuleCodes.Visit6 => "6th visit this week",
        PointRuleCodes.Visit7 => "7th visit this week",
        PointRuleCodes.Comeback14 => "Welcome back",
        PointRuleCodes.ChallengeTop3 => "Challenge podium",
        PointRuleCodes.BuddyDay => "Training buddy day",
        PointRuleCodes.Referral => "Friend joined",
        _ => "Points earned",
    };

    private static ContractReason Map(DomainReason reason) => reason switch
    {
        DomainReason.ShopSpend => ContractReason.ShopSpend,
        DomainReason.ShopRefund => ContractReason.ShopRefund,
        DomainReason.StaffAward => ContractReason.StaffAward,
        DomainReason.ChallengeBonus => ContractReason.ChallengeBonus,
        _ => ContractReason.Rule,
    };

    private static string Encode(DateTimeOffset at, Guid id) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{at.UtcTicks}.{id:N}")));

    private static (DateTimeOffset, Guid)? DecodeCursor(string cursor)
    {
        try
        {
            var text = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(cursor));
            var parts = text.Split('.');
            if (parts.Length == 2 && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                && Guid.TryParseExact(parts[1], "N", out var id))
                return (new DateTimeOffset(ticks, TimeSpan.Zero), id);
        }
        catch (FormatException)
        {
        }
        catch (ArgumentOutOfRangeException)
        {
        }

        return null;
    }
}
