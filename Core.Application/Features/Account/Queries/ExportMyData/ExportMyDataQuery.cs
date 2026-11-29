using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Queries.ExportMyData;

[RequiresFeature(FeatureRegistry.Keys.AccountDataExport)]
public sealed record ExportMyDataQuery : IQuery<AccountExportResponse>;

public sealed record AccountExportResponse(
    ProfileExport Profile,
    IReadOnlyList<ActivityLogExport> ActivityLog,
    int TotalActivityLogCount,
    IReadOnlyList<TicketExport> Tickets,
    int TotalTicketCount,
    DateTimeOffset ExportedAt);

public sealed record ProfileExport(
    Guid UserId,
    string? Email,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    bool EmailVerified,
    bool IsTotpMfaEnabled,
    Gender? Gender,
    DateTimeOffset CreatedAt);

public sealed record ActivityLogExport(
    string Action,
    string EntityType,
    Guid EntityId,
    DateTimeOffset CreatedAt,
    string? Metadata);

public sealed record TicketExport(
    Guid Id,
    string Title,
    string Status,
    DateTimeOffset CreatedAt);
