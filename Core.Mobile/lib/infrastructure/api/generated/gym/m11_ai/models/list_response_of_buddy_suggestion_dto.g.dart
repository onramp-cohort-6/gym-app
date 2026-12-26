// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_buddy_suggestion_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfBuddySuggestionDto _$ListResponseOfBuddySuggestionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfBuddySuggestionDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => BuddySuggestionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfBuddySuggestionDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : ListResponseOfBuddySuggestionDto._readExtras(
            ListResponseOfBuddySuggestionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfBuddySuggestionDtoToJson(
  ListResponseOfBuddySuggestionDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
