// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'answer_escalation_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AnswerEscalationRequest _$AnswerEscalationRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['content'],
    disallowNullValues: const ['content'],
  );
  return AnswerEscalationRequest(
    content: json['content'] as String,
    additionalProperties:
        AnswerEscalationRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : AnswerEscalationRequest._readExtras(
            AnswerEscalationRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AnswerEscalationRequestToJson(
  AnswerEscalationRequest instance,
) => <String, dynamic>{'content': instance.content};
