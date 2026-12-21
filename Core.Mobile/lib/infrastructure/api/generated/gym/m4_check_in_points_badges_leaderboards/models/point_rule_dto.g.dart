// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'point_rule_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PointRuleDto _$PointRuleDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['code', 'points', 'isEnabled'],
    disallowNullValues: const ['code', 'points', 'isEnabled'],
  );
  return PointRuleDto(
    code: json['code'] as String,
    points: PointRuleDto._read_points(json['points']),
    isEnabled: json['isEnabled'] as bool,
    additionalProperties:
        PointRuleDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PointRuleDto._readExtras(
            PointRuleDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PointRuleDtoToJson(PointRuleDto instance) =>
    <String, dynamic>{
      'code': instance.code,
      'points': ?PointRuleDto._write_points(instance.points),
      'isEnabled': instance.isEnabled,
    };
