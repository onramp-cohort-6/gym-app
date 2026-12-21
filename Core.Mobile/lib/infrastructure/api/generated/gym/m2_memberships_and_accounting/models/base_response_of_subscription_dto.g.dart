// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_subscription_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfSubscriptionDto _$BaseResponseOfSubscriptionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfSubscriptionDto(
    payload: json['payload'] == null
        ? null
        : SubscriptionDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfSubscriptionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfSubscriptionDto._readExtras(
            BaseResponseOfSubscriptionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfSubscriptionDtoToJson(
  BaseResponseOfSubscriptionDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
