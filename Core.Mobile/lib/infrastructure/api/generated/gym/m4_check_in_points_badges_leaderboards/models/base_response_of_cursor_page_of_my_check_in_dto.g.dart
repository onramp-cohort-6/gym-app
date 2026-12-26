// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_cursor_page_of_my_check_in_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCursorPageOfMyCheckInDto
_$BaseResponseOfCursorPageOfMyCheckInDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCursorPageOfMyCheckInDto(
    payload: json['payload'] == null
        ? null
        : CursorPageOfMyCheckInDto.fromJson(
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
        BaseResponseOfCursorPageOfMyCheckInDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfCursorPageOfMyCheckInDto._readExtras(
            BaseResponseOfCursorPageOfMyCheckInDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCursorPageOfMyCheckInDtoToJson(
  BaseResponseOfCursorPageOfMyCheckInDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
