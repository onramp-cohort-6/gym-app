// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'challenge_reward_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChallengeRewardDto _$ChallengeRewardDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['rank', 'bonusPoints'],
    disallowNullValues: const ['rank', 'bonusPoints'],
  );
  return ChallengeRewardDto(
    rank: ChallengeRewardDto._read_rank(json['rank']),
    bonusPoints: ChallengeRewardDto._read_bonusPoints(json['bonusPoints']),
    additionalProperties:
        ChallengeRewardDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ChallengeRewardDto._readExtras(
            ChallengeRewardDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChallengeRewardDtoToJson(
  ChallengeRewardDto instance,
) => <String, dynamic>{
  'rank': ?ChallengeRewardDto._write_rank(instance.rank),
  'bonusPoints': ?ChallengeRewardDto._write_bonusPoints(instance.bonusPoints),
};
