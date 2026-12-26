// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'challenge_standing_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChallengeStandingDto _$ChallengeStandingDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['rank', 'member', 'checkIns'],
    disallowNullValues: const ['rank', 'member', 'checkIns'],
  );
  return ChallengeStandingDto(
    rank: ChallengeStandingDto._read_rank(json['rank']),
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    checkIns: ChallengeStandingDto._read_checkIns(json['checkIns']),
    additionalProperties:
        ChallengeStandingDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ChallengeStandingDto._readExtras(
            ChallengeStandingDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChallengeStandingDtoToJson(
  ChallengeStandingDto instance,
) => <String, dynamic>{
  'rank': ?ChallengeStandingDto._write_rank(instance.rank),
  'member': instance.member.toJson(),
  'checkIns': ?ChallengeStandingDto._write_checkIns(instance.checkIns),
};
