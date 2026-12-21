// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_partner_search_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfPartnerSearchRowDto _$CursorPageOfPartnerSearchRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfPartnerSearchRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PartnerSearchRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfPartnerSearchRowDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CursorPageOfPartnerSearchRowDto._readExtras(
            CursorPageOfPartnerSearchRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfPartnerSearchRowDtoToJson(
  CursorPageOfPartnerSearchRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
