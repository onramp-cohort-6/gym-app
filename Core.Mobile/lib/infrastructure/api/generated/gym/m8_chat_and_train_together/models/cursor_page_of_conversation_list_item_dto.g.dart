// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_conversation_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfConversationListItemDto
_$CursorPageOfConversationListItemDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfConversationListItemDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ConversationListItemDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfConversationListItemDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : CursorPageOfConversationListItemDto._readExtras(
            CursorPageOfConversationListItemDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfConversationListItemDtoToJson(
  CursorPageOfConversationListItemDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
