// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CommentDto _$CommentDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'postId',
      'parentCommentId',
      'author',
      'body',
      'status',
      'createdAt',
      'likeCount',
      'replyCount',
      'likedByMe',
    ],
    disallowNullValues: const [
      'id',
      'postId',
      'author',
      'body',
      'status',
      'createdAt',
      'likeCount',
      'replyCount',
      'likedByMe',
    ],
  );
  return CommentDto(
    id: json['id'] as String,
    postId: json['postId'] as String,
    parentCommentId: json['parentCommentId'] as String?,
    author: MemberRef.fromJson(json['author'] as Map<String, dynamic>),
    body: json['body'] as String,
    status: CommentDto._read_status(json['status']),
    createdAt: json['createdAt'] as String,
    likeCount: CommentDto._read_likeCount(json['likeCount']),
    replyCount: CommentDto._read_replyCount(json['replyCount']),
    likedByMe: json['likedByMe'] as bool,
    additionalProperties:
        CommentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CommentDto._readExtras(
            CommentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CommentDtoToJson(CommentDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'postId': instance.postId,
      'parentCommentId': instance.parentCommentId,
      'author': instance.author.toJson(),
      'body': instance.body,
      'status': ?CommentDto._write_status(instance.status),
      'createdAt': instance.createdAt,
      'likeCount': ?CommentDto._write_likeCount(instance.likeCount),
      'replyCount': ?CommentDto._write_replyCount(instance.replyCount),
      'likedByMe': instance.likedByMe,
    };
