// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'weekly_availability_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

WeeklyAvailabilityDto _$WeeklyAvailabilityDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['weekly'],
    disallowNullValues: const ['weekly'],
  );
  return WeeklyAvailabilityDto(
    weekly: (json['weekly'] as List<dynamic>)
        .map((e) => AvailabilitySlotDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        WeeklyAvailabilityDto._extras(json, 'additionalProperties') == null
        ? const {}
        : WeeklyAvailabilityDto._readExtras(
            WeeklyAvailabilityDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$WeeklyAvailabilityDtoToJson(
  WeeklyAvailabilityDto instance,
) => <String, dynamic>{
  'weekly': instance.weekly.map((e) => e.toJson()).toList(),
};
