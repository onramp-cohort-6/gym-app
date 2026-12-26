// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'challenge_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChallengeListItemDto _$ChallengeListItemDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'title',
      'coverUrl',
      'startsAt',
      'endsAt',
      'status',
      'participantCount',
      'joined',
    ],
    disallowNullValues: const [
      'id',
      'title',
      'startsAt',
      'endsAt',
      'status',
      'participantCount',
      'joined',
    ],
  );
  return ChallengeListItemDto(
    id: json['id'] as String,
    title: json['title'] as String,
    coverUrl: json['coverUrl'] as String?,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    status: ChallengeListItemDto._read_status(json['status']),
    participantCount: ChallengeListItemDto._read_participantCount(
      json['participantCount'],
    ),
    joined: json['joined'] as bool,
    additionalProperties:
        ChallengeListItemDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ChallengeListItemDto._readExtras(
            ChallengeListItemDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChallengeListItemDtoToJson(
  ChallengeListItemDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'title': instance.title,
  'coverUrl': instance.coverUrl,
  'startsAt': instance.startsAt,
  'endsAt': instance.endsAt,
  'status': ?ChallengeListItemDto._write_status(instance.status),
  'participantCount': ?ChallengeListItemDto._write_participantCount(
    instance.participantCount,
  ),
  'joined': instance.joined,
};
