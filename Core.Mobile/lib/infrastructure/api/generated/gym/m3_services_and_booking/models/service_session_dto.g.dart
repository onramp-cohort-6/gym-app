// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'service_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ServiceSessionDto _$ServiceSessionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'startsAt',
      'endsAt',
      'localDate',
      'localStartTime',
      'coach',
      'spaceName',
      'capacity',
      'spotsLeft',
      'status',
      'myBookingId',
      'myBookingStatus',
    ],
    disallowNullValues: const [
      'id',
      'startsAt',
      'endsAt',
      'localDate',
      'localStartTime',
      'capacity',
      'spotsLeft',
      'status',
    ],
  );
  return ServiceSessionDto(
    id: json['id'] as String,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    localDate: json['localDate'] as String,
    localStartTime: json['localStartTime'] as String,
    coach: json['coach'] == null
        ? null
        : MemberRef.fromJson(json['coach'] as Map<String, dynamic>),
    spaceName: json['spaceName'] as String?,
    capacity: ServiceSessionDto._read_capacity(json['capacity']),
    spotsLeft: ServiceSessionDto._read_spotsLeft(json['spotsLeft']),
    status: ServiceSessionDto._read_status(json['status']),
    myBookingId: json['myBookingId'] as String?,
    myBookingStatus: ServiceSessionDto._read_myBookingStatus(
      json['myBookingStatus'],
    ),
    additionalProperties:
        ServiceSessionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ServiceSessionDto._readExtras(
            ServiceSessionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ServiceSessionDtoToJson(ServiceSessionDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'startsAt': instance.startsAt,
      'endsAt': instance.endsAt,
      'localDate': instance.localDate,
      'localStartTime': instance.localStartTime,
      'coach': instance.coach?.toJson(),
      'spaceName': instance.spaceName,
      'capacity': ?ServiceSessionDto._write_capacity(instance.capacity),
      'spotsLeft': ?ServiceSessionDto._write_spotsLeft(instance.spotsLeft),
      'status': ?ServiceSessionDto._write_status(instance.status),
      'myBookingId': instance.myBookingId,
      'myBookingStatus': ServiceSessionDto._write_myBookingStatus(
        instance.myBookingStatus,
      ),
    };
