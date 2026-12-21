// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'close_escalation_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CloseEscalationRequest _$CloseEscalationRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, requiredKeys: const ['reason']);
  return CloseEscalationRequest(
    reason: json['reason'] as String?,
    additionalProperties:
        CloseEscalationRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CloseEscalationRequest._readExtras(
            CloseEscalationRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CloseEscalationRequestToJson(
  CloseEscalationRequest instance,
) => <String, dynamic>{'reason': instance.reason};
