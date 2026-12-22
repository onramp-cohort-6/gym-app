// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'escalation_answered_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EscalationAnsweredDto _$EscalationAnsweredDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'answerMessageId'],
    disallowNullValues: const ['id', 'status', 'answerMessageId'],
  );
  return EscalationAnsweredDto(
    id: json['id'] as String,
    status: EscalationAnsweredDto._read_status(json['status']),
    answerMessageId: json['answerMessageId'] as String,
    additionalProperties:
        EscalationAnsweredDto._extras(json, 'additionalProperties') == null
        ? const {}
        : EscalationAnsweredDto._readExtras(
            EscalationAnsweredDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$EscalationAnsweredDtoToJson(
  EscalationAnsweredDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?EscalationAnsweredDto._write_status(instance.status),
  'answerMessageId': instance.answerMessageId,
};
