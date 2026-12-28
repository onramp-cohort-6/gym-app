// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_paged_response_of_directory_gym_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPagedResponseOfDirectoryGymRowDto
_$BaseResponseOfPagedResponseOfDirectoryGymRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPagedResponseOfDirectoryGymRowDto(
    payload: json['payload'] == null
        ? null
        : PagedResponseOfDirectoryGymRowDto.fromJson(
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
        BaseResponseOfPagedResponseOfDirectoryGymRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfPagedResponseOfDirectoryGymRowDto._readExtras(
            BaseResponseOfPagedResponseOfDirectoryGymRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPagedResponseOfDirectoryGymRowDtoToJson(
  BaseResponseOfPagedResponseOfDirectoryGymRowDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
