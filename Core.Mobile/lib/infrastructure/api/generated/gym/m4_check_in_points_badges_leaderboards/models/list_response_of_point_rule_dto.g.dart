// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_point_rule_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfPointRuleDto _$ListResponseOfPointRuleDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfPointRuleDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PointRuleDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfPointRuleDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ListResponseOfPointRuleDto._readExtras(
            ListResponseOfPointRuleDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfPointRuleDtoToJson(
  ListResponseOfPointRuleDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
