// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_comeback_rule_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfComebackRuleDto _$BaseResponseOfComebackRuleDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfComebackRuleDto(
    payload: json['payload'] == null
        ? null
        : ComebackRuleDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfComebackRuleDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfComebackRuleDto._readExtras(
            BaseResponseOfComebackRuleDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfComebackRuleDtoToJson(
  BaseResponseOfComebackRuleDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
