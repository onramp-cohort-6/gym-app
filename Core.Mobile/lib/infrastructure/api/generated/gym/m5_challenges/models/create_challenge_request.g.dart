// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_challenge_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateChallengeRequest _$CreateChallengeRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'title',
      'description',
      'startsAt',
      'endsAt',
      'coverMediaAssetId',
      'rewards',
    ],
    disallowNullValues: const [
      'title',
      'description',
      'startsAt',
      'endsAt',
      'rewards',
    ],
  );
  return CreateChallengeRequest(
    title: json['title'] as String,
    description: json['description'] as String,
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    coverMediaAssetId: json['coverMediaAssetId'] as String?,
    rewards: (json['rewards'] as List<dynamic>)
        .map((e) => ChallengeRewardDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        CreateChallengeRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateChallengeRequest._readExtras(
            CreateChallengeRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateChallengeRequestToJson(
  CreateChallengeRequest instance,
) => <String, dynamic>{
  'title': instance.title,
  'description': instance.description,
  'startsAt': instance.startsAt,
  'endsAt': instance.endsAt,
  'coverMediaAssetId': instance.coverMediaAssetId,
  'rewards': instance.rewards.map((e) => e.toJson()).toList(),
};
