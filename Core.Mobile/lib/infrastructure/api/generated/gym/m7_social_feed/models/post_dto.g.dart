// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'post_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PostDto _$PostDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'type',
      'author',
      'caption',
      'mediaAssetId',
      'mediaUrl',
      'thumbnailUrl',
      'mediaWidth',
      'mediaHeight',
      'status',
      'createdAt',
      'expiresAt',
      'likeCount',
      'commentCount',
      'viewCount',
      'likedByMe',
    ],
    disallowNullValues: const [
      'id',
      'type',
      'author',
      'status',
      'createdAt',
      'likeCount',
      'commentCount',
      'viewCount',
      'likedByMe',
    ],
  );
  return PostDto(
    id: json['id'] as String,
    type: PostDto._read_type(json['type']),
    author: MemberRef.fromJson(json['author'] as Map<String, dynamic>),
    caption: json['caption'] as String?,
    mediaAssetId: json['mediaAssetId'] as String?,
    mediaUrl: json['mediaUrl'] as String?,
    thumbnailUrl: json['thumbnailUrl'] as String?,
    mediaWidth: PostDto._read_mediaWidth(json['mediaWidth']),
    mediaHeight: PostDto._read_mediaHeight(json['mediaHeight']),
    status: PostDto._read_status(json['status']),
    createdAt: json['createdAt'] as String,
    expiresAt: json['expiresAt'] as String?,
    likeCount: PostDto._read_likeCount(json['likeCount']),
    commentCount: PostDto._read_commentCount(json['commentCount']),
    viewCount: PostDto._read_viewCount(json['viewCount']),
    likedByMe: json['likedByMe'] as bool,
    additionalProperties: PostDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PostDto._readExtras(PostDto._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$PostDtoToJson(PostDto instance) => <String, dynamic>{
  'id': instance.id,
  'type': ?PostDto._write_type(instance.type),
  'author': instance.author.toJson(),
  'caption': instance.caption,
  'mediaAssetId': instance.mediaAssetId,
  'mediaUrl': instance.mediaUrl,
  'thumbnailUrl': instance.thumbnailUrl,
  'mediaWidth': PostDto._write_mediaWidth(instance.mediaWidth),
  'mediaHeight': PostDto._write_mediaHeight(instance.mediaHeight),
  'status': ?PostDto._write_status(instance.status),
  'createdAt': instance.createdAt,
  'expiresAt': instance.expiresAt,
  'likeCount': ?PostDto._write_likeCount(instance.likeCount),
  'commentCount': ?PostDto._write_commentCount(instance.commentCount),
  'viewCount': ?PostDto._write_viewCount(instance.viewCount),
  'likedByMe': instance.likedByMe,
};
