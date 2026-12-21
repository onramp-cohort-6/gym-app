// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_unread_count_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfUnreadCountDto _$BaseResponseOfUnreadCountDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfUnreadCountDto(
    payload: json['payload'] == null
        ? null
        : UnreadCountDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfUnreadCountDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfUnreadCountDto._readExtras(
            BaseResponseOfUnreadCountDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfUnreadCountDtoToJson(
  BaseResponseOfUnreadCountDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
