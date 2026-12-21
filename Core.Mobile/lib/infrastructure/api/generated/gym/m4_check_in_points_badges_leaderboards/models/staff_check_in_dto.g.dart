// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'staff_check_in_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StaffCheckInDto _$StaffCheckInDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'userId',
      'memberName',
      'checkedInAt',
      'localDate',
      'status',
      'refusalReason',
      'method',
      'distanceMeters',
      'correctedByName',
      'correctionReason',
    ],
    disallowNullValues: const [
      'id',
      'userId',
      'memberName',
      'checkedInAt',
      'localDate',
      'status',
      'method',
    ],
  );
  return StaffCheckInDto(
    id: json['id'] as String,
    userId: json['userId'] as String,
    memberName: json['memberName'] as String,
    checkedInAt: json['checkedInAt'] as String,
    localDate: json['localDate'] as String,
    status: StaffCheckInDto._read_status(json['status']),
    refusalReason: StaffCheckInDto._read_refusalReason(json['refusalReason']),
    method: StaffCheckInDto._read_method(json['method']),
    distanceMeters: StaffCheckInDto._read_distanceMeters(
      json['distanceMeters'],
    ),
    correctedByName: json['correctedByName'] as String?,
    correctionReason: json['correctionReason'] as String?,
    additionalProperties:
        StaffCheckInDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StaffCheckInDto._readExtras(
            StaffCheckInDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StaffCheckInDtoToJson(
  StaffCheckInDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'userId': instance.userId,
  'memberName': instance.memberName,
  'checkedInAt': instance.checkedInAt,
  'localDate': instance.localDate,
  'status': ?StaffCheckInDto._write_status(instance.status),
  'refusalReason': StaffCheckInDto._write_refusalReason(instance.refusalReason),
  'method': ?StaffCheckInDto._write_method(instance.method),
  'distanceMeters': StaffCheckInDto._write_distanceMeters(
    instance.distanceMeters,
  ),
  'correctedByName': instance.correctedByName,
  'correctionReason': instance.correctionReason,
};
