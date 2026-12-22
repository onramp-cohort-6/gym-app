// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'check_in_status_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CheckInStatusDto _$CheckInStatusDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'checkedInToday',
      'checkedInAt',
      'gymLatitude',
      'gymLongitude',
      'radiusMeters',
    ],
    disallowNullValues: const ['checkedInToday', 'radiusMeters'],
  );
  return CheckInStatusDto(
    checkedInToday: json['checkedInToday'] as bool,
    checkedInAt: json['checkedInAt'] as String?,
    gymLatitude: json['gymLatitude'] as num?,
    gymLongitude: json['gymLongitude'] as num?,
    radiusMeters: CheckInStatusDto._read_radiusMeters(json['radiusMeters']),
    additionalProperties:
        CheckInStatusDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CheckInStatusDto._readExtras(
            CheckInStatusDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CheckInStatusDtoToJson(
  CheckInStatusDto instance,
) => <String, dynamic>{
  'checkedInToday': instance.checkedInToday,
  'checkedInAt': instance.checkedInAt,
  'gymLatitude': instance.gymLatitude,
  'gymLongitude': instance.gymLongitude,
  'radiusMeters': ?CheckInStatusDto._write_radiusMeters(instance.radiusMeters),
};
