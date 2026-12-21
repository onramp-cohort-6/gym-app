// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_challenge_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfChallengeListItemDto _$ListResponseOfChallengeListItemDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfChallengeListItemDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ChallengeListItemDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfChallengeListItemDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : ListResponseOfChallengeListItemDto._readExtras(
            ListResponseOfChallengeListItemDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfChallengeListItemDtoToJson(
  ListResponseOfChallengeListItemDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
