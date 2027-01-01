// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ai_usage_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AiUsageItemDto _$AiUsageItemDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'date',
      'feature',
      'requests',
      'promptTokens',
      'completionTokens',
      'costUsd',
    ],
    disallowNullValues: const [
      'date',
      'feature',
      'requests',
      'promptTokens',
      'completionTokens',
      'costUsd',
    ],
  );
  return AiUsageItemDto(
    date: json['date'] as String,
    feature: json['feature'] as String,
    requests: AiUsageItemDto._read_requests(json['requests']),
    promptTokens: AiUsageItemDto._read_promptTokens(json['promptTokens']),
    completionTokens: AiUsageItemDto._read_completionTokens(
      json['completionTokens'],
    ),
    costUsd: json['costUsd'] as num,
    additionalProperties:
        AiUsageItemDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AiUsageItemDto._readExtras(
            AiUsageItemDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AiUsageItemDtoToJson(
  AiUsageItemDto instance,
) => <String, dynamic>{
  'date': instance.date,
  'feature': instance.feature,
  'requests': ?AiUsageItemDto._write_requests(instance.requests),
  'promptTokens': ?AiUsageItemDto._write_promptTokens(instance.promptTokens),
  'completionTokens': ?AiUsageItemDto._write_completionTokens(
    instance.completionTokens,
  ),
  'costUsd': instance.costUsd,
};
