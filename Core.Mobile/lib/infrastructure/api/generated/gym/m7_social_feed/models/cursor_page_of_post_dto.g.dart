// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_post_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfPostDto _$CursorPageOfPostDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfPostDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PostDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfPostDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CursorPageOfPostDto._readExtras(
            CursorPageOfPostDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfPostDtoToJson(
  CursorPageOfPostDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
