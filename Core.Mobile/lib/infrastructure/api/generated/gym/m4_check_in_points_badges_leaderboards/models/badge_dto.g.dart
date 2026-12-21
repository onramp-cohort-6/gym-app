// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'badge_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BadgeDto _$BadgeDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'code',
      'name',
      'description',
      'iconKey',
      'isEarned',
      'awardedAt',
      'progressCurrent',
      'progressTarget',
    ],
    disallowNullValues: const [
      'code',
      'name',
      'description',
      'iconKey',
      'isEarned',
      'progressCurrent',
      'progressTarget',
    ],
  );
  return BadgeDto(
    code: json['code'] as String,
    name: json['name'] as String,
    description: json['description'] as String,
    iconKey: json['iconKey'] as String,
    isEarned: json['isEarned'] as bool,
    awardedAt: json['awardedAt'] as String?,
    progressCurrent: BadgeDto._read_progressCurrent(json['progressCurrent']),
    progressTarget: BadgeDto._read_progressTarget(json['progressTarget']),
    additionalProperties: BadgeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BadgeDto._readExtras(BadgeDto._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$BadgeDtoToJson(BadgeDto instance) => <String, dynamic>{
  'code': instance.code,
  'name': instance.name,
  'description': instance.description,
  'iconKey': instance.iconKey,
  'isEarned': instance.isEarned,
  'awardedAt': instance.awardedAt,
  'progressCurrent': ?BadgeDto._write_progressCurrent(instance.progressCurrent),
  'progressTarget': ?BadgeDto._write_progressTarget(instance.progressTarget),
};
