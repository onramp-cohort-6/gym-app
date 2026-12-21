import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/idempotency.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_dates.dart' show GymDate;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/idempotency.dart'
    show newIdempotencyKey;
export 'package:gymhive/infrastructure/api/core/paging.dart'
    show CursorPage, OffsetPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        CheckInMethod,
        CheckInMethodKnown,
        CheckInMethodUnknown,
        CheckInMethodValue,
        CheckInRefusalReason,
        CheckInRefusalReasonKnown,
        CheckInRefusalReasonUnknown,
        CheckInRefusalReasonValue,
        CheckInResultDto,
        CheckInStatus,
        CheckInStatusDto,
        CheckInStatusKnown,
        CheckInStatusUnknown,
        CheckInStatusValue,
        EarnedBadgeDto,
        MyCheckInDto,
        PointsLineDto,
        StaffCheckInDto;

/// Check-in (M4): the member's status and check-in by QR, their history, and today's check-ins for staff with
/// `checkin.manage`. Every method throws [ApiException] on failure. QR and join-code setup and corrections are
/// the dashboard's.
///
/// Serves the check-in screen (`lib/features/check_in`, no repository yet) and the "today's check-ins" shortcut
/// of #84.
class CheckInApi {
  CheckInApi(this._client);

  final M4CheckInPointsBadgesLeaderboardsClient _client;

  /// Whether the member checked in today, and where the gym is (for the distance check).
  Future<CheckInStatusDto> status() => guard(
    () async => requirePayload((await _client.checkInsGetStatus()).payload),
  );

  /// Checks in with the scanned [qrToken]. Leave [latitude] and [longitude] empty when location is denied. Make
  /// [idempotencyKey] with [newIdempotencyKey] once per scan and pass it again when retrying; without one, a new
  /// key is made.
  Future<CheckInResultDto> checkIn({
    required String qrToken,
    num? latitude,
    num? longitude,
    String? idempotencyKey,
  }) => guard(
    () async => requirePayload(
      (await _client.checkInsCheckIn(
        idempotencyKey: idempotencyKey ?? newIdempotencyKey(),
        body: CreateCheckInRequest(
          qrToken: qrToken,
          latitude: latitude,
          longitude: longitude,
        ),
      )).payload,
    ),
  );

  /// The member's own check-ins, newest first.
  Future<CursorPage<MyCheckInDto>> myCheckIns({String? cursor, int? take}) =>
      guard(() async {
        final result = requirePayload(
          (await _client.myCheckInsGetMyCheckIns(
            cursor: cursor,
            take: take,
          )).payload,
        );
        return CursorPage(items: result.items, nextCursor: result.nextCursor);
      });

  /// Staff with `checkin.manage`: the gym's check-ins from [from] to [to] (gym-local days); today's are
  /// `from: today, to: today`.
  Future<OffsetPage<StaffCheckInDto>> staffCheckIns({
    required GymDate from,
    required GymDate to,
    String? userId,
    CheckInStatus? status,
    CheckInMethod? method,
    int? page,
    int? pageSize,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.checkInsGetCheckIns(
        from: from.toWire(),
        to: to.toWire(),
        userId: userId,
        status: status,
        method: method,
        page: page,
        pageSize: pageSize,
      )).payload,
    );
    return OffsetPage(
      items: result.items,
      page: result.page,
      pageSize: result.pageSize,
      totalCount: result.totalCount,
      totalPages: result.totalPages,
    );
  });
}

final checkInApiProvider = Provider<CheckInApi>(
  (ref) =>
      CheckInApi(ref.watch(gymApiProvider).m4CheckInPointsBadgesLeaderboards),
);

/// When the member checked in today, as a UTC [DateTime].
extension CheckInStatusDates on CheckInStatusDto {
  DateTime? get checkedInAtUtc => parseApiTimestampOrNull(checkedInAt);
}

/// The check-in's time and gym-local day.
extension CheckInResultDates on CheckInResultDto {
  DateTime get checkedInAtUtc => parseApiTimestamp(checkedInAt);

  GymDate get gymDate => GymDate.parse(localDate);
}

/// When the badge was awarded, as a UTC [DateTime].
extension EarnedBadgeDates on EarnedBadgeDto {
  DateTime get awardedAtUtc => parseApiTimestamp(awardedAt);
}

/// When the member checked in, as a UTC [DateTime].
extension MyCheckInDates on MyCheckInDto {
  DateTime get checkedInAtUtc => parseApiTimestamp(checkedInAt);
}

/// The check-in's time and gym-local day.
extension StaffCheckInDates on StaffCheckInDto {
  DateTime get checkedInAtUtc => parseApiTimestamp(checkedInAt);

  GymDate get gymDate => GymDate.parse(localDate);
}
