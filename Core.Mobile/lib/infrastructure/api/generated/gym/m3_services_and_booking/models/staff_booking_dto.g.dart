// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'staff_booking_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StaffBookingDto _$StaffBookingDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'status',
      'member',
      'serviceName',
      'startsAt',
      'localDate',
      'localStartTime',
      'coachName',
      'note',
      'decidedByName',
      'decidedAt',
    ],
    disallowNullValues: const [
      'id',
      'status',
      'member',
      'serviceName',
      'startsAt',
      'localDate',
      'localStartTime',
    ],
  );
  return StaffBookingDto(
    id: json['id'] as String,
    status: StaffBookingDto._read_status(json['status']),
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    serviceName: json['serviceName'] as String,
    startsAt: json['startsAt'] as String,
    localDate: json['localDate'] as String,
    localStartTime: json['localStartTime'] as String,
    coachName: json['coachName'] as String?,
    note: json['note'] as String?,
    decidedByName: json['decidedByName'] as String?,
    decidedAt: json['decidedAt'] as String?,
    additionalProperties:
        StaffBookingDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StaffBookingDto._readExtras(
            StaffBookingDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StaffBookingDtoToJson(StaffBookingDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?StaffBookingDto._write_status(instance.status),
      'member': instance.member.toJson(),
      'serviceName': instance.serviceName,
      'startsAt': instance.startsAt,
      'localDate': instance.localDate,
      'localStartTime': instance.localStartTime,
      'coachName': instance.coachName,
      'note': instance.note,
      'decidedByName': instance.decidedByName,
      'decidedAt': instance.decidedAt,
    };
