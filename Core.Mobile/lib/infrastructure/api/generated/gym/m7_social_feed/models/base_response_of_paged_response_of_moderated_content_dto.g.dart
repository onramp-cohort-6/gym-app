// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_moderated_content_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfModeratedContentDto
_$BaseResponseOfPagedResponseOfModeratedContentDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfModeratedContentDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfModeratedContentDto.fromJson(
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
        BaseResponseOfPagedResponseOfModeratedContentDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfModeratedContentDto._readExtras(
            BaseResponseOfPagedResponseOfModeratedContentDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfModeratedContentDtoToJson(
  BaseResponseOfPagedResponseOfModeratedContentDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
