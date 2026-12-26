// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'save_comeback_rule_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SaveComebackRuleRequest _$SaveComebackRuleRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'name',
      'inactiveDays',
      'minStreakWeeks',
      'lookbackDays',
      'cooldownDays',
      'messageTemplate',
      'holdoutPercent',
      'isEnabled',
    ],
    disallowNullValues: const [
      'name',
      'inactiveDays',
      'minStreakWeeks',
      'lookbackDays',
      'cooldownDays',
      'messageTemplate',
      'holdoutPercent',
      'isEnabled',
    ],
  );
  return SaveComebackRuleRequest(
    name: json['name'] as String,
    inactiveDays: SaveComebackRuleRequest._read_inactiveDays(
      json['inactiveDays'],
    ),
    minStreakWeeks: SaveComebackRuleRequest._read_minStreakWeeks(
      json['minStreakWeeks'],
    ),
    lookbackDays: SaveComebackRuleRequest._read_lookbackDays(
      json['lookbackDays'],
    ),
    cooldownDays: SaveComebackRuleRequest._read_cooldownDays(
      json['cooldownDays'],
    ),
    messageTemplate: json['messageTemplate'] as String,
    holdoutPercent: SaveComebackRuleRequest._read_holdoutPercent(
      json['holdoutPercent'],
    ),
    isEnabled: json['isEnabled'] as bool,
    additionalProperties:
        SaveComebackRuleRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SaveComebackRuleRequest._readExtras(
            SaveComebackRuleRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SaveComebackRuleRequestToJson(
  SaveComebackRuleRequest instance,
) => <String, dynamic>{
  'name': instance.name,
  'inactiveDays': ?SaveComebackRuleRequest._write_inactiveDays(
    instance.inactiveDays,
  ),
  'minStreakWeeks': ?SaveComebackRuleRequest._write_minStreakWeeks(
    instance.minStreakWeeks,
  ),
  'lookbackDays': ?SaveComebackRuleRequest._write_lookbackDays(
    instance.lookbackDays,
  ),
  'cooldownDays': ?SaveComebackRuleRequest._write_cooldownDays(
    instance.cooldownDays,
  ),
  'messageTemplate': instance.messageTemplate,
  'holdoutPercent': ?SaveComebackRuleRequest._write_holdoutPercent(
    instance.holdoutPercent,
  ),
  'isEnabled': instance.isEnabled,
};
