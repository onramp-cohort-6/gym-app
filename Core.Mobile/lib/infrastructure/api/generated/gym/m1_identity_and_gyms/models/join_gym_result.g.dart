// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_gym_result.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinGymResult _$JoinGymResultFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['gymId', 'status'],
    disallowNullValues: const ['gymId', 'status'],
  );
  return JoinGymResult(
    gymId: json['gymId'] as String,
    status: JoinGymResult._read_status(json['status']),
    additionalProperties:
        JoinGymResult._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinGymResult._readExtras(
            JoinGymResult._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinGymResultToJson(JoinGymResult instance) =>
    <String, dynamic>{
      'gymId': instance.gymId,
      'status': ?JoinGymResult._write_status(instance.status),
    };
