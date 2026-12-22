// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_chat_message_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfChatMessageDto _$CursorPageOfChatMessageDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfChatMessageDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ChatMessageDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfChatMessageDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CursorPageOfChatMessageDto._readExtras(
            CursorPageOfChatMessageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfChatMessageDtoToJson(
  CursorPageOfChatMessageDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
