// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_subscription_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfSubscriptionCreatedDto
_$BaseResponseOfSubscriptionCreatedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfSubscriptionCreatedDto(
    payload: json['payload'] == null
        ? null
        : SubscriptionCreatedDto.fromJson(
            json['payload'] as Map<String, dynamic>,
          ),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfSubscriptionCreatedDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfSubscriptionCreatedDto._readExtras(
            BaseResponseOfSubscriptionCreatedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfSubscriptionCreatedDtoToJson(
  BaseResponseOfSubscriptionCreatedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
