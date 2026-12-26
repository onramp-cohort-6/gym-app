// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'challenge_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChallengeDto _$ChallengeDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'title',
      'description',
      'coverMediaAssetId',
      'coverUrl',
      'metric',
      'startsAt',
      'endsAt',
      'status',
      'participantCount',
      'joined',
      'rewards',
      'myScore',
      'myRank',
    ],
    disallowNullValues: const [
      'id',
      'title',
      'description',
      'metric',
      'startsAt',
      'endsAt',
      'status',
      'participantCount',
      'joined',
      'rewards',
    ],
  );
  return ChallengeDto(
    id: json['id'] as String,
    title: json['title'] as String,
    description: json['description'] as String,
    coverMediaAssetId: json['coverMediaAssetId'] as String?,
    coverUrl: json['coverUrl'] as String?,
    metric: ChallengeDto._read_metric(json['metric']),
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    status: ChallengeDto._read_status(json['status']),
    participantCount: ChallengeDto._read_participantCount(
      json['participantCount'],
    ),
    joined: json['joined'] as bool,
    rewards: (json['rewards'] as List<dynamic>)
        .map((e) => ChallengeRewardDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    myScore: ChallengeDto._read_myScore(json['myScore']),
    myRank: ChallengeDto._read_myRank(json['myRank']),
    additionalProperties:
        ChallengeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ChallengeDto._readExtras(
            ChallengeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChallengeDtoToJson(ChallengeDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'title': instance.title,
      'description': instance.description,
      'coverMediaAssetId': instance.coverMediaAssetId,
      'coverUrl': instance.coverUrl,
      'metric': ?ChallengeDto._write_metric(instance.metric),
      'startsAt': instance.startsAt,
      'endsAt': instance.endsAt,
      'status': ?ChallengeDto._write_status(instance.status),
      'participantCount': ?ChallengeDto._write_participantCount(
        instance.participantCount,
      ),
      'joined': instance.joined,
      'rewards': instance.rewards.map((e) => e.toJson()).toList(),
      'myScore': ChallengeDto._write_myScore(instance.myScore),
      'myRank': ChallengeDto._write_myRank(instance.myRank),
    };
