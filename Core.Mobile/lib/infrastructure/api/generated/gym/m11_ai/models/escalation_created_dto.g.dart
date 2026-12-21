// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'escalation_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EscalationCreatedDto _$EscalationCreatedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'reason', 'createdAt'],
    disallowNullValues: const ['id', 'status', 'reason', 'createdAt'],
  );
  return EscalationCreatedDto(
    id: json['id'] as String,
    status: EscalationCreatedDto._read_status(json['status']),
    reason: EscalationCreatedDto._read_reason(json['reason']),
    createdAt: json['createdAt'] as String,
    additionalProperties:
        EscalationCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : EscalationCreatedDto._readExtras(
            EscalationCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$EscalationCreatedDtoToJson(
  EscalationCreatedDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?EscalationCreatedDto._write_status(instance.status),
  'reason': ?EscalationCreatedDto._write_reason(instance.reason),
  'createdAt': instance.createdAt,
};
