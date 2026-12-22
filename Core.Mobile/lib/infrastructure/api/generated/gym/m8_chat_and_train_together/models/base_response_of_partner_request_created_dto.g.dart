// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_partner_request_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPartnerRequestCreatedDto
_$BaseResponseOfPartnerRequestCreatedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPartnerRequestCreatedDto(
    payload: json['payload'] == null
        ? null
        : PartnerRequestCreatedDto.fromJson(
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
        BaseResponseOfPartnerRequestCreatedDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPartnerRequestCreatedDto._readExtras(
            BaseResponseOfPartnerRequestCreatedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPartnerRequestCreatedDtoToJson(
  BaseResponseOfPartnerRequestCreatedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
