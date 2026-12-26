// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cancel_session_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CancelSessionRequest _$CancelSessionRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['notifyMembers', 'reason'],
    disallowNullValues: const ['notifyMembers'],
  );
  return CancelSessionRequest(
    notifyMembers: json['notifyMembers'] as bool,
    reason: json['reason'] as String?,
    additionalProperties:
        CancelSessionRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CancelSessionRequest._readExtras(
            CancelSessionRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CancelSessionRequestToJson(
  CancelSessionRequest instance,
) => <String, dynamic>{
  'notifyMembers': instance.notifyMembers,
  'reason': instance.reason,
};
