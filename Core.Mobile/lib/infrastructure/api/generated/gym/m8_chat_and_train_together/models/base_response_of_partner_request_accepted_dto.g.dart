// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_partner_request_accepted_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPartnerRequestAcceptedDto
_$BaseResponseOfPartnerRequestAcceptedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPartnerRequestAcceptedDto(
    payload: json['payload'] == null
        ? null
        : PartnerRequestAcceptedDto.fromJson(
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
        BaseResponseOfPartnerRequestAcceptedDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPartnerRequestAcceptedDto._readExtras(
            BaseResponseOfPartnerRequestAcceptedDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPartnerRequestAcceptedDtoToJson(
  BaseResponseOfPartnerRequestAcceptedDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
