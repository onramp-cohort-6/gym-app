// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_assistant_message_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfAssistantMessageDto _$CursorPageOfAssistantMessageDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfAssistantMessageDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => AssistantMessageDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfAssistantMessageDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CursorPageOfAssistantMessageDto._readExtras(
            CursorPageOfAssistantMessageDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfAssistantMessageDtoToJson(
  CursorPageOfAssistantMessageDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
