// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_my_join_request_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfMyJoinRequestDto _$ListResponseOfMyJoinRequestDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfMyJoinRequestDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => MyJoinRequestDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfMyJoinRequestDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfMyJoinRequestDto._readExtras(
            ListResponseOfMyJoinRequestDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfMyJoinRequestDtoToJson(
  ListResponseOfMyJoinRequestDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
