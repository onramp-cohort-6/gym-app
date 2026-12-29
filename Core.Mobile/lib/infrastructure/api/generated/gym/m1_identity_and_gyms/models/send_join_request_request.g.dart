// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'send_join_request_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SendJoinRequestRequest _$SendJoinRequestRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['gymId'],
    disallowNullValues: const ['gymId'],
  );
  return SendJoinRequestRequest(
    gymId: json['gymId'] as String,
    additionalProperties:
        SendJoinRequestRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SendJoinRequestRequest._readExtras(
            SendJoinRequestRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SendJoinRequestRequestToJson(
  SendJoinRequestRequest instance,
) => <String, dynamic>{'gymId': instance.gymId};
