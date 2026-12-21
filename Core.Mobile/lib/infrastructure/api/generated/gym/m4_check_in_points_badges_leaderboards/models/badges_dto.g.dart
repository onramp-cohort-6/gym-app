// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'badges_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BadgesDto _$BadgesDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['earnedCount', 'items'],
    disallowNullValues: const ['earnedCount', 'items'],
  );
  return BadgesDto(
    earnedCount: BadgesDto._read_earnedCount(json['earnedCount']),
    items: (json['items'] as List<dynamic>)
        .map((e) => BadgeDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        BadgesDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BadgesDto._readExtras(
            BadgesDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BadgesDtoToJson(BadgesDto instance) => <String, dynamic>{
  'earnedCount': ?BadgesDto._write_earnedCount(instance.earnedCount),
  'items': instance.items.map((e) => e.toJson()).toList(),
};
