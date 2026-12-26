// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'cursor_page_of_challenge_standing_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CursorPageOfChallengeStandingDto _$CursorPageOfChallengeStandingDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items', 'nextCursor'],
    disallowNullValues: const ['items'],
  );
  return CursorPageOfChallengeStandingDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ChallengeStandingDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    nextCursor: json['nextCursor'] as String?,
    additionalProperties:
        CursorPageOfChallengeStandingDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : CursorPageOfChallengeStandingDto._readExtras(
            CursorPageOfChallengeStandingDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CursorPageOfChallengeStandingDtoToJson(
  CursorPageOfChallengeStandingDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'nextCursor': instance.nextCursor,
};
