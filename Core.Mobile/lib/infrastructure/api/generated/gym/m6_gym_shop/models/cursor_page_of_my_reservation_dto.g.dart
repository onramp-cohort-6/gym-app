// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_my_reservation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfMyReservationDto _$CursorPageOfMyReservationDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfMyReservationDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => MyReservationDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfMyReservationDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CursorPageOfMyReservationDto._readExtras(
            CursorPageOfMyReservationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfMyReservationDtoToJson(
  CursorPageOfMyReservationDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
