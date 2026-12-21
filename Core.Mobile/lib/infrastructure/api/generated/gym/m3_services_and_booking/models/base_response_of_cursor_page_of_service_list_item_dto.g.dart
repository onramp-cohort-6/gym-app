// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_cursor_page_of_service_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCursorPageOfServiceListItemDto
_$BaseResponseOfCursorPageOfServiceListItemDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCursorPageOfServiceListItemDto(
    payload: json['payload'] == null
        ? null
        : CursorPageOfServiceListItemDto.fromJson(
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
        BaseResponseOfCursorPageOfServiceListItemDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfCursorPageOfServiceListItemDto._readExtras(
            BaseResponseOfCursorPageOfServiceListItemDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCursorPageOfServiceListItemDtoToJson(
  BaseResponseOfCursorPageOfServiceListItemDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
