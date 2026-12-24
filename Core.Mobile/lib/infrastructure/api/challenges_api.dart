import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/paging.dart' show CursorPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        ChallengeDto,
        ChallengeListItemDto,
        ChallengeRewardDto,
        ChallengeStandingDto,
        ChallengeStatus,
        ChallengeStatusKnown,
        ChallengeStatusUnknown,
        ChallengeStatusValue,
        MemberRef;

/// Challenges (M5). Every method throws [ApiException] on failure.
///
/// Serves #94 (challenges list and detail, join and leave, standings).
class ChallengesApi {
  ChallengesApi(this._client);

  final M5ChallengesClient _client;

  /// The gym's challenges with this [status].
  Future<List<ChallengeListItemDto>> list(ChallengeStatus status) => guard(
    () async => requirePayload(
      (await _client.challengesGetChallenges(status: status)).payload,
    ).items,
  );

  /// One challenge with its rewards and the member's own score and rank.
  Future<ChallengeDto> challenge(String id) => guard(
    () async =>
        requirePayload((await _client.challengesGetChallenge(id: id)).payload),
  );

  /// Joining twice changes nothing.
  Future<void> join(String id) => guard(() => _client.challengesJoin(id: id));

  /// Leaving is possible while the challenge is active.
  Future<void> leave(String id) => guard(() => _client.challengesLeave(id: id));

  /// Members by check-ins, best first. Hidden members are not in it.
  Future<CursorPage<ChallengeStandingDto>> standings(
    String id, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.challengesGetStandings(
        id: id,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });
}

final challengesApiProvider = Provider<ChallengesApi>(
  (ref) => ChallengesApi(ref.watch(gymApiProvider).m5Challenges),
);

/// When the challenge ends, as a UTC [DateTime].
extension ChallengeListItemDates on ChallengeListItemDto {
  DateTime get endsAtUtc => parseApiTimestamp(endsAt);
}

/// When the challenge starts and ends, as UTC [DateTime]s.
extension ChallengeDates on ChallengeDto {
  DateTime get startsAtUtc => parseApiTimestamp(startsAt);

  DateTime get endsAtUtc => parseApiTimestamp(endsAt);
}
