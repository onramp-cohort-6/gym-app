// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_story_group_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfStoryGroupDto _$ListResponseOfStoryGroupDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfStoryGroupDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => StoryGroupDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfStoryGroupDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfStoryGroupDto._readExtras(
            ListResponseOfStoryGroupDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfStoryGroupDtoToJson(
  ListResponseOfStoryGroupDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
