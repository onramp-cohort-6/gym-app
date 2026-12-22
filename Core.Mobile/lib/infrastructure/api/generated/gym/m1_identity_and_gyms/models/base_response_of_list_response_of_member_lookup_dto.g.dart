// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_member_lookup_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfMemberLookupDto
_$BaseResponseOfListResponseOfMemberLookupDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfMemberLookupDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfMemberLookupDto.fromJson(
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
        BaseResponseOfListResponseOfMemberLookupDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfMemberLookupDto._readExtras(
            BaseResponseOfListResponseOfMemberLookupDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfMemberLookupDtoToJson(
  BaseResponseOfListResponseOfMemberLookupDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
