// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'preferred_time_slot.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PreferredTimeSlot _$PreferredTimeSlotFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['day', 'from', 'to'],
    disallowNullValues: const ['day', 'from', 'to'],
  );
  return PreferredTimeSlot(
    day: PreferredTimeSlot._read_day(json['day']),
    from: json['from'] as String,
    to: json['to'] as String,
    additionalProperties:
        PreferredTimeSlot._extras(json, 'additionalProperties') == null
        ? const {}
        : PreferredTimeSlot._readExtras(
            PreferredTimeSlot._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PreferredTimeSlotToJson(PreferredTimeSlot instance) =>
    <String, dynamic>{
      'day': ?PreferredTimeSlot._write_day(instance.day),
      'from': instance.from,
      'to': instance.to,
    };
