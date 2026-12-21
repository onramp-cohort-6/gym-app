// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'time_off_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

TimeOffDto _$TimeOffDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'startsAt', 'endsAt', 'reason'],
    disallowNullValues: const ['id', 'startsAt', 'endsAt'],
  );
  return TimeOffDto(
    id: json['id'] as String,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    reason: json['reason'] as String?,
    additionalProperties:
        TimeOffDto._extras(json, 'additionalProperties') == null
        ? const {}
        : TimeOffDto._readExtras(
            TimeOffDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$TimeOffDtoToJson(TimeOffDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'startsAt': instance.startsAt,
      'endsAt': instance.endsAt,
      'reason': instance.reason,
    };
