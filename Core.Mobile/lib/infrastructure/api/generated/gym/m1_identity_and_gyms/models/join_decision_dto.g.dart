// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_decision_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinDecisionDto _$JoinDecisionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'status', 'decidedAt'],
    disallowNullValues: const ['userId', 'status', 'decidedAt'],
  );
  return JoinDecisionDto(
    userId: json['userId'] as String,
    status: JoinDecisionDto._read_status(json['status']),
    decidedAt: json['decidedAt'] as String,
    additionalProperties:
        JoinDecisionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinDecisionDto._readExtras(
            JoinDecisionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinDecisionDtoToJson(JoinDecisionDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'status': ?JoinDecisionDto._write_status(instance.status),
      'decidedAt': instance.decidedAt,
    };
