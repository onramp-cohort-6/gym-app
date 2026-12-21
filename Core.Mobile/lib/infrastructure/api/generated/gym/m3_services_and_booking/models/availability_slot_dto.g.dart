// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'availability_slot_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AvailabilitySlotDto _$AvailabilitySlotDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['dayOfWeek', 'startTime', 'endTime'],
    disallowNullValues: const ['dayOfWeek', 'startTime', 'endTime'],
  );
  return AvailabilitySlotDto(
    dayOfWeek: AvailabilitySlotDto._read_dayOfWeek(json['dayOfWeek']),
    startTime: json['startTime'] as String,
    endTime: json['endTime'] as String,
    additionalProperties:
        AvailabilitySlotDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AvailabilitySlotDto._readExtras(
            AvailabilitySlotDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AvailabilitySlotDtoToJson(
  AvailabilitySlotDto instance,
) => <String, dynamic>{
  'dayOfWeek': ?AvailabilitySlotDto._write_dayOfWeek(instance.dayOfWeek),
  'startTime': instance.startTime,
  'endTime': instance.endTime,
};
