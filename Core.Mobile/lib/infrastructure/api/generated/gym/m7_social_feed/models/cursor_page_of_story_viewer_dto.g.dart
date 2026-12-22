// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_story_viewer_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfStoryViewerDto _$CursorPageOfStoryViewerDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfStoryViewerDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => StoryViewerDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfStoryViewerDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CursorPageOfStoryViewerDto._readExtras(
            CursorPageOfStoryViewerDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfStoryViewerDtoToJson(
  CursorPageOfStoryViewerDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
