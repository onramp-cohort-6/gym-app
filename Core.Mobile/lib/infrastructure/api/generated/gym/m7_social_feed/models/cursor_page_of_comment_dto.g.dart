// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_comment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfCommentDto _$CursorPageOfCommentDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfCommentDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => CommentDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfCommentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CursorPageOfCommentDto._readExtras(
            CursorPageOfCommentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfCommentDtoToJson(
  CursorPageOfCommentDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
