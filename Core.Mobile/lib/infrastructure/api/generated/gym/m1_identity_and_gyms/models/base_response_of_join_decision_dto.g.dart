// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_join_decision_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfJoinDecisionDto _$BaseResponseOfJoinDecisionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfJoinDecisionDto(
    payload: json['payload'] == null
        ? null
        : JoinDecisionDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfJoinDecisionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfJoinDecisionDto._readExtras(
            BaseResponseOfJoinDecisionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfJoinDecisionDtoToJson(
  BaseResponseOfJoinDecisionDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
