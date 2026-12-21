// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_code_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinCodeDto _$JoinCodeDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['joinCode', 'joinCodeActive'],
    disallowNullValues: const ['joinCode', 'joinCodeActive'],
  );
  return JoinCodeDto(
    joinCode: json['joinCode'] as String,
    joinCodeActive: json['joinCodeActive'] as bool,
    additionalProperties:
        JoinCodeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinCodeDto._readExtras(
            JoinCodeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinCodeDtoToJson(JoinCodeDto instance) =>
    <String, dynamic>{
      'joinCode': instance.joinCode,
      'joinCodeActive': instance.joinCodeActive,
    };
