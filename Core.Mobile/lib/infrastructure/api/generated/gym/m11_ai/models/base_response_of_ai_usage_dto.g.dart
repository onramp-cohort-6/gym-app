// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_ai_usage_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfAiUsageDto _$BaseResponseOfAiUsageDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfAiUsageDto(
    payload: json['payload'] == null
        ? null
        : AiUsageDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfAiUsageDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfAiUsageDto._readExtras(
            BaseResponseOfAiUsageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfAiUsageDtoToJson(
  BaseResponseOfAiUsageDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
