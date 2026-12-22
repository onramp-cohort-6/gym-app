// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_service_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfServiceSessionDto _$ListResponseOfServiceSessionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfServiceSessionDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ServiceSessionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfServiceSessionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfServiceSessionDto._readExtras(
            ListResponseOfServiceSessionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfServiceSessionDtoToJson(
  ListResponseOfServiceSessionDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
