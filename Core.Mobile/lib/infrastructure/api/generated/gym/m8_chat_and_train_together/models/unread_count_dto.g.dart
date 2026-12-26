// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'unread_count_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UnreadCountDto _$UnreadCountDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['total'],
    disallowNullValues: const ['total'],
  );
  return UnreadCountDto(
    total: UnreadCountDto._read_total(json['total']),
    additionalProperties:
        UnreadCountDto._extras(json, 'additionalProperties') == null
        ? const {}
        : UnreadCountDto._readExtras(
            UnreadCountDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UnreadCountDtoToJson(UnreadCountDto instance) =>
    <String, dynamic>{'total': ?UnreadCountDto._write_total(instance.total)};
