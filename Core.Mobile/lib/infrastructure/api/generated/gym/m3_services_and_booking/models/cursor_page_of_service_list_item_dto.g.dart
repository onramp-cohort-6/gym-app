// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_service_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfServiceListItemDto _$CursorPageOfServiceListItemDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfServiceListItemDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ServiceListItemDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfServiceListItemDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CursorPageOfServiceListItemDto._readExtras(
            CursorPageOfServiceListItemDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfServiceListItemDtoToJson(
  CursorPageOfServiceListItemDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
