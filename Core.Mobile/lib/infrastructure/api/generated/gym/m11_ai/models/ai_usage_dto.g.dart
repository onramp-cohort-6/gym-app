// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ai_usage_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AiUsageDto _$AiUsageDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['totals', 'items'],
    disallowNullValues: const ['totals', 'items'],
  );
  return AiUsageDto(
    totals: AiUsageTotalsDto.fromJson(json['totals'] as Map<String, dynamic>),
    items: (json['items'] as List<dynamic>)
        .map((e) => AiUsageItemDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        AiUsageDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AiUsageDto._readExtras(
            AiUsageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AiUsageDtoToJson(AiUsageDto instance) =>
    <String, dynamic>{
      'totals': instance.totals.toJson(),
      'items': instance.items.map((e) => e.toJson()).toList(),
    };
