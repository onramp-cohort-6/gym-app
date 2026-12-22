// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_staff_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfStaffSessionDto _$ListResponseOfStaffSessionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfStaffSessionDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => StaffSessionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfStaffSessionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfStaffSessionDto._readExtras(
            ListResponseOfStaffSessionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfStaffSessionDtoToJson(
  ListResponseOfStaffSessionDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
