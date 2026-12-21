// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'check_in_correction_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CheckInCorrectionDto _$CheckInCorrectionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'localDate', 'method', 'pointsEarned'],
    disallowNullValues: const ['id', 'localDate', 'method', 'pointsEarned'],
  );
  return CheckInCorrectionDto(
    id: json['id'] as String,
    localDate: json['localDate'] as String,
    method: CheckInCorrectionDto._read_method(json['method']),
    pointsEarned: CheckInCorrectionDto._read_pointsEarned(json['pointsEarned']),
    additionalProperties:
        CheckInCorrectionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CheckInCorrectionDto._readExtras(
            CheckInCorrectionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CheckInCorrectionDtoToJson(
  CheckInCorrectionDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'localDate': instance.localDate,
  'method': ?CheckInCorrectionDto._write_method(instance.method),
  'pointsEarned': ?CheckInCorrectionDto._write_pointsEarned(
    instance.pointsEarned,
  ),
};
