// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_gym_by_code_command.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinGymByCodeCommand _$JoinGymByCodeCommandFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['code'],
    disallowNullValues: const ['code'],
  );
  return JoinGymByCodeCommand(
    code: json['code'] as String,
    additionalProperties:
        JoinGymByCodeCommand._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinGymByCodeCommand._readExtras(
            JoinGymByCodeCommand._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinGymByCodeCommandToJson(
  JoinGymByCodeCommand instance,
) => <String, dynamic>{'code': instance.code};
