// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'leave_gym_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LeaveGymRequest _$LeaveGymRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['hideMyContent'],
    disallowNullValues: const ['hideMyContent'],
  );
  return LeaveGymRequest(
    hideMyContent: json['hideMyContent'] as bool,
    additionalProperties:
        LeaveGymRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : LeaveGymRequest._readExtras(
            LeaveGymRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LeaveGymRequestToJson(LeaveGymRequest instance) =>
    <String, dynamic>{'hideMyContent': instance.hideMyContent};
