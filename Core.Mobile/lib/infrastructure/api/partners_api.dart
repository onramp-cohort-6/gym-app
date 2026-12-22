import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/core/paging.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_dates.dart' show GymTime;
export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/core/paging.dart' show CursorPage;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        DayOfWeek,
        DayOfWeekKnown,
        DayOfWeekUnknown,
        DayOfWeekValue,
        ExperienceLevel,
        ExperienceLevelKnown,
        ExperienceLevelUnknown,
        ExperienceLevelValue,
        MemberRef,
        PartnerRequestAcceptedDto,
        PartnerRequestCreatedDto,
        PartnerRequestDirection,
        PartnerRequestDirectionKnown,
        PartnerRequestDirectionUnknown,
        PartnerRequestDirectionValue,
        PartnerRequestDto,
        PartnerRequestStateDto,
        PartnerRequestStatus,
        PartnerRequestStatusKnown,
        PartnerRequestStatusUnknown,
        PartnerRequestStatusValue,
        PartnerSearchRowDto,
        PartnershipDto,
        PartnershipEndedDto,
        PartnershipStatus,
        PartnershipStatusKnown,
        PartnershipStatusUnknown,
        PartnershipStatusValue,
        PreferredTimeSlot,
        RequestState,
        RequestStateKnown,
        RequestStateUnknown,
        RequestStateValue;

/// Train together (M8): finding partners, partner requests and partnerships. Every method throws [ApiException]
/// on failure.
///
/// Serves #108 (find partners and send a request).
class PartnersApi {
  PartnersApi(this._client);

  final M8ChatAndTrainTogetherClient _client;

  /// Members looking for a partner. [time] is a gym-local time of day the member wants to train.
  Future<CursorPage<PartnerSearchRowDto>> search({
    String? search,
    String? goal,
    ExperienceLevel? level,
    GymTime? time,
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.partnersSearch(
        search: search,
        goal: goal,
        level: level,
        time: time?.toWire(),
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// Sends a partner request. Leave [suggestedTime] empty to offer the member's own preferred times.
  Future<PartnerRequestCreatedDto> sendRequest({
    required String targetUserId,
    DateTime? suggestedTime,
    String? message,
  }) => guard(
    () async => requirePayload(
      (await _client.partnerRequestsCreate(
        body: CreatePartnerRequest(
          targetUserId: targetUserId,
          suggestedTime: suggestedTime == null
              ? null
              : formatApiTimestamp(suggestedTime),
          message: message,
        ),
      )).payload,
    ),
  );

  /// Requests the member received or sent.
  Future<CursorPage<PartnerRequestDto>> requests(
    PartnerRequestDirection direction, {
    String? cursor,
    int? take,
  }) => guard(() async {
    final result = requirePayload(
      (await _client.partnerRequestsGet(
        direction: direction,
        cursor: cursor,
        take: take,
      )).payload,
    );
    return CursorPage(items: result.items, nextCursor: result.nextCursor);
  });

  /// The receiver accepts: a partnership and its chat start.
  Future<PartnerRequestAcceptedDto> accept(String requestId) => guard(
    () async => requirePayload(
      (await _client.partnerRequestsAccept(id: requestId)).payload,
    ),
  );

  /// The receiver declines.
  Future<PartnerRequestStateDto> decline(String requestId) => guard(
    () async => requirePayload(
      (await _client.partnerRequestsDecline(id: requestId)).payload,
    ),
  );

  /// The sender cancels.
  Future<PartnerRequestStateDto> cancel(String requestId) => guard(
    () async => requirePayload(
      (await _client.partnerRequestsCancel(id: requestId)).payload,
    ),
  );

  /// The member's partnerships. A member can have several active ones.
  Future<List<PartnershipDto>> partnerships() => guard(
    () async =>
        requirePayload((await _client.myPartnershipsGet()).payload).items,
  );

  /// Either partner ends the partnership.
  Future<PartnershipEndedDto> endPartnership(String partnershipId) => guard(
    () async => requirePayload(
      (await _client.partnershipsEnd(id: partnershipId)).payload,
    ),
  );
}

final partnersApiProvider = Provider<PartnersApi>(
  (ref) => PartnersApi(ref.watch(gymApiProvider).m8ChatAndTrainTogether),
);

/// When the member may send this person a request again, as a UTC [DateTime].
extension PartnerSearchRowDates on PartnerSearchRowDto {
  DateTime? get canRequestFromUtc => parseApiTimestampOrNull(canRequestFrom);
}

/// The slot's gym-local start and end times.
extension PreferredTimeSlotTimes on PreferredTimeSlot {
  GymTime get fromTime => GymTime.parse(from);

  GymTime get toTime => GymTime.parse(to);
}

/// When the request expires, as a UTC [DateTime].
extension PartnerRequestCreatedDates on PartnerRequestCreatedDto {
  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);
}

/// The request's times as UTC [DateTime]s.
extension PartnerRequestDates on PartnerRequestDto {
  DateTime get createdAtUtc => parseApiTimestamp(createdAt);

  DateTime get expiresAtUtc => parseApiTimestamp(expiresAt);

  DateTime? get suggestedTimeUtc => parseApiTimestampOrNull(suggestedTime);

  DateTime? get canRequestFromUtc => parseApiTimestampOrNull(canRequestFrom);
}

/// When the partnership started and ended, as UTC [DateTime]s.
extension PartnershipDates on PartnershipDto {
  DateTime get startedAtUtc => parseApiTimestamp(startedAt);

  DateTime? get endedAtUtc => parseApiTimestampOrNull(endedAt);
}

/// When the partnership ended, as a UTC [DateTime].
extension PartnershipEndedDates on PartnershipEndedDto {
  DateTime get endedAtUtc => parseApiTimestamp(endedAt);
}
