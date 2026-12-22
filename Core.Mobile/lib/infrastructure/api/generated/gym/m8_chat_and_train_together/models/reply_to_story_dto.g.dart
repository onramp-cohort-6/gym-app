// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'reply_to_story_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ReplyToStoryDto _$ReplyToStoryDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['storyId', 'thumbnailUrl', 'isExpired'],
    disallowNullValues: const ['storyId', 'isExpired'],
  );
  return ReplyToStoryDto(
    storyId: json['storyId'] as String,
    thumbnailUrl: json['thumbnailUrl'] as String?,
    isExpired: json['isExpired'] as bool,
    additionalProperties:
        ReplyToStoryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ReplyToStoryDto._readExtras(
            ReplyToStoryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ReplyToStoryDtoToJson(ReplyToStoryDto instance) =>
    <String, dynamic>{
      'storyId': instance.storyId,
      'thumbnailUrl': instance.thumbnailUrl,
      'isExpired': instance.isExpired,
    };
