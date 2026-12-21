// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_comment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCommentDto _$BaseResponseOfCommentDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCommentDto(
    payload: json['payload'] == null
        ? null
        : CommentDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfCommentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfCommentDto._readExtras(
            BaseResponseOfCommentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCommentDtoToJson(
  BaseResponseOfCommentDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
