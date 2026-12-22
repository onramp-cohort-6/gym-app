// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'staff_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StaffSessionDto _$StaffSessionDtoFromJson(Map<String, dynamic> json) {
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
      'serviceId',
      'seriesId',
      'bookedCount',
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
      'serviceId',
      'bookedCount',
    ],
  );
  return StaffSessionDto(
    id: json['id'] as String,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    localDate: json['localDate'] as String,
    localStartTime: json['localStartTime'] as String,
    coach: json['coach'] == null
        ? null
        : MemberRef.fromJson(json['coach'] as Map<String, dynamic>),
    spaceName: json['spaceName'] as String?,
    capacity: StaffSessionDto._read_capacity(json['capacity']),
    spotsLeft: StaffSessionDto._read_spotsLeft(json['spotsLeft']),
    status: StaffSessionDto._read_status(json['status']),
    myBookingId: json['myBookingId'] as String?,
    myBookingStatus: StaffSessionDto._read_myBookingStatus(
      json['myBookingStatus'],
    ),
    serviceId: json['serviceId'] as String,
    seriesId: json['seriesId'] as String?,
    bookedCount: StaffSessionDto._read_bookedCount(json['bookedCount']),
    additionalProperties:
        StaffSessionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StaffSessionDto._readExtras(
            StaffSessionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StaffSessionDtoToJson(StaffSessionDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'startsAt': instance.startsAt,
      'endsAt': instance.endsAt,
      'localDate': instance.localDate,
      'localStartTime': instance.localStartTime,
      'coach': instance.coach?.toJson(),
      'spaceName': instance.spaceName,
      'capacity': ?StaffSessionDto._write_capacity(instance.capacity),
      'spotsLeft': ?StaffSessionDto._write_spotsLeft(instance.spotsLeft),
      'status': ?StaffSessionDto._write_status(instance.status),
      'myBookingId': instance.myBookingId,
      'myBookingStatus': StaffSessionDto._write_myBookingStatus(
        instance.myBookingStatus,
      ),
      'serviceId': instance.serviceId,
      'seriesId': instance.seriesId,
      'bookedCount': ?StaffSessionDto._write_bookedCount(instance.bookedCount),
    };
