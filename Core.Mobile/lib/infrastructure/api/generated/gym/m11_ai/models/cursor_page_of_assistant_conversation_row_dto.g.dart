// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_assistant_conversation_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfAssistantConversationRowDto
_$CursorPageOfAssistantConversationRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfAssistantConversationRowDto(
    items: (json['items'] as List<dynamic>)
        .map(
          (e) =>
              AssistantConversationRowDto.fromJson(e as Map<String, dynamic>),
        )
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfAssistantConversationRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : CursorPageOfAssistantConversationRowDto._readExtras(
            CursorPageOfAssistantConversationRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfAssistantConversationRowDtoToJson(
  CursorPageOfAssistantConversationRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
