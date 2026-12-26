// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_double_points_window_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfDoublePointsWindowDto
_$ListResponseOfDoublePointsWindowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfDoublePointsWindowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => DoublePointsWindowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfDoublePointsWindowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : ListResponseOfDoublePointsWindowDto._readExtras(
            ListResponseOfDoublePointsWindowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfDoublePointsWindowDtoToJson(
  ListResponseOfDoublePointsWindowDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
