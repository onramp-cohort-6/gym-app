// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assistant_escalation_summary_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AssistantEscalationSummaryDto _$AssistantEscalationSummaryDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'question', 'createdAt', 'answeredAt'],
    disallowNullValues: const ['id', 'status', 'question', 'createdAt'],
  );
  return AssistantEscalationSummaryDto(
    id: json['id'] as String,
    status: AssistantEscalationSummaryDto._read_status(json['status']),
    question: json['question'] as String,
    createdAt: json['createdAt'] as String,
    answeredAt: json['answeredAt'] as String?,
    additionalProperties:
        AssistantEscalationSummaryDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : AssistantEscalationSummaryDto._readExtras(
            AssistantEscalationSummaryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AssistantEscalationSummaryDtoToJson(
  AssistantEscalationSummaryDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?AssistantEscalationSummaryDto._write_status(instance.status),
  'question': instance.question,
  'createdAt': instance.createdAt,
  'answeredAt': instance.answeredAt,
};
