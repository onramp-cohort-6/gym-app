// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_badges_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfBadgesDto _$BaseResponseOfBadgesDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfBadgesDto(
    payload: json['payload'] == null
        ? null
        : BadgesDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfBadgesDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfBadgesDto._readExtras(
            BaseResponseOfBadgesDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfBadgesDtoToJson(
  BaseResponseOfBadgesDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
