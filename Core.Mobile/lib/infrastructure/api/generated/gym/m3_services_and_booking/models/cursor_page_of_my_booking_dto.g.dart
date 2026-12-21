// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_my_booking_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfMyBookingDto _$CursorPageOfMyBookingDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfMyBookingDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => MyBookingDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfMyBookingDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CursorPageOfMyBookingDto._readExtras(
            CursorPageOfMyBookingDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfMyBookingDtoToJson(
  CursorPageOfMyBookingDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
