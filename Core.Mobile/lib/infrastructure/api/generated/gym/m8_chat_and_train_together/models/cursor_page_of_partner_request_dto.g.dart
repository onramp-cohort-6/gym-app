// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_partner_request_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfPartnerRequestDto _$CursorPageOfPartnerRequestDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfPartnerRequestDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PartnerRequestDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfPartnerRequestDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CursorPageOfPartnerRequestDto._readExtras(
            CursorPageOfPartnerRequestDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfPartnerRequestDtoToJson(
  CursorPageOfPartnerRequestDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
