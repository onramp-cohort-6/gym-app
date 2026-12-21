// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comeback_rule_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ComebackRuleDto _$ComebackRuleDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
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
      'id',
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
  return ComebackRuleDto(
    id: json['id'] as String,
    name: json['name'] as String,
    inactiveDays: ComebackRuleDto._read_inactiveDays(json['inactiveDays']),
    minStreakWeeks: ComebackRuleDto._read_minStreakWeeks(
      json['minStreakWeeks'],
    ),
    lookbackDays: ComebackRuleDto._read_lookbackDays(json['lookbackDays']),
    cooldownDays: ComebackRuleDto._read_cooldownDays(json['cooldownDays']),
    messageTemplate: json['messageTemplate'] as String,
    holdoutPercent: ComebackRuleDto._read_holdoutPercent(
      json['holdoutPercent'],
    ),
    isEnabled: json['isEnabled'] as bool,
    additionalProperties:
        ComebackRuleDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ComebackRuleDto._readExtras(
            ComebackRuleDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ComebackRuleDtoToJson(
  ComebackRuleDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'name': instance.name,
  'inactiveDays': ?ComebackRuleDto._write_inactiveDays(instance.inactiveDays),
  'minStreakWeeks': ?ComebackRuleDto._write_minStreakWeeks(
    instance.minStreakWeeks,
  ),
  'lookbackDays': ?ComebackRuleDto._write_lookbackDays(instance.lookbackDays),
  'cooldownDays': ?ComebackRuleDto._write_cooldownDays(instance.cooldownDays),
  'messageTemplate': instance.messageTemplate,
  'holdoutPercent': ?ComebackRuleDto._write_holdoutPercent(
    instance.holdoutPercent,
  ),
  'isEnabled': instance.isEnabled,
};
