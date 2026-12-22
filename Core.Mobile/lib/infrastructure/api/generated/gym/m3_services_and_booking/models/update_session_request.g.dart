// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_session_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateSessionRequest _$UpdateSessionRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'localDate',
      'startTime',
      'coachUserId',
      'spaceId',
      'capacity',
      'notifyMembers',
    ],
    disallowNullValues: const ['localDate', 'startTime', 'notifyMembers'],
  );
  return UpdateSessionRequest(
    localDate: json['localDate'] as String,
    startTime: json['startTime'] as String,
    coachUserId: json['coachUserId'] as String?,
    spaceId: json['spaceId'] as String?,
    capacity: UpdateSessionRequest._read_capacity(json['capacity']),
    notifyMembers: json['notifyMembers'] as bool,
    additionalProperties:
        UpdateSessionRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdateSessionRequest._readExtras(
            UpdateSessionRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateSessionRequestToJson(
  UpdateSessionRequest instance,
) => <String, dynamic>{
  'localDate': instance.localDate,
  'startTime': instance.startTime,
  'coachUserId': instance.coachUserId,
  'spaceId': instance.spaceId,
  'capacity': UpdateSessionRequest._write_capacity(instance.capacity),
  'notifyMembers': instance.notifyMembers,
};
