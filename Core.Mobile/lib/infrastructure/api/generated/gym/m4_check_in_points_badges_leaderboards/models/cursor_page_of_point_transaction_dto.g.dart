// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_point_transaction_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfPointTransactionDto _$CursorPageOfPointTransactionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfPointTransactionDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PointTransactionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfPointTransactionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CursorPageOfPointTransactionDto._readExtras(
            CursorPageOfPointTransactionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfPointTransactionDtoToJson(
  CursorPageOfPointTransactionDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
