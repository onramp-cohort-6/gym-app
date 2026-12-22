// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_escalation_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateEscalationRequest _$CreateEscalationRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['messageId'],
    disallowNullValues: const ['messageId'],
  );
  return CreateEscalationRequest(
    messageId: json['messageId'] as String,
    additionalProperties:
        CreateEscalationRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateEscalationRequest._readExtras(
            CreateEscalationRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateEscalationRequestToJson(
  CreateEscalationRequest instance,
) => <String, dynamic>{'messageId': instance.messageId};
