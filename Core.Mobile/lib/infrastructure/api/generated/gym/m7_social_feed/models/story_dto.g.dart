// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'story_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StoryDto _$StoryDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'mediaUrl',
      'caption',
      'createdAt',
      'expiresAt',
      'seen',
    ],
    disallowNullValues: const ['id', 'createdAt', 'expiresAt', 'seen'],
  );
  return StoryDto(
    id: json['id'] as String,
    mediaUrl: json['mediaUrl'] as String?,
    caption: json['caption'] as String?,
    createdAt: json['createdAt'] as String,
    expiresAt: json['expiresAt'] as String,
    seen: json['seen'] as bool,
    additionalProperties: StoryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StoryDto._readExtras(StoryDto._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$StoryDtoToJson(StoryDto instance) => <String, dynamic>{
  'id': instance.id,
  'mediaUrl': instance.mediaUrl,
  'caption': instance.caption,
  'createdAt': instance.createdAt,
  'expiresAt': instance.expiresAt,
  'seen': instance.seen,
};
