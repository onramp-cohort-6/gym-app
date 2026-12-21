// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_my_check_in_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfMyCheckInDto _$CursorPageOfMyCheckInDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfMyCheckInDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => MyCheckInDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfMyCheckInDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CursorPageOfMyCheckInDto._readExtras(
            CursorPageOfMyCheckInDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfMyCheckInDtoToJson(
  CursorPageOfMyCheckInDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
