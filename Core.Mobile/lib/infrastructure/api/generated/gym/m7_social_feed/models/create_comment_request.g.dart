// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_comment_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateCommentRequest _$CreateCommentRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['body', 'parentCommentId'],
    disallowNullValues: const ['body'],
  );
  return CreateCommentRequest(
    body: json['body'] as String,
    parentCommentId: json['parentCommentId'] as String?,
    additionalProperties:
        CreateCommentRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateCommentRequest._readExtras(
            CreateCommentRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateCommentRequestToJson(
  CreateCommentRequest instance,
) => <String, dynamic>{
  'body': instance.body,
  'parentCommentId': instance.parentCommentId,
};
