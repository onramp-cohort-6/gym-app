// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_space_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfSpaceDto _$ListResponseOfSpaceDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfSpaceDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => SpaceDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfSpaceDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ListResponseOfSpaceDto._readExtras(
            ListResponseOfSpaceDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfSpaceDtoToJson(
  ListResponseOfSpaceDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
