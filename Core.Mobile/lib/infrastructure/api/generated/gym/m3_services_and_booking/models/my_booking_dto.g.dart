// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_booking_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyBookingDto _$MyBookingDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'status',
      'serviceName',
      'kind',
      'coachName',
      'spaceName',
      'startsAt',
      'localDate',
      'localStartTime',
      'note',
      'canWithdraw',
      'canCancel',
    ],
    disallowNullValues: const [
      'id',
      'status',
      'serviceName',
      'kind',
      'startsAt',
      'localDate',
      'localStartTime',
      'canWithdraw',
      'canCancel',
    ],
  );
  return MyBookingDto(
    id: json['id'] as String,
    status: MyBookingDto._read_status(json['status']),
    serviceName: json['serviceName'] as String,
    kind: MyBookingDto._read_kind(json['kind']),
    coachName: json['coachName'] as String?,
    spaceName: json['spaceName'] as String?,
    startsAt: json['startsAt'] as String,
    localDate: json['localDate'] as String,
    localStartTime: json['localStartTime'] as String,
    note: json['note'] as String?,
    canWithdraw: json['canWithdraw'] as bool,
    canCancel: json['canCancel'] as bool,
    additionalProperties:
        MyBookingDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MyBookingDto._readExtras(
            MyBookingDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyBookingDtoToJson(MyBookingDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?MyBookingDto._write_status(instance.status),
      'serviceName': instance.serviceName,
      'kind': ?MyBookingDto._write_kind(instance.kind),
      'coachName': instance.coachName,
      'spaceName': instance.spaceName,
      'startsAt': instance.startsAt,
      'localDate': instance.localDate,
      'localStartTime': instance.localStartTime,
      'note': instance.note,
      'canWithdraw': instance.canWithdraw,
      'canCancel': instance.canCancel,
    };
