// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'story_group_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StoryGroupDto _$StoryGroupDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['author', 'hasUnseen', 'stories'],
    disallowNullValues: const ['author', 'hasUnseen', 'stories'],
  );
  return StoryGroupDto(
    author: MemberRef.fromJson(json['author'] as Map<String, dynamic>),
    hasUnseen: json['hasUnseen'] as bool,
    stories: (json['stories'] as List<dynamic>)
        .map((e) => StoryDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        StoryGroupDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StoryGroupDto._readExtras(
            StoryGroupDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StoryGroupDtoToJson(StoryGroupDto instance) =>
    <String, dynamic>{
      'author': instance.author.toJson(),
      'hasUnseen': instance.hasUnseen,
      'stories': instance.stories.map((e) => e.toJson()).toList(),
    };
