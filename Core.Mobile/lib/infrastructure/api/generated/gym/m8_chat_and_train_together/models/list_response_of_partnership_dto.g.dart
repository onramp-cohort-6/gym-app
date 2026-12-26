// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_partnership_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfPartnershipDto _$ListResponseOfPartnershipDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfPartnershipDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PartnershipDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfPartnershipDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfPartnershipDto._readExtras(
            ListResponseOfPartnershipDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfPartnershipDtoToJson(
  ListResponseOfPartnershipDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
