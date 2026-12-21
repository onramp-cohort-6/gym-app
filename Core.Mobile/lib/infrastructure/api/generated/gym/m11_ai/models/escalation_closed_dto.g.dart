// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'escalation_closed_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EscalationClosedDto _$EscalationClosedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return EscalationClosedDto(
    id: json['id'] as String,
    status: EscalationClosedDto._read_status(json['status']),
    additionalProperties:
        EscalationClosedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : EscalationClosedDto._readExtras(
            EscalationClosedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$EscalationClosedDtoToJson(
  EscalationClosedDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?EscalationClosedDto._write_status(instance.status),
};
