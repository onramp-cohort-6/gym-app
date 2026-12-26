// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'earned_badge_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EarnedBadgeDto _$EarnedBadgeDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['code', 'name', 'iconKey', 'awardedAt'],
    disallowNullValues: const ['code', 'name', 'iconKey', 'awardedAt'],
  );
  return EarnedBadgeDto(
    code: json['code'] as String,
    name: json['name'] as String,
    iconKey: json['iconKey'] as String,
    awardedAt: json['awardedAt'] as String,
    additionalProperties:
        EarnedBadgeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : EarnedBadgeDto._readExtras(
            EarnedBadgeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$EarnedBadgeDtoToJson(EarnedBadgeDto instance) =>
    <String, dynamic>{
      'code': instance.code,
      'name': instance.name,
      'iconKey': instance.iconKey,
      'awardedAt': instance.awardedAt,
    };
