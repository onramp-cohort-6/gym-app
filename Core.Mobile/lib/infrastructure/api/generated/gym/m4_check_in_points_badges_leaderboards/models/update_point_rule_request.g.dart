// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_point_rule_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdatePointRuleRequest _$UpdatePointRuleRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['points', 'isEnabled'],
    disallowNullValues: const ['points', 'isEnabled'],
  );
  return UpdatePointRuleRequest(
    points: UpdatePointRuleRequest._read_points(json['points']),
    isEnabled: json['isEnabled'] as bool,
    additionalProperties:
        UpdatePointRuleRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdatePointRuleRequest._readExtras(
            UpdatePointRuleRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdatePointRuleRequestToJson(
  UpdatePointRuleRequest instance,
) => <String, dynamic>{
  'points': ?UpdatePointRuleRequest._write_points(instance.points),
  'isEnabled': instance.isEnabled,
};
