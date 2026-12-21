// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_member_lookup_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfMemberLookupDto _$ListResponseOfMemberLookupDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfMemberLookupDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => MemberLookupDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfMemberLookupDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfMemberLookupDto._readExtras(
            ListResponseOfMemberLookupDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfMemberLookupDtoToJson(
  ListResponseOfMemberLookupDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
