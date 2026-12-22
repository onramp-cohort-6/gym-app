// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking_session_summary_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BookingSessionSummaryDto _$BookingSessionSummaryDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'sessionId',
      'serviceName',
      'startsAt',
      'localDate',
      'localStartTime',
      'coachName',
      'spaceName',
    ],
    disallowNullValues: const [
      'sessionId',
      'serviceName',
      'startsAt',
      'localDate',
      'localStartTime',
    ],
  );
  return BookingSessionSummaryDto(
    sessionId: json['sessionId'] as String,
    serviceName: json['serviceName'] as String,
    startsAt: json['startsAt'] as String,
    localDate: json['localDate'] as String,
    localStartTime: json['localStartTime'] as String,
    coachName: json['coachName'] as String?,
    spaceName: json['spaceName'] as String?,
    additionalProperties:
        BookingSessionSummaryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BookingSessionSummaryDto._readExtras(
            BookingSessionSummaryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BookingSessionSummaryDtoToJson(
  BookingSessionSummaryDto instance,
) => <String, dynamic>{
  'sessionId': instance.sessionId,
  'serviceName': instance.serviceName,
  'startsAt': instance.startsAt,
  'localDate': instance.localDate,
  'localStartTime': instance.localStartTime,
  'coachName': instance.coachName,
  'spaceName': instance.spaceName,
};
