// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_availability_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachAvailabilityDto _$CoachAvailabilityDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['weekly', 'timeOff'],
    disallowNullValues: const ['weekly', 'timeOff'],
  );
  return CoachAvailabilityDto(
    weekly: (json['weekly'] as List<dynamic>)
        .map((e) => AvailabilitySlotDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    timeOff: (json['timeOff'] as List<dynamic>)
        .map((e) => TimeOffDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        CoachAvailabilityDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachAvailabilityDto._readExtras(
            CoachAvailabilityDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CoachAvailabilityDtoToJson(
  CoachAvailabilityDto instance,
) => <String, dynamic>{
  'weekly': instance.weekly.map((e) => e.toJson()).toList(),
  'timeOff': instance.timeOff.map((e) => e.toJson()).toList(),
};
