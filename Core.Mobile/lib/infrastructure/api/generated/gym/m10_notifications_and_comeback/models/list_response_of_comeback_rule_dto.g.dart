// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_comeback_rule_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfComebackRuleDto _$ListResponseOfComebackRuleDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfComebackRuleDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ComebackRuleDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfComebackRuleDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfComebackRuleDto._readExtras(
            ListResponseOfComebackRuleDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfComebackRuleDtoToJson(
  ListResponseOfComebackRuleDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
