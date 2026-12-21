// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_session_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateSessionRequest _$CreateSessionRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'serviceId',
      'coachUserId',
      'spaceId',
      'localDate',
      'startTime',
      'capacity',
      'repeatUntil',
    ],
    disallowNullValues: const ['serviceId', 'localDate', 'startTime'],
  );
  return CreateSessionRequest(
    serviceId: json['serviceId'] as String,
    coachUserId: json['coachUserId'] as String?,
    spaceId: json['spaceId'] as String?,
    localDate: json['localDate'] as String,
    startTime: json['startTime'] as String,
    capacity: CreateSessionRequest._read_capacity(json['capacity']),
    repeatUntil: json['repeatUntil'] as String?,
    additionalProperties:
        CreateSessionRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateSessionRequest._readExtras(
            CreateSessionRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateSessionRequestToJson(
  CreateSessionRequest instance,
) => <String, dynamic>{
  'serviceId': instance.serviceId,
  'coachUserId': instance.coachUserId,
  'spaceId': instance.spaceId,
  'localDate': instance.localDate,
  'startTime': instance.startTime,
  'capacity': CreateSessionRequest._write_capacity(instance.capacity),
  'repeatUntil': instance.repeatUntil,
};
