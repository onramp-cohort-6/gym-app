import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_dates.dart' show GymDate;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/paging.dart' show CursorPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        ActiveDoubleWindowDto,
        BadgeDto,
        BadgesDto,
        LeaderboardDto,
        LeaderboardEntryDto,
        LeaderboardMeDto,
        LeaderboardPeriod,
        LeaderboardPeriodKnown,
        LeaderboardPeriodUnknown,
        LeaderboardPeriodValue,
        LevelDto,
        PointDirection,
        PointDirectionKnown,
        PointDirectionUnknown,
        PointDirectionValue,
        PointReason,
        PointReasonKnown,
        PointReasonUnknown,
        PointReasonValue,
        PointTransactionDto,
        PointsSummaryDto,
        WeekBonusDto;

/// The member's points, level, streak, point history, badges and the leaderboards (M4). Every method throws
/// [ApiException] on failure. Point rules, double-points windows and staff adjustments are the dashboard's.
///
/// Serves #92 (leaderboards monthly and all-time) and `ProfileRepository` (the streak card reads `streakWeeks` and
/// `bestStreakWeeks` from [summary]).
class PointsApi {
  PointsApi(this._client);

  final M4CheckInPointsBadgesLeaderboardsClient _client;

  /// Balance, level, current and best streak, this week's visits and bonuses, and an active double-points
  /// window.
  Future<PointsSummaryDto> summary() => guard(
    () async => requirePayload((await _client.myPointsGetPoints()).payload),
  );

  /// The member's point history, newest first; [direction] keeps only earned or spent points. A row cut by the
  /// daily cap has `originalPoints`; a row inside a double-points window has `multiplier`.
  Future<CursorPage<PointTransactionDto>> transactions({
    PointDirection? direction,
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.myPointsGetTransactions(
        direction: direction,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// The top 10 of the month or of all time, plus the member's own rank. Tied members share a rank.
  Future<LeaderboardDto> leaderboard(LeaderboardPeriod period) => guard(
    () async =>
        requirePayload((await _client.leaderboardsGet(period: period)).payload),
  );

  /// All badges, earned or not, with progress.
  Future<BadgesDto> badges() => guard(
    () async => requirePayload((await _client.myPointsGetBadges()).payload),
  );
}

final pointsApiProvider = Provider<PointsApi>(
  (ref) =>
      PointsApi(ref.watch(gymApiProvider).m4CheckInPointsBadgesLeaderboards),
);

/// The gym-local days of this week the member visited.
extension PointsSummaryDates on PointsSummaryDto {
  List<GymDate> get gymWeekDays => [
    for (final day in weekDays) GymDate.parse(day),
  ];
}

/// When the double-points window ends, as a UTC [DateTime].
extension ActiveDoubleWindowDates on ActiveDoubleWindowDto {
  DateTime get endsAtUtc => parseApiTimestamp(endsAt);
}

/// When the points were earned or spent, as a UTC [DateTime].
extension PointTransactionDates on PointTransactionDto {
  DateTime get occurredAtUtc => parseApiTimestamp(occurredAt);
}

/// The leaderboard's period, as gym-local days (null for all time).
extension LeaderboardDates on LeaderboardDto {
  GymDate? get periodStartDate =>
      periodStart == null ? null : GymDate.parse(periodStart!);

  GymDate? get periodEndDate =>
      periodEnd == null ? null : GymDate.parse(periodEnd!);
}

/// When the badge was awarded, as a UTC [DateTime].
extension BadgeDates on BadgeDto {
  DateTime? get awardedAtUtc => parseApiTimestampOrNull(awardedAt);
}
