// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ai_usage_totals_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

AiUsageTotalsDto _$AiUsageTotalsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'requests',
      'promptTokens',
      'completionTokens',
      'costUsd',
    ],
    disallowNullValues: const [
      'requests',
      'promptTokens',
      'completionTokens',
      'costUsd',
    ],
  );
  return AiUsageTotalsDto(
    requests: AiUsageTotalsDto._read_requests(json['requests']),
    promptTokens: AiUsageTotalsDto._read_promptTokens(json['promptTokens']),
    completionTokens: AiUsageTotalsDto._read_completionTokens(
      json['completionTokens'],
    ),
    costUsd: json['costUsd'] as num,
    additionalProperties:
        AiUsageTotalsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : AiUsageTotalsDto._readExtras(
            AiUsageTotalsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$AiUsageTotalsDtoToJson(
  AiUsageTotalsDto instance,
) => <String, dynamic>{
  'requests': ?AiUsageTotalsDto._write_requests(instance.requests),
  'promptTokens': ?AiUsageTotalsDto._write_promptTokens(instance.promptTokens),
  'completionTokens': ?AiUsageTotalsDto._write_completionTokens(
    instance.completionTokens,
  ),
  'costUsd': instance.costUsd,
};
