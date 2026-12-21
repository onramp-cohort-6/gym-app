// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'leave_gym_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LeaveGymDto _$LeaveGymDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['leftAt', 'contentHidden'],
    disallowNullValues: const ['leftAt', 'contentHidden'],
  );
  return LeaveGymDto(
    leftAt: json['leftAt'] as String,
    contentHidden: json['contentHidden'] as bool,
    additionalProperties:
        LeaveGymDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LeaveGymDto._readExtras(
            LeaveGymDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LeaveGymDtoToJson(LeaveGymDto instance) =>
    <String, dynamic>{
      'leftAt': instance.leftAt,
      'contentHidden': instance.contentHidden,
    };
