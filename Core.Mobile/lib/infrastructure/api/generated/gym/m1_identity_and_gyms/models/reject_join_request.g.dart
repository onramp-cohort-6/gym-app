// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'reject_join_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

RejectJoinRequest _$RejectJoinRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(json, requiredKeys: const ['reason']);
  return RejectJoinRequest(
    reason: json['reason'] as String?,
    additionalProperties:
        RejectJoinRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : RejectJoinRequest._readExtras(
            RejectJoinRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$RejectJoinRequestToJson(RejectJoinRequest instance) =>
    <String, dynamic>{'reason': instance.reason};
